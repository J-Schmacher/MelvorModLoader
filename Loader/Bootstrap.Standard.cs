using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace MelvorModLoader;

// On Windows and Linux, the loader takes the game's place as the .NET entry point.
internal static partial class Bootstrap
{
    // Keep Godot/game references out of this method until the resolver is installed.
    public static void Run(nint godotDllHandle, nint outManagedCallbacks, nint unmanagedCallbacks, int unmanagedCallbacksSize)
    {
        InitializePaths("..");
        ConfigureGameAssemblies(FindGameDataDir());
        StartGame(godotDllHandle, outManagedCallbacks, unmanagedCallbacks, unmanagedCallbacksSize);
        Log.Write("Game started");
        StartLoader();
    }

    // The same steps, in the same order, Godot generates as the entry point of every C# game (GodotPlugins.Game.Main),
    // with the game's own assembly registered as the one that holds the game scripts. Godot 4.8 added
    // Marshaling.Initialize: it reads the engine's String/Array memory layout, and without it every string the engine
    // hands to C# is read at the wrong offsets (the game aborts right after the splash screen).
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void StartGame(nint godotDllHandle, nint outManagedCallbacks, nint unmanagedCallbacks, int unmanagedCallbacksSize)
    {
        Godot.NativeInterop.NativeFuncs.Initialize(unmanagedCallbacks, unmanagedCallbacksSize);
        Godot.NativeInterop.Marshaling.Initialize();
        DllImportResolver resolver = new Godot.NativeInterop.GodotDllImportResolver(godotDllHandle).OnResolveDllImport;
        NativeLibrary.SetDllImportResolver(typeof(Godot.GodotObject).Assembly, resolver);
        Godot.Bridge.ManagedCallbacks.Create(outManagedCallbacks);
        Godot.Bridge.ScriptManagerBridge.LookupScriptsInAssembly(typeof(GamesByMalcs.Melvor2.Game).Assembly);
    }

    static string FindGameDataDir()
    {
        string platform = OperatingSystem.IsLinux() ? "linuxbsd" : "windows";
        string expected = Path.Combine(GameRoot, $"data_GamesByMalcs.Melvor2_{platform}_x86_64");
        if (File.Exists(Path.Combine(expected, GameAssemblyName + ".dll")))
            return expected;
        foreach (string dir in Directory.GetDirectories(GameRoot, "data_*"))
            if (File.Exists(Path.Combine(dir, GameAssemblyName + ".dll")))
                return dir;
        throw new DirectoryNotFoundException($"The game's data folder was not found ({GameAssemblyName}.dll). The mod loader must be installed into the game folder.");
    }
}
