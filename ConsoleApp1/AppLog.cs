using System.Text;

namespace HidToViGEm;

internal static class AppLog
{
    private static readonly object Sync = new();
    private static StreamWriter? _writer;

    public static string FilePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SN30 Pro XCloud Windows",
        "Logs",
        "SN30pro_Xcloud_Windows.log");

    public static void Initialize()
    {
        string? directory = Path.GetDirectoryName(FilePath);
        if (directory is not null)
        {
            Directory.CreateDirectory(directory);
        }

        RotateIfNeeded();

        _writer = new StreamWriter(FilePath, append: true, new UTF8Encoding(false))
        {
            AutoFlush = true
        };

        var synchronizedWriter = TextWriter.Synchronized(new TimestampTextWriter(_writer));
        Console.SetOut(synchronizedWriter);
        Console.SetError(synchronizedWriter);
        Console.WriteLine("Application started");
    }

    private static void RotateIfNeeded()
    {
        var log = new FileInfo(FilePath);
        if (!log.Exists || log.Length < 1_000_000)
        {
            return;
        }

        string previousLog = Path.ChangeExtension(FilePath, ".previous.log");
        File.Move(FilePath, previousLog, overwrite: true);
    }

    private sealed class TimestampTextWriter(TextWriter inner) : TextWriter
    {
        public override Encoding Encoding => inner.Encoding;

        public override void WriteLine(string? value)
        {
            lock (Sync)
            {
                inner.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {value}");
            }
        }
    }
}
