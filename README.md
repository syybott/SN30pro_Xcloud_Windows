# SN30 Pro XCloud Windows

This repository is a maintained fork of the original [SN30 Pro XCloud Windows project](https://github.com/Volanaro/SN30pro-Xcloud_Windows) created by [Volanaro](https://github.com/Volanaro)

The original controller translation and input mapping were created by Volanaro. This fork is maintained by [syybott](https://github.com/syybott) and expands the project with multiple controller support, connection monitoring, and other Windows controller management improvements

## Purpose

SN30 Pro XCloud Windows converts input from the 8BitDo SN30 Pro for Xbox Cloud Gaming on Android into a virtual Xbox 360 controller on Windows

The physical controller operates as an Android or DInput HID device. The virtual controller created through ViGEmBus is recognized by games and services that expect XInput

## Current features

* Supports up to four physical controllers
* Creates one independent virtual Xbox 360 controller for each physical controller
* Remains running when no controller is connected and detects supported controllers when they connect
* Removes the matching virtual controller when a physical controller disconnects
* Supports USB and Bluetooth connections
* Configures HidHide automatically for each supported physical controller
* Runs silently in the Windows notification area
* Shows the connected controller count in the right click menu
* Supports optional automatic startup with Windows
* Writes a rotating application log under local application data

## Supported controller

This project currently targets the 8BitDo SN30 Pro for Xbox Cloud Gaming on Android

| Identifier | Value |
| --- | --- |
| Vendor ID | `0x2DC8` |
| Product ID | `0x2101` |

## Requirements

Install both required drivers before running the application:

* Download and install [ViGEmBus](https://github.com/nefarius/ViGEmBus)
* Download and install [HidHide](https://github.com/nefarius/HidHide/releases)

## Download and use

1. Download `SN30pro_Xcloud_Windows.zip` from the [Releases page](https://github.com/syybott/SN30pro_Xcloud_Windows/releases)
2. Extract the downloaded file to a permanent location
3. Connect one or more supported controllers through USB or Bluetooth
4. Run `SN30pro_Xcloud_Windows.exe`
5. Find the controller icon in the Windows notification area
6. Right click the icon to confirm the connected controller count

The icon may appear under the hidden notification icons menu

Do not move or rename the executable after enabling Start with Windows. Windows startup uses the full executable location

## Tray menu

Right click the notification area icon to access:

* Connected controller count
* Start with Windows
* Open log
* Exit

Use Exit to close the application and disconnect all virtual Xbox 360 controllers

The application log is stored at:

`%LocalAppData%\SN30 Pro XCloud Windows\Logs\SN30pro_Xcloud_Windows.log`

## Portable updates

To update the application while preserving Windows startup and HidHide access:

1. Right click the notification area icon
2. Select Exit
3. Download and extract the new release
4. Replace the existing `SN30pro_Xcloud_Windows.exe` at the same location
5. Start the application again

If the executable is moved to another folder, launch it from the new location and enable Start with Windows again

## Build from source

1. Install the 64 bit .NET 8 SDK
2. Download or clone this repository
3. Double click `BUILD-EXE.cmd`
4. Find the completed application and SHA 256 checksum in the `dist` folder

The generated executable is self contained and does not require the .NET runtime on the computer where it will be used

## Developer information

| Component | Technology |
| --- | --- |
| Language | C# and .NET 8 |
| Physical controller input | HidSharp |
| Virtual controller output | Nefarius ViGEm Client |
| Virtual controller driver | ViGEmBus |

## Credits

Original project, controller research, and input mapping by [Volanaro](https://github.com/Volanaro)

Fork maintenance and additional development by [syybott](https://github.com/syybott)

## License

The original project states:

> This project is open-source and free to use for personal or educational purposes.
