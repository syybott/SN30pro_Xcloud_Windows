SN30PRO XCLOUD WINDOWS EXE BUILD KIT

REQUIREMENT

Install the 64-bit .NET 8 SDK from:
https://dotnet.microsoft.com/download/dotnet/8.0

The SDK is required to build. The finished executable is self-contained and
does not require users to install .NET.

BUILD

1. Keep the complete repository together in one folder.
2. Double-click BUILD-EXE.cmd.
3. Wait for BUILD COMPLETE.
4. Find the finished application in the dist folder.

The first build downloads HidSharp, Nefarius.ViGEm.Client, and the required
.NET build packages from the official NuGet service.

OUTPUT

dist\SN30pro_Xcloud_Windows.exe
dist\SN30pro_Xcloud_Windows.exe.sha256

The SHA-256 file can be used to verify that the executable was copied or
downloaded without corruption.
