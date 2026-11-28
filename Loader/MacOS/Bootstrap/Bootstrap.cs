using System.Reflection;
using System.Runtime.Loader;

namespace MelvorModLoader.MacOS;

// No Godot or game references may be added here. hostfxr loads this tiny entry
// in a separate component context; the real loader must use the game's context.
public static class Bootstrap
{
    private static int started;

    public static int Initialize(nint argument, int size)
    {
        if (argument != 0 || size != 0) return -1;
        if (Interlocked.CompareExchange(ref started, 1, 0) != 0) return 0;
        try
        {
            var game = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name == "GamesByMalcs.Melvor2")
                ?? throw new InvalidOperationException("The original game assembly is not initialized.");
            var context = AssemblyLoadContext.GetLoadContext(game)
                ?? throw new InvalidOperationException("The original game context is unavailable.");
            var root = Path.GetDirectoryName(typeof(Bootstrap).Assembly.Location)!;
            var path = Path.GetFullPath(Path.Combine(root, "MelvorModLoader.dll"));
            var existing = context.Assemblies.FirstOrDefault(a => a.GetName().Name == "MelvorModLoader");
            if (existing != null && Path.GetFullPath(existing.Location) != path)
                throw new InvalidOperationException("Another MelvorModLoader is already loaded in the game context.");
            Console.Error.WriteLine($"[Melvor Mod Loader] game context: {context.Name ?? "Default"}");
            var loader = existing ?? context.LoadFromAssemblyPath(path);
            // Verify type identity before the first native Godot API call.
            var godot = context.LoadFromAssemblyName(new AssemblyName("GodotSharp"));
            var tree = loader.GetType("MelvorModLoader.ModContext", throwOnError: true)!.GetProperty("Tree")!.PropertyType;
            if (tree.Assembly != godot)
                throw new InvalidOperationException("Loader GodotSharp does not match the original game's GodotSharp.");
            Console.Error.WriteLine($"[Melvor Mod Loader] shared GodotSharp verified; loader context: {AssemblyLoadContext.GetLoadContext(loader)?.Name ?? "Default"}");
            loader.GetType("MelvorModLoader.Bootstrap", throwOnError: true)!
                .GetMethod("RunExternalMacOS", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null);
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine("[Melvor Mod Loader] initialization failed: " + error.GetBaseException());
            return -2;
        }
    }
}
