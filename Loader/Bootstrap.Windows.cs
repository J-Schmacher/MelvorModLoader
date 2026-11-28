using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace MelvorModLoader;

// The .NET entry point owns game initialization on Windows.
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

    // The same four steps Godot generates as the entry point of every C# game (GodotPlugins.Game.Main),
    // with the game's own assembly registered as the one that holds the game scripts.
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void StartGame(nint godotDllHandle, nint outManagedCallbacks, nint unmanagedCallbacks, int unmanagedCallbacksSize)
    {
        DllImportResolver resolver = new Godot.NativeInterop.GodotDllImportResolver(godotDllHandle).OnResolveDllImport;
        NativeLibrary.SetDllImportResolver(typeof(Godot.GodotObject).Assembly, resolver);
        Godot.NativeInterop.NativeFuncs.Initialize(unmanagedCallbacks, unmanagedCallbacksSize);
        Godot.Bridge.ManagedCallbacks.Create(outManagedCallbacks);
        Godot.Bridge.ScriptManagerBridge.LookupScriptsInAssembly(typeof(GamesByMalcs.Melvor2.Game).Assembly);
    }

    static string FindGameDataDir()
    {
        string expected = Path.Combine(GameRoot, "data_GamesByMalcs.Melvor2_windows_x86_64");
        if (File.Exists(Path.Combine(expected, GameAssemblyName + ".dll")))
            return expected;
        foreach (string dir in Directory.GetDirectories(GameRoot, "data_*"))
            if (File.Exists(Path.Combine(dir, GameAssemblyName + ".dll")))
                return dir;
        throw new DirectoryNotFoundException($"The game's data folder was not found ({GameAssemblyName}.dll). The mod loader must be installed into the game folder.");
    }
}
