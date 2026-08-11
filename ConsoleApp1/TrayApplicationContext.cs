using System.Diagnostics;

namespace HidToViGEm;

internal sealed class TrayApplicationContext : ApplicationContext
{
    private readonly CancellationTokenSource _shutdown = new();
    private readonly ToolStripMenuItem _controllerStatus;
    private readonly ToolStripMenuItem _startWithWindows;
    private readonly NotifyIcon _trayIcon;
    private readonly System.Windows.Forms.Timer _statusTimer;
    private readonly Task _managerTask;
    private bool _exiting;

    public TrayApplicationContext()
    {
        _controllerStatus = new ToolStripMenuItem("Controllers: 0")
        {
            Enabled = false
        };

        _startWithWindows = new ToolStripMenuItem("Start with Windows")
        {
            Checked = StartupManager.IsEnabled,
            CheckOnClick = true
        };
        _startWithWindows.Click += ToggleStartup;

        var openLog = new ToolStripMenuItem("Open log");
        openLog.Click += OpenLog;

        var exit = new ToolStripMenuItem("Exit");
        exit.Click += ExitApplication;

        var menu = new ContextMenuStrip();
        menu.Items.Add(_controllerStatus);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_startWithWindows);
        menu.Items.Add(openLog);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exit);

        _trayIcon = new NotifyIcon
        {
            ContextMenuStrip = menu,
            Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? SystemIcons.Application,
            Text = "SN30 Pro XCloud Windows",
            Visible = true
        };

        _statusTimer = new System.Windows.Forms.Timer
        {
            Interval = 1000,
            Enabled = true
        };
        _statusTimer.Tick += UpdateStatus;

        _managerTask = Program.RunAsync(_shutdown.Token);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _statusTimer.Dispose();
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _shutdown.Dispose();
        }

        base.Dispose(disposing);
    }

    private void UpdateStatus(object? sender, EventArgs eventArgs)
    {
        int count = Program.ControllerCount;
        _controllerStatus.Text = $"Controllers: {count}";
        _trayIcon.Text = count == 1
            ? "SN30 Pro XCloud Windows | 1 controller"
            : $"SN30 Pro XCloud Windows | {count} controllers";
    }

    private void ToggleStartup(object? sender, EventArgs eventArgs)
    {
        try
        {
            StartupManager.SetEnabled(_startWithWindows.Checked);
        }
        catch (Exception exception)
        {
            _startWithWindows.Checked = StartupManager.IsEnabled;
            Console.WriteLine($"Could not update Start with Windows: {exception.Message}");
            _trayIcon.ShowBalloonTip(
                4000,
                "SN30 Pro XCloud Windows",
                "Start with Windows could not be updated",
                ToolTipIcon.Warning);
        }
    }

    private static void OpenLog(object? sender, EventArgs eventArgs)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = AppLog.FilePath,
            UseShellExecute = true
        });
    }

    private async void ExitApplication(object? sender, EventArgs eventArgs)
    {
        if (_exiting)
        {
            return;
        }

        _exiting = true;
        _shutdown.Cancel();

        try
        {
            await _managerTask;
        }
        catch (OperationCanceledException)
        {
            // Normal application shutdown.
        }
        finally
        {
            Console.WriteLine("Application stopped");
            ExitThread();
        }
    }
}
