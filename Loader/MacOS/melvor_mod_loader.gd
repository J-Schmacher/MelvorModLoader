extends Node

const EXTENSION_FILE := "melvor_mod_loader.gdextension"

func _extension_path() -> String:
    return ProjectSettings.globalize_path(get_script().resource_path).get_base_dir().path_join(EXTENSION_FILE)

func _enter_tree() -> void:
    # A retained autoload must not start a second loader when the .NET bootstrap is selected.
    if ProjectSettings.get_setting("dotnet/project/assembly_name", "") == "MelvorModLoader":
        return
    # Clearing Steam's wrapper option disables native mod loading even if the
    # user's config still contains our autoload until its next settings save.
    if OS.get_name() == "macOS" and OS.get_environment("MELVOR_MODLOADER_ACTIVE") != "1":
        return
    # Wait for the main C# scene to initialize. This one-shot signal does not
    # poll the scene tree or keep a permanent per-frame callback.
    get_tree().process_frame.connect(_start_extension, CONNECT_ONE_SHOT)

func _start_extension() -> void:
    var path := _extension_path()
    if GDExtensionManager.is_extension_loaded(path):
        return
    var status := GDExtensionManager.load_extension(path)
    if status != GDExtensionManager.LOAD_STATUS_OK:
        push_warning("Melvor Mod Loader: extension could not load (%s)" % status)
