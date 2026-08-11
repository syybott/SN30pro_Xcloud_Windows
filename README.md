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

## Build

1. Install the 64 bit .NET 8 SDK
2. Download or clone this repository
3. Double click `BUILD-EXE.cmd`
4. Find the completed application and SHA 256 checksum in the `dist` folder

The generated executable is self contained and does not require the .NET runtime on the computer where it will be used

## HidHide setup

HidHide configuration is currently manual

1. Open HidHide Configuration Client
2. Add `SN30pro_Xcloud_Windows.exe` to the Applications list
3. Select each physical 8BitDo SN30 Pro controller in the Devices list
4. Enable device hiding

The application must remain allowed through HidHide so it can read the physical controllers. Games should see the virtual Xbox 360 controllers while the original Android or DInput controllers remain hidden

## Use

1. Connect one or more supported controllers through USB or Bluetooth
2. Run `SN30pro_Xcloud_Windows.exe`
3. Leave the application running while using the controllers
4. Press Ctrl+C to close the application and disconnect its virtual controllers

The application also remains open when started without a controller and detects supported controllers when they connect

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
