using System;
using System.IO;

namespace MelvorModLoader;

// Shared by the macOS shim and the loader. Only write fixed stages and numeric codes.
internal static class MacStartupLog
{
    internal static string Describe(Exception error)
    {
        // Keep the .NET category when a filesystem exception wraps a native error.
        var cause = error;
        while (cause is System.Reflection.TargetInvocationException or TypeInitializationException
               && cause.InnerException != null)
            cause = cause.InnerException;
        string category = cause switch
        {
            DirectoryNotFoundException => "directory missing",
            FileNotFoundException => "file missing",
            BadImageFormatException => "invalid binary",
            FileLoadException => "assembly load failed",
            UnauthorizedAccessException => "access denied",
            IOException => "I/O failure",
            TypeLoadException => "type unavailable",
            MissingMemberException => "member unavailable",
            InvalidOperationException => "invalid state",
            _ => "unexpected failure"
        };
        return $"{category} (0x{cause.HResult:X8})";
    }

    internal static void Write(string message)
    {
        try
        {
            string? path = Environment.GetEnvironmentVariable("MELVOR_MODLOADER_RUNTIME_LOG");
            if (string.IsNullOrEmpty(path) || !File.Exists(path) || new FileInfo(path).LinkTarget != null) return;
            File.AppendAllText(path, $"[Melvor Mod Loader] {message}\n");
        }
        catch (Exception)
        {
            // Diagnostics must not interfere with the game starting.
        }
    }
}
