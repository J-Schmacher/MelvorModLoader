using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;

namespace MelvorModLoader;

internal static partial class Bootstrap
{
    // The game's own entry point has already initialized NativeFuncs, Marshaling
    // and the import resolver, in that order. Reuse that GodotSharp instance.
    public static void RunExternalMacOS()
    {
        InitializePaths("../..");
        Log.Write("macOS external startup");
        var game = AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(assembly => assembly.GetName().Name == GameAssemblyName)
            ?? throw new InvalidOperationException("The original game assembly must be loaded first.");
        ConfigureGameAssemblies(FindExternalGameData(game), reuseLoadedAssemblies: true);
        StartLoader();
        Log.Write("Loader scheduled");
    }

    internal static void MacLoaderStarted() => MacStartupLog.Write("Loader started.");

    internal static void MacLoaderFailed(Exception error)
    {
        string detail = MacStartupLog.Describe(error);
        MacStartupLog.Write("STARTUP ERROR: loader startup - " + detail);
        Log.Write("Loader ERROR: " + detail);
    }

    static string FindExternalGameData(Assembly game)
    {
        if (!string.IsNullOrEmpty(game.Location)) return Path.GetDirectoryName(game.Location)!;
        // Godot can load managed assemblies from streams. In that case Location
        // is empty; locate only the running game's matching data folder.
        string directory = Path.GetDirectoryName(Environment.ProcessPath) ?? "";
        string folder = Path.Combine(directory, "../Resources/data_GamesByMalcs.Melvor2_macos_" +
            (RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "arm64" : "x86_64"));
        if (!File.Exists(Path.Combine(folder, GameAssemblyName + ".dll")))
            throw new DirectoryNotFoundException("The running game's managed data folder is unavailable.");
        return Path.GetFullPath(folder);
    }
}
