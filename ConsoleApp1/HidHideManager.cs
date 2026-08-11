using System.Diagnostics;
using System.Runtime.Versioning;
using System.Text.Json;
using Microsoft.Win32;

namespace HidToViGEm;

internal interface IHidHideManager
{
    bool IsReady { get; }
    Task<bool> PrepareApplicationAsync(string applicationPath, CancellationToken cancellationToken);
    Task<bool> HideDeviceAsync(string symbolicLink, CancellationToken cancellationToken);
}

[SupportedOSPlatform("windows")]
internal sealed class HidHideCliManager : IHidHideManager, IDisposable
{
    private const string InstallRegistryPath =
        @"SOFTWARE\Nefarius Software Solutions e.U.\Nefarius Software Solutions e.U. HidHide";
    private readonly string _cliPath;
    private readonly SemaphoreSlim _cliLock = new(1, 1);

    private HidHideCliManager(string cliPath)
    {
        _cliPath = cliPath;
    }

    public bool IsReady { get; private set; }

    public static bool TryCreate(out HidHideCliManager? manager, out string diagnostic)
    {
        foreach (string candidate in GetCliCandidates())
        {
            if (!File.Exists(candidate))
            {
                continue;
            }

            manager = new HidHideCliManager(candidate);
            diagnostic = $"HidHide CLI found: {candidate}";
            return true;
        }

        manager = null;
        diagnostic = "HidHide CLI was not found. Physical controllers will remain visible.";
        return false;
    }

    public async Task<bool> PrepareApplicationAsync(
        string applicationPath,
        CancellationToken cancellationToken)
    {
        if (!applicationPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Path.GetFileName(applicationPath), "dotnet.exe", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("HidHide setup requires the published SN30pro_Xcloud_Windows.exe.");
            return false;
        }

        await _cliLock.WaitAsync(cancellationToken);

        try
        {
            CliResult applications = await RunCliAsync(cancellationToken, "--app-list");
            if (!applications.Succeeded)
            {
                ReportFailure("read the allowed application list", applications);
                return false;
            }

            if (!applications.StandardOutput.Contains(
                    $"--app-reg \"{applicationPath}\"",
                    StringComparison.OrdinalIgnoreCase))
            {
                CliResult register = await RunCliAsync(
                    cancellationToken,
                    "--app-reg",
                    applicationPath);

                if (!register.Succeeded)
                {
                    ReportFailure("allow the application through HidHide", register);
                    return false;
                }
            }

            CliResult verification = await RunCliAsync(cancellationToken, "--app-list");
            IsReady = verification.Succeeded && verification.StandardOutput.Contains(
                $"--app-reg \"{applicationPath}\"",
                StringComparison.OrdinalIgnoreCase);

            Console.WriteLine(IsReady
                ? "HidHide application access confirmed."
                : "HidHide could not confirm application access. Physical controllers will remain visible.");

            return IsReady;
        }
        finally
        {
            _cliLock.Release();
        }
    }

    public async Task<bool> HideDeviceAsync(
        string symbolicLink,
        CancellationToken cancellationToken)
    {
        if (!IsReady)
        {
            return false;
        }

        await _cliLock.WaitAsync(cancellationToken);

        try
        {
            CliResult allDevices = await RunCliAsync(cancellationToken, "--dev-all");
            if (!allDevices.Succeeded)
            {
                ReportFailure("enumerate HidHide devices", allDevices);
                return false;
            }

            string? instancePath = FindDeviceInstancePath(allDevices.StandardOutput, symbolicLink);
            if (instancePath is null)
            {
                Console.WriteLine("HidHide could not match the physical controller to a device instance.");
                return false;
            }

            CliResult hide = await RunCliAsync(
                cancellationToken,
                "--dev-hide",
                instancePath,
                "--cloak-on");

            if (!hide.Succeeded)
            {
                ReportFailure("hide the physical controller", hide);
                return false;
            }

            CliResult hiddenDevices = await RunCliAsync(cancellationToken, "--dev-list");
            CliResult cloakState = await RunCliAsync(cancellationToken, "--cloak-state");
            bool hidden = hiddenDevices.Succeeded && hiddenDevices.StandardOutput.Contains(
                instancePath,
                StringComparison.OrdinalIgnoreCase);
            bool cloakEnabled = cloakState.Succeeded && cloakState.StandardOutput.Contains(
                "--cloak-on",
                StringComparison.OrdinalIgnoreCase);

            if (!hidden || !cloakEnabled)
            {
                Console.WriteLine("HidHide configuration could not be verified. Physical input may remain visible.");
                return false;
            }

            Console.WriteLine($"Physical controller hidden through HidHide: {instancePath}");
            return true;
        }
        finally
        {
            _cliLock.Release();
        }
    }

    public void Dispose()
    {
        _cliLock.Dispose();
    }

    private static IEnumerable<string> GetCliCandidates()
    {
        using RegistryKey classesRoot = RegistryKey.OpenBaseKey(
            RegistryHive.ClassesRoot,
            RegistryView.Registry64);
        using RegistryKey? installKey = classesRoot.OpenSubKey(InstallRegistryPath);

        if (installKey?.GetValue("Path") is string installedPath && installedPath.Length > 0)
        {
            yield return Path.Combine(installedPath, "x64", "HidHideCLI.exe");
            yield return Path.Combine(installedPath, "HidHideCLI.exe");
        }

        yield return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "Nefarius Software Solutions",
            "HidHide",
            "x64",
            "HidHideCLI.exe");
    }

    private async Task<CliResult> RunCliAsync(
        CancellationToken cancellationToken,
        params string[] arguments)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = _cliPath,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = new Process { StartInfo = startInfo };
        process.Start();
        Task<string> outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        Task<string> errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        return new CliResult(
            process.ExitCode,
            await outputTask,
            await errorTask);
    }

    private static string? FindDeviceInstancePath(string json, string symbolicLink)
    {
        using JsonDocument document = JsonDocument.Parse(json);

        foreach (JsonElement group in document.RootElement.EnumerateArray())
        {
            if (!group.TryGetProperty("devices", out JsonElement devices))
            {
                continue;
            }

            foreach (JsonElement device in devices.EnumerateArray())
            {
                string? candidateLink = device.GetProperty("symbolicLink").GetString();
                if (!string.Equals(candidateLink, symbolicLink, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                return device.GetProperty("deviceInstancePath").GetString();
            }
        }

        return null;
    }

    private static void ReportFailure(string action, CliResult result)
    {
        string detail = string.IsNullOrWhiteSpace(result.StandardError)
            ? result.StandardOutput.Trim()
            : result.StandardError.Trim();
        Console.WriteLine($"HidHide failed to {action}: {detail}");
    }

    private sealed record CliResult(int ExitCode, string StandardOutput, string StandardError)
    {
        public bool Succeeded => ExitCode == 0;
    }
}
