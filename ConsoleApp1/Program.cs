using HidSharp;
using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Targets;
using Nefarius.ViGEm.Client.Targets.Xbox360;
using System.Runtime.Versioning;

namespace HidToViGEm;

[SupportedOSPlatform("windows")]
internal static class Program
{
    private const int VendorId = 0x2DC8;
    private const int ProductId = 0x2101;
    private const int MaximumControllers = 4;
    private static readonly TimeSpan ScanInterval = TimeSpan.FromSeconds(1);
    private static int _controllerCount;

    public static int ControllerCount => Volatile.Read(ref _controllerCount);

    [STAThread]
    private static void Main()
    {
        using var singleInstance = new Mutex(
            initiallyOwned: true,
            @"Local\SN30pro_Xcloud_Windows",
            out bool createdNew);

        if (!createdNew)
        {
            return;
        }

        AppLog.Initialize();
        ApplicationConfiguration.Initialize();

        using var applicationContext = new TrayApplicationContext();
        Application.Run(applicationContext);
    }

    public static async Task RunAsync(CancellationToken shutdownToken)
    {
        Console.WriteLine("SN30 Pro XCloud to Virtual Xbox 360 controller");
        Console.WriteLine($"Monitoring for up to {MaximumControllers} controllers.");

        HidHideCliManager? hidHideManager = null;
        if (HidHideCliManager.TryCreate(out hidHideManager, out string hidHideDiagnostic))
        {
            Console.WriteLine(hidHideDiagnostic);
            string? applicationPath = Environment.ProcessPath;
            if (applicationPath is not null)
            {
                await hidHideManager!.PrepareApplicationAsync(applicationPath, shutdownToken);
            }
        }
        else
        {
            Console.WriteLine(hidHideDiagnostic);
        }

        using (hidHideManager)
        {
            await RunManagerAsync(hidHideManager, shutdownToken);
        }
    }

    private static async Task RunManagerAsync(
        IHidHideManager? hidHideManager,
        CancellationToken shutdownToken)
    {
        var workers = new Dictionary<string, ControllerWorker>(StringComparer.OrdinalIgnoreCase);

        try
        {
            while (!shutdownToken.IsCancellationRequested)
            {
                await ReconcileControllersAsync(workers, hidHideManager, shutdownToken);
                await Task.Delay(ScanInterval, shutdownToken);
            }
        }
        catch (OperationCanceledException) when (shutdownToken.IsCancellationRequested)
        {
            // Normal Ctrl+C shutdown.
        }
        finally
        {
            await Task.WhenAll(workers.Values.Select(worker => worker.StopAsync()));
            Volatile.Write(ref _controllerCount, 0);
        }
    }

    private static async Task ReconcileControllersAsync(
        Dictionary<string, ControllerWorker> workers,
        IHidHideManager? hidHideManager,
        CancellationToken shutdownToken)
    {
        var devices = DeviceList.Local.GetHidDevices(VendorId, ProductId)
            .GroupBy(device => device.DevicePath, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .Take(MaximumControllers)
            .ToDictionary(device => device.DevicePath, StringComparer.OrdinalIgnoreCase);

        foreach (var existing in workers.ToArray())
        {
            if (!devices.ContainsKey(existing.Key) || existing.Value.IsCompleted)
            {
                workers.Remove(existing.Key);
                await existing.Value.StopAsync();
            }
        }

        foreach (var device in devices.Values)
        {
            if (workers.ContainsKey(device.DevicePath))
            {
                continue;
            }

            int displayNumber = Enumerable.Range(1, MaximumControllers)
                .First(number => workers.Values.All(worker => worker.DisplayNumber != number));
            var worker = new ControllerWorker(device, displayNumber, hidHideManager, shutdownToken);
            workers.Add(device.DevicePath, worker);
            worker.Start();
        }

        Volatile.Write(ref _controllerCount, workers.Count);
    }

    private sealed class ControllerWorker
    {
        private readonly HidDevice _device;
        private readonly int _displayNumber;
        private readonly IHidHideManager? _hidHideManager;
        private readonly CancellationTokenSource _stop;
        private Task _runTask = Task.CompletedTask;

        public ControllerWorker(
            HidDevice device,
            int displayNumber,
            IHidHideManager? hidHideManager,
            CancellationToken shutdownToken)
        {
            _device = device;
            _displayNumber = displayNumber;
            _hidHideManager = hidHideManager;
            _stop = CancellationTokenSource.CreateLinkedTokenSource(shutdownToken);
        }

        public bool IsCompleted => _runTask.IsCompleted;
        public int DisplayNumber => _displayNumber;

        public void Start()
        {
            _runTask = RunAsync(_stop.Token);
        }

        public void Stop()
        {
            _stop.Cancel();
        }

        public async Task StopAsync()
        {
            Stop();

            try
            {
                await _runTask;
            }
            catch (OperationCanceledException) when (_stop.IsCancellationRequested)
            {
                // Normal worker shutdown.
            }
            finally
            {
                _stop.Dispose();
            }
        }

        private async Task RunAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var stream = _device.Open();
                using var client = new ViGEmClient();
                var controller = client.CreateXbox360Controller();
                controller.Connect();

                Console.WriteLine($"Controller {_displayNumber} connected: {_device.DevicePath}");

                if (_hidHideManager is not null)
                {
                    bool hidden = await _hidHideManager.HideDeviceAsync(
                        _device.DevicePath,
                        cancellationToken);

                    if (!hidden)
                    {
                        Console.WriteLine(
                            $"Controller {_displayNumber} is active, but its physical input may still be visible.");
                    }
                }

                try
                {
                    var buffer = new byte[_device.GetMaxInputReportLength()];

                    while (!cancellationToken.IsCancellationRequested)
                    {
                        int bytesRead;

                        try
                        {
                            bytesRead = await stream.ReadAsync(buffer, cancellationToken);
                        }
                        catch (TimeoutException)
                        {
                            continue;
                        }

                        if (bytesRead < 14)
                        {
                            continue;
                        }

                        ApplyReport(controller, buffer);
                    }
                }
                finally
                {
                    controller.Disconnect();
                    Console.WriteLine($"Controller {_displayNumber} disconnected.");
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Normal removal or application shutdown.
            }
            catch (Exception exception)
            {
                Console.WriteLine($"Controller {_displayNumber} stopped: {exception.Message}");
            }
        }
    }

    private static void ApplyReport(IXbox360Controller controller, byte[] buffer)
    {
        byte buttons1 = buffer[1];
        byte buttons2 = buffer[2];

        controller.SetButtonState(Xbox360Button.A, (buttons1 & 0x01) != 0);
        controller.SetButtonState(Xbox360Button.B, (buttons1 & 0x02) != 0);
        controller.SetButtonState(Xbox360Button.X, (buttons1 & 0x08) != 0);
        controller.SetButtonState(Xbox360Button.Y, (buttons1 & 0x10) != 0);
        controller.SetButtonState(Xbox360Button.LeftShoulder, (buttons1 & 0x40) != 0);
        controller.SetButtonState(Xbox360Button.RightShoulder, (buttons1 & 0x80) != 0);

        controller.SetButtonState(Xbox360Button.Start, (buttons2 & 0x08) != 0);
        controller.SetButtonState(Xbox360Button.Back, (buttons2 & 0x04) != 0);
        controller.SetButtonState(Xbox360Button.Guide, (buttons2 & 0x10) != 0);
        controller.SetButtonState(Xbox360Button.LeftThumb, (buttons2 & 0x20) != 0);
        controller.SetButtonState(Xbox360Button.RightThumb, (buttons2 & 0x40) != 0);

        byte dpad = buffer[3];
        controller.SetButtonState(Xbox360Button.Up, dpad is 0 or 1 or 7);
        controller.SetButtonState(Xbox360Button.Right, dpad is 1 or 2 or 3);
        controller.SetButtonState(Xbox360Button.Down, dpad is 3 or 4 or 5);
        controller.SetButtonState(Xbox360Button.Left, dpad is 5 or 6 or 7);

        controller.SetAxisValue(Xbox360Axis.LeftThumbX, MapStick(buffer[4], buffer[5], false));
        controller.SetAxisValue(Xbox360Axis.LeftThumbY, MapStick(buffer[6], buffer[7], true));
        controller.SetAxisValue(Xbox360Axis.RightThumbX, MapStick(buffer[8], buffer[9], false));
        controller.SetAxisValue(Xbox360Axis.RightThumbY, MapStick(buffer[10], buffer[11], true));

        controller.SetSliderValue(Xbox360Slider.LeftTrigger, buffer[13]);
        controller.SetSliderValue(Xbox360Slider.RightTrigger, buffer[12]);
        controller.SubmitReport();
    }

    private static short MapStick(byte lowByte, byte highByte, bool invert)
    {
        int value = lowByte | (highByte << 8);
        int mapped = value - 32768;

        if (invert)
        {
            mapped = -mapped;
        }

        return (short)Math.Clamp(mapped, short.MinValue, short.MaxValue);
    }
}
