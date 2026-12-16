#!/bin/bash
set -euo pipefail
mod_root="$(cd "$(dirname "$0")" 2>/dev/null && pwd -P)" || { echo "Could not open the loader folder." >&2; exit 1; }
runtime_log="$mod_root/MelvorModLoader-runtime.log"
error_prefix='[Melvor Mod Loader] STARTUP ERROR:'
if [ "$#" -eq 1 ] && [ "$1" = "--remove-autoload" ]; then
  error_prefix='[Melvor Mod Loader] UNINSTALL ERROR:'
fi

logs_are_regular() {
  local path
  for path in "$runtime_log" "$runtime_log.previous"; do
    [ ! -L "$path" ] && { [ ! -e "$path" ] || [ -f "$path" ]; } || return 1
  done
}

# Start a fresh log even if the launcher fails before starting the game.
start_runtime_log() {
  logs_are_regular || return 1
  if [ -f "$runtime_log" ]; then
    /bin/mv -f "$runtime_log" "$runtime_log.previous" || return 1
  fi
  (umask 077; set -C; : > "$runtime_log")
}

fail() {
  local message="$error_prefix $1"
  printf '%s\n' "$message" >&3
  if start_runtime_log; then
    { printf '%s\n' "$message" >> "$runtime_log"; } 2>/dev/null || :
  fi
  exit 1
}

# Steam may start the launch-option shell under Rosetta on Apple Silicon.
if [ "$#" -gt 0 ] && [ "$1" != "--remove-autoload" ] &&
   [ "${MELVOR_MODLOADER_REEXEC:-}" != 1 ] &&
   [ "$(/usr/sbin/sysctl -n hw.optional.arm64 2>/dev/null || :)" = 1 ] &&
   [ "$(/usr/bin/uname -m)" != arm64 ]; then
  export MELVOR_MODLOADER_REEXEC=1
  exec /usr/bin/arch -arm64 /bin/bash "$0" ${1+"$@"}
fi

# System utilities may print user paths. Only forward our own diagnostics.
exec 3>&2 2>/dev/null
trap 'fail "Launcher preparation failed (line $LINENO, exit $?)."' ERR

config="${MELVOR_MODLOADER_USER_CONFIG:-$HOME/Library/Application Support/Games By Malcs/Melvor Idle 2/device_settings/override.cfg}"
data_root="$mod_root/data_MelvorModLoader_macos"
processor="$data_root/user-config.awk"
[ -f "$processor" ] && [ -s "$processor" ] && [ ! -L "$processor" ] || fail "The settings helper is missing. Copy the complete package first."
case "$config" in /*) ;; *) fail "The user settings path must be absolute." ;; esac
if [ -L "$config" ] || { [ -e "$config" ] && [ ! -f "$config" ]; }; then
  fail "The user settings path is not a regular file."
fi

# Loader-only payload; individual mods are installed separately beside the app.
prepare_loader() {
  local path name folder config_file
  [ "$mod_root" = "$(dirname "$app")" ] || fail "Copy the loader beside the game app, not inside it."
  [ ! -L "$data_root" ] || fail "Loader paths must not be symbolic links."
  for folder in arm64 x86_64; do
    path="$data_root/$folder"
    [ ! -L "$path" ] || fail "Loader paths must not be symbolic links."
    for name in libmelvor_mod_loader.dylib MelvorModLoader.dll MelvorModLoader.MacOS.dll; do
      [ -s "$path/$name" ] && [ -f "$path/$name" ] && [ ! -L "$path/$name" ] || fail "Loader files are missing. Copy the complete package first."
    done
  done
  for name in melvor_mod_loader.gd melvor_mod_loader.gdextension; do
    [ -s "$data_root/$name" ] && [ ! -L "$data_root/$name" ] || fail "Loader startup files are missing."
  done
  [ ! -L "$mod_root/mods" ] || fail "The mods path must not be a symbolic link."
  # An app-internal .NET bootstrap would run first and suppress this external
  # autoload. Report it without changing or re-signing the original app.
  for config_file in "$app/Contents/MacOS/override.cfg" "$app/Contents/Resources/override.cfg"; do
    if [ -f "$config_file" ] && /usr/bin/awk '
      /^[ \t]*\[/ { inside = ($0 ~ /^[ \t]*\[dotnet\]/) }
      inside && /^[ \t]*project\/assembly_name[ \t]*=/ && $0 !~ /"GamesByMalcs\.Melvor2"/ { found=1 }
      END { exit(found ? 0 : 1) }
    ' "$config_file"; then
      fail "Another .NET loader is configured inside the app. Restore the original app first."
    fi
  done
  # Archive Utility can propagate the download attribute to the native bridges.
  for folder in arm64 x86_64; do
    path="$data_root/$folder/libmelvor_mod_loader.dylib"
    if /usr/bin/xattr -p com.apple.quarantine "$path" >/dev/null 2>&1; then
      /usr/bin/xattr -d com.apple.quarantine "$path" || fail "Could not prepare the $folder loader bridge."
    fi
  done
  mkdir -p "$mod_root/mods"
}

action=add
if [ "$#" -eq 1 ] && [ "$1" = "--remove-autoload" ]; then
  action=remove
else
  [ "$#" -gt 0 ] || fail "Use this script with %command% in the Steam launch options."
fi
desired=""
if [ "$action" = add ]; then
  steam_command=("$@")
  app=""
  game_index=-1

  # Steam supplies the original command. Resolve the bundle from that command,
  # including an optional command prefix such as arch, rather than a fixed app name.
  for ((index=0; index<${#steam_command[@]}; index++)); do
    argument="${steam_command[$index]}"
    candidate=""
    case "$argument" in
      *.app/Contents/MacOS/*) candidate="${argument%/Contents/MacOS/*}" ;;
      *.app) candidate="$argument" ;;
    esac
    if [ -n "$candidate" ] && [ -d "$candidate/Contents" ]; then
      identifier="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleIdentifier' "$candidate/Contents/Info.plist" 2>/dev/null || true)"
      if [ "$identifier" = "com.gamesbymalcs.melvoridle2" ]; then
        app="$(cd "$candidate" && pwd -P)"
        game_index="$index"
        break
      fi
    fi
  done
  [ -n "$app" ] || fail "The Steam command did not include the Melvor Idle 2 app. Check %command%."

  if executable="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "$app/Contents/Info.plist" 2>/dev/null)"; then
    [ -n "$executable" ] || fail "CFBundleExecutable is empty in Info.plist."
  else
    fail "Could not read CFBundleExecutable from Info.plist (PlistBuddy exit $?)."
  fi
  binary="$app/Contents/MacOS/$executable"
  [ -x "$binary" ] || fail "The original game executable was not found."
  prepare_loader
  loader="$data_root/melvor_mod_loader.gd"
  [ -f "$loader" ] || fail "The loader startup script is missing."
  case "$mod_root" in *$'\n'*|*$'\r'*) fail "Folder paths must not contain line breaks." ;; esac
  escaped_loader="${loader//\\/\\\\}"
  escaped_loader="${escaped_loader//\"/\\\"}"
  desired="\"*$escaped_loader\""
fi

process_config() {
  LC_ALL=C MML_CONFIG_MODE="$1" MML_CONFIG_ACTION="$action" MML_AUTOLOAD_VALUE="$desired" \
    /usr/bin/awk -f "$processor" "$input"
}
input="$config"
[ -f "$input" ] || input=/dev/null
if process_config check; then
  :
else
  status="$?"
  [ "$status" -eq 10 ] || fail "Could not read the user settings."
  previous=missing
  if [ -f "$config" ]; then
    previous="$(cksum "$config")"
    [ -w "$config" ] || fail "The user settings file is not writable."
  fi
  parent="$(dirname "$config")"
  mkdir -p "$parent"
  temporary="$(mktemp "$parent/.melvor-mod-loader-settings.XXXXXX")"
  trap 'rm -f "$temporary"' EXIT
  process_config write > "$temporary"
  current=missing
  [ ! -f "$config" ] || current="$(cksum "$config")"
  [ "$previous" = "$current" ] || fail "The user settings changed during preparation; try again."
  if [ -f "$config" ]; then chmod "$(stat -f '%Lp' "$config")" "$temporary"; fi
  mv "$temporary" "$config"
  trap - EXIT
fi
[ "$action" != remove ] || exit 0

# No path override flags: execute the game's original command and arguments.
launch=("${steam_command[@]}")
launch[$game_index]="$binary"
export MELVOR_MODLOADER_ACTIVE=1
if ! start_runtime_log; then
  printf '%s Could not create the runtime log.\n' "$error_prefix" >&3
  exit 1
fi
printf '[Melvor Mod Loader] Starting game.\n' >> "$runtime_log"

# Only the startup components write diagnostics. Never capture game or mod output.
export MELVOR_MODLOADER_RUNTIME_LOG="$runtime_log"
# Bash 3.2 needs errexit disabled to report an exec failure.
shopt -s execfail
trap - ERR
set +e
exec "${launch[@]}" 3>&- >/dev/null 2>&1
status=$?
printf '%s Could not start the game (exit %s).\n' "$error_prefix" "$status" >> "$runtime_log"
exit "$status"
