using System;
using System.Linq;
using System.Threading.Tasks;
using HidSharp;
using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Targets.Xbox360;

namespace HidToViGEm
{
    class Program
    {
        static async Task Main()
        {
            using var client = new ViGEmClient();
            var controller = client.CreateXbox360Controller();
            controller.Connect();

            Console.WriteLine(" Sn30pro XCloud to Virtual Xbox360 controller" +
                " : Made by Volanaro Please use HidHide to Hide 8bitdo controller: " +
                "Press Ctrl+C to exit.");




            var deviceList = DeviceList.Local;
            var hidDevice = deviceList.GetHidDevices()
                .FirstOrDefault(d => d.VendorID == 0x2DC8 && d.ProductID == 0x2101);

            if (hidDevice == null)
            {
                Console.WriteLine("HID device not found!");
                return;
            }

            using var stream = hidDevice.Open();
            var buffer = new byte[hidDevice.GetMaxInputReportLength()];

            while (true)
            {
                int bytesRead = 0;
                try
                {
                    // non-blocking read with minimal timeout
                    bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                }
                catch (TimeoutException)
                {
                    continue;
                }

                if (bytesRead <= 0) continue;

                byte buttons1 = buffer[1];
                byte buttons2 = buffer[2];

                // --- BUTTONS ---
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

                // --- D-PAD ---
                byte dpad = buffer[3];
                controller.SetButtonState(Xbox360Button.Up, dpad == 0);
                controller.SetButtonState(Xbox360Button.Right, dpad == 2);
                controller.SetButtonState(Xbox360Button.Down, dpad == 4);
                controller.SetButtonState(Xbox360Button.Left, dpad == 6);

                // --- LEFT STICK ---
                controller.SetAxisValue(Xbox360Axis.LeftThumbX, MapStick(buffer[4], buffer[5], buffer[6], buffer[7], "X"));
                controller.SetAxisValue(Xbox360Axis.LeftThumbY, MapStick(buffer[4], buffer[5], buffer[6], buffer[7], "Y"));

                // --- RIGHT STICK ---
                controller.SetAxisValue(Xbox360Axis.RightThumbX, MapStick(buffer[8], buffer[9], buffer[10], buffer[11], "X"));
                controller.SetAxisValue(Xbox360Axis.RightThumbY, MapStick(buffer[8], buffer[9], buffer[10], buffer[11], "Y"));

                // --- TRIGGERS ---
                controller.SetSliderValue(Xbox360Slider.LeftTrigger, buffer[13]);
                controller.SetSliderValue(Xbox360Slider.RightTrigger, buffer[12]);

                controller.SubmitReport();
            }
        }

        static short MapStick(byte b4, byte b5, byte b6, byte b7, string axis)
        {
            if (axis == "X")
            {
                double x = ((b5 / 255.0) * 2 - 1) * 32767;
                return (short)x;
            }
            else
            {
                double y = -(((b7 / 255.0) * 2 - 1) * 32767);
                return (short)y;
            }
        }
    }
}
