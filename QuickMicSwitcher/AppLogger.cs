using System;
using System.IO;
using System.Text;

namespace QuickMicSwitcher;

internal enum AppLogLevel
{
    Debug,
    Info,
    Warning,
    Error
}

internal static class AppLogger
{
    private static readonly object SyncRoot = new();
    private const long MaxLogFileSizeBytes = 2 * 1024 * 1024;
    private const int MaxArchiveCount = 3;

    public static string LogFilePath => AppPaths.LogFilePath;

    public static void Debug(string source, string message)
    {
        Write(AppLogLevel.Debug, source, message);
    }

    public static void Info(string source, string message)
    {
        Write(AppLogLevel.Info, source, message);
    }

    public static void Warning(string source, string message)
    {
        Write(AppLogLevel.Warning, source, message);
    }

    public static void Error(string source, string message, Exception? exception = null)
    {
        Write(AppLogLevel.Error, source, message, exception);
    }

    private static void Write(AppLogLevel level, string source, string message, Exception? exception = null)
    {
        var safeSource = string.IsNullOrWhiteSpace(source) ? "Unknown" : source.Trim();
        var safeMessage = string.IsNullOrWhiteSpace(message) ? "(empty)" : message.Trim();
        var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
        var line = $"[{timestamp}] [{level}] [{safeSource}] {safeMessage}";

        try
        {
            lock (SyncRoot)
            {
                AppPaths.EnsureAppDataDirectory();
                RotateIfNeededUnsafe();

                using var stream = new FileStream(LogFilePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

                writer.WriteLine(line);
                if (exception != null)
                {
                    writer.WriteLine(exception);
                }
            }
        }
        catch
        {
            // Logging must never crash the app.
        }
    }

    private static void RotateIfNeededUnsafe()
    {
        if (!File.Exists(LogFilePath))
        {
            return;
        }

        var currentInfo = new FileInfo(LogFilePath);
        if (currentInfo.Length < MaxLogFileSizeBytes)
        {
            return;
        }

        for (var index = MaxArchiveCount - 1; index >= 1; index--)
        {
            var sourceArchivePath = $"{LogFilePath}.{index}";
            var destinationArchivePath = $"{LogFilePath}.{index + 1}";

            if (!File.Exists(sourceArchivePath))
            {
                continue;
            }

            if (File.Exists(destinationArchivePath))
            {
                File.Delete(destinationArchivePath);
            }

            File.Move(sourceArchivePath, destinationArchivePath);
        }

        var firstArchivePath = $"{LogFilePath}.1";
        if (File.Exists(firstArchivePath))
        {
            File.Delete(firstArchivePath);
        }

        File.Move(LogFilePath, firstArchivePath);
    }
}
