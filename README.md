# SN30 Pro XCloud Windows

This repository is a maintained fork of the original [SN30 Pro XCloud Windows project](https://github.com/Volanaro/SN30pro-Xcloud_Windows) created by [Volanaro](https://github.com/Volanaro)

The original controller translation and input mapping were created by Volanaro. This fork is maintained by [syybott](https://github.com/syybott) and expands the project with multiple controller support, connection monitoring, and other Windows controller management improvements

## Purpose

SN30 Pro XCloud Windows converts input from the 8BitDo SN30 Pro for Xbox Cloud Gaming on Android into a virtual Xbox 360 controller on Windows

The physical controller operates as an Android or DInput HID device. The virtual controller created through ViGEmBus is recognized by games and services that expect XInput

## Current features

* Supports up to four physical controllers
* Creates one independent virtual Xbox 360 controller for each physical controller
* Detects supported controllers connected after the application starts
* Removes the matching virtual controller when a physical controller disconnects
* Keeps controller failures isolated from each other
* Supports buttons, triggers, D Pad, D Pad diagonals, and both analog sticks
* Supports USB and Bluetooth connections
* Remains running when no supported controllers are connected
* Configures HidHide automatically for each supported physical controller

## Supported controller

This project currently targets the 8BitDo SN30 Pro for Xbox Cloud Gaming on Android

| Identifier | Value |
| --- | --- |
| Vendor ID | `0x2DC8` |
| Product ID | `0x2101` |

## Requirements

| Component | Purpose |
| --- | --- |
| Windows 10 or Windows 11 x64 | Operating system |
| ViGEmBus | Creates the virtual Xbox 360 controllers |
| HidHide | Prevents games from receiving duplicate input from the physical controllers |
| .NET 8 SDK | Required only when building the application from source |

Install ViGEmBus from [Nefarius](https://vigem.org/Downloads/)

Install HidHide from the [HidHide releases page](https://github.com/nefarius/HidHide/releases)

## Download and use

1. Download `SN30pro_Xcloud_Windows.zip` from the [Releases page](https://github.com/syybott/SN30pro_Xcloud_Windows/releases)
2. Extract the downloaded file
3. Connect one or more supported controllers through USB or Bluetooth
4. Run `SN30pro_Xcloud_Windows.exe`
5. Leave the application running while using the controllers
6. Press Ctrl+C to close the application and disconnect its virtual controllers

The release executable is self contained and does not require the .NET runtime. The application also remains open when started without a controller and detects supported controllers when they connect

## HidHide setup

Install HidHide before running the application. No manual HidHide configuration is required

When `SN30pro_Xcloud_Windows.exe` starts, it automatically:

* Adds itself to the HidHide Applications list
* Adds each connected supported physical controller to the HidHide Devices list
* Enables device hiding after the matching virtual Xbox 360 controller starts

Existing HidHide application and device entries are preserved. Games should see the virtual Xbox 360 controllers while the original Android or DInput controllers remain hidden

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
