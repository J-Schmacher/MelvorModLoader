/* macOS bridge: reuse the game's existing CLR; never create a second runtime. */
#include "gdextension.h"
#include <stdint.h>
#include <stdio.h>
#include <string.h>
#include <dlfcn.h>
#include <limits.h>
#include <mach-o/dyld.h>
#include <stdlib.h>
#include <fcntl.h>
#include <unistd.h>
#include <sys/stat.h>

typedef int32_t (*get_delegate_fn)(void *, int, void **);
typedef int32_t (*load_component_fn)(const char *, const char *, const char *, const char *, void *, void **);
typedef int32_t (*entry_fn)(void *, int32_t);
#define EXPORT __attribute__((visibility("default")))

static void log_startup(const char *message, int32_t status) {
    const char *path = getenv("MELVOR_MODLOADER_RUNTIME_LOG");
    if (!path || !*path) return;
    int fd = open(path, O_WRONLY | O_APPEND | O_NOFOLLOW | O_NONBLOCK);
    if (fd < 0) return;
    struct stat file;
    if (fstat(fd, &file) == 0 && S_ISREG(file.st_mode)) {
#if defined(__arm64__)
        const char *arch = "arm64";
#else
        const char *arch = "x86_64";
#endif
        if (status == 0) {
            dprintf(fd, "[Melvor Mod Loader] %s (%s)\n", message, arch);
        } else {
            dprintf(fd, "[Melvor Mod Loader] %s (%s, 0x%08x)\n", message, arch, (unsigned)status);
        }
    }
    close(fd);
}

static int started;
static void initialize_mods(void *userdata, GDExtensionInitializationLevel level) {
    (void)userdata;
    if (level != GDEXTENSION_INITIALIZATION_SCENE || started) return;
    started = 1;
    get_delegate_fn get_delegate = NULL;

    void *host = NULL;
    for (uint32_t i = 0; i < _dyld_image_count(); i++) {
        const char *path = _dyld_get_image_name(i);
        const char *name = strrchr(path, '/');
        if (strcmp(name ? name + 1 : path, "libhostfxr.dylib") == 0) {
            host = dlopen(path, RTLD_LAZY | RTLD_NOLOAD);
            break;
        }
    }
    if (!host) {
        log_startup("STARTUP ERROR: .NET host unavailable", 0);
        return;
    }
    get_delegate = (get_delegate_fn)dlsym(host, "hostfxr_get_runtime_delegate");
    /* The host owns its existing reference; the function address remains valid. */
    dlclose(host);
    Dl_info info;
    char assembly[PATH_MAX];
    if (!dladdr((void *)&initialize_mods, &info) || !realpath(info.dli_fname, assembly)) goto unavailable;
    char *separator = strrchr(assembly, '/');
    const char loader_filename[] = "MelvorModLoader.MacOS.dll";
    if (!separator || (size_t)(separator - assembly) + sizeof(loader_filename) >= sizeof(assembly)) goto unavailable;
    strcpy(separator + 1, loader_filename);
    const char *type = "MelvorModLoader.MacOS.Bootstrap, MelvorModLoader.MacOS";
    const char *method = "Initialize";

    if (!get_delegate) {
        log_startup("STARTUP ERROR: hostfxr_get_runtime_delegate unavailable", 0);
        return;
    }
    void *load = NULL, *entry = NULL;
    int32_t status = get_delegate(NULL, 5 /* hdt_load_assembly_and_get_function_pointer */, &load);
    if (status != 0 || !load) {
        log_startup("STARTUP ERROR: .NET runtime delegate", status);
        return;
    }
    status = ((load_component_fn)load)(assembly, type, method, NULL, NULL, &entry);
    if (status != 0 || !entry) {
        log_startup("STARTUP ERROR: loading MelvorModLoader.MacOS.dll", status);
        return;
    }
    log_startup("Native bridge ready", 0);
    int32_t result = ((entry_fn)entry)(NULL, 0);
    // The shim records the failing stage and HRESULT for managed exceptions.
    if (result != 0 && result != -2) log_startup("STARTUP ERROR: managed initialization", result);
    return;
unavailable:
    log_startup("STARTUP ERROR: bootstrap path unavailable", 0);
}

static void deinitialize_mods(void *userdata, GDExtensionInitializationLevel level) {
    (void)userdata;
    (void)level;
    /* Process-lifetime mod assemblies; no hot unloading. */
}

EXPORT GDExtensionBool melvor_mod_loader_init(GDExtensionInterfaceGetProcAddress get_proc,
        GDExtensionClassLibraryPtr library, GDExtensionInitialization *initialization) {
    (void)get_proc;
    (void)library;
    initialization->minimum_initialization_level = GDEXTENSION_INITIALIZATION_SCENE;
    initialization->userdata = NULL;
    initialization->initialize = initialize_mods;
    initialization->deinitialize = deinitialize_mods;
    return 1;
}
