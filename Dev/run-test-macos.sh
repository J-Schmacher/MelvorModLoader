#!/bin/bash
# Run the shared TestHarness through the external macOS loader.
# Same controls as run-test.ps1: --window, --only GROUP, --timeout SECONDS.
set -euo pipefail
# Filesystem and compiler diagnostics can contain private paths.
exec 3>&2 2>/dev/null
trap 'printf "Test run failed (line %s, exit %s).\n" "$LINENO" "$?" >&3' ERR
usage() {
  printf 'Usage: Dev/run-test-macos.sh "<game folder>/Melvor2.app" [--window] [--only GROUP] [--timeout SECONDS] [--arch arm64|x86_64]\n'
}
fail() { printf '%s\n' "$1" >&3; exit 1; }
if [ "$#" -eq 0 ] || [ "$1" = --help ]; then usage; exit 0; fi
app_argument="$1"; shift
window=false; only=""; timeout=180; architecture="$(uname -m)"
while [ "$#" -gt 0 ]; do
  case "$1" in
    --window) window=true; shift ;;
    --only|--timeout|--arch)
      [ "$#" -ge 2 ] || fail "Missing value for $1"
      case "$1" in --only) only="$2" ;; --timeout) timeout="$2" ;; --arch) architecture="$2" ;; esac
      shift 2 ;;
    *) usage >&3; fail "Unknown option." ;;
  esac
done
[ "$(uname -s)" = Darwin ] || fail 'Run this script on macOS.'
case "$timeout" in ''|*[!0-9]*) fail 'The timeout must be a positive number of seconds.' ;; esac
[ "$timeout" -gt 0 ] || fail 'The timeout must be positive.'
case "$architecture" in arm64|x86_64) ;; *) fail 'Select --arch arm64 or --arch x86_64.' ;; esac
command -v dotnet >/dev/null || fail 'Install the .NET 10 SDK first.'
source_root="$(cd "$(dirname "$0")/.." && pwd -P)"
app="$(cd "$app_argument" && pwd -P)"
[ "$(/usr/libexec/PlistBuddy -c 'Print :CFBundleIdentifier' "$app/Contents/Info.plist")" = com.gamesbymalcs.melvoridle2 ] || fail 'Select the Melvor Idle 2 game app.'
executable="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "$app/Contents/Info.plist")"
binary="$app/Contents/MacOS/$executable"
game="$(dirname "$app")"
loader="$game/data_MelvorModLoader_macos/$architecture"
game_data="$app/Contents/Resources/data_GamesByMalcs.Melvor2_macos_$architecture"
launcher="$game/melvor-mod-loader.sh"
mod="$game/mods/_TestHarness"
out="$source_root/Dev/test-out.txt"
[ -x "$binary" ] && [ -f "$launcher" ] && [ -f "$loader/MelvorModLoader.dll" ] || fail 'Install the macOS loader beside the game app first.'
[ -f "$game_data/GamesByMalcs.Melvor2.dll" ] || fail "The game data for $architecture is missing."
[ ! -e "$mod" ] && [ ! -L "$mod" ] || fail 'mods/_TestHarness already exists; move it aside before running tests.'
[ ! -L "$game/mods" ] || fail 'The mods directory must not be a symbolic link.'
if /usr/bin/pgrep -x "$executable" >/dev/null; then fail 'Quit the game before running the test harness.'; fi
for name in CheatMenu BulkSell ActionQueue Multitask Merchant SaveBackup; do
  [ -f "$game/mods/$name/$name.dll" ] || fail "Install the shared harness dependency: $name"
done

user_dir="$HOME/Library/Application Support/Games By Malcs/Melvor Idle 2"
device="$user_dir/device_settings"
appid="$game/steam_appid.txt"
[ ! -L "$device" ] && [ ! -L "$appid" ] || fail 'Test settings must not be symbolic links.'
for path in "$device/deviceSettings.json" "$device/override.cfg"; do
  [ ! -L "$path" ] && { [ ! -e "$path" ] || [ -f "$path" ]; } || fail 'Device settings must be regular files.'
done
keep="$(mktemp -d "${TMPDIR:-/tmp}/mml-test.XXXXXX")"
had_device=false; had_appid=false; ready=false; owns_mod=false; game_pid=""
cleanup() {
  local status=$? path relative
  trap - EXIT INT TERM
  if [ -n "$game_pid" ]; then
    kill -TERM "$game_pid" 2>/dev/null || true
    sleep 1
    kill -KILL "$game_pid" 2>/dev/null || true
    wait "$game_pid" 2>/dev/null || true
  fi
  if [ "$owns_mod" = true ]; then rm -rf "$mod"; fi
  if [ "$ready" = true ]; then
    # Restore the same device/user settings that the Windows runner preserves.
    if [ -d "$device" ]; then
      find "$device" -maxdepth 1 -type f -exec rm -f {} +
    fi
    if [ "$had_device" = true ]; then
      mkdir -p "$device"
      find "$keep/device" -maxdepth 1 -type f -exec cp -p {} "$device/" \;
    elif [ -d "$device" ]; then rmdir "$device" 2>/dev/null || true; fi
    if [ -d "$keep/steam" ]; then
      while IFS= read -r -d '' path; do
        relative="${path#"$keep/steam/"}"
        mkdir -p "$(dirname "$user_dir/steam/$relative")"
        cp -p "$path" "$user_dir/steam/$relative"
      done < <(find "$keep/steam" -type f -name userSettings.json -print0)
    fi
    if [ "$had_appid" = true ]; then cp -p "$keep/steam_appid.txt" "$appid"; else rm -f "$appid"; fi
  fi
  rm -rf "$keep"
  exit "$status"
}
trap cleanup EXIT
trap 'exit 130' INT
trap 'exit 143' TERM
if [ -d "$device" ]; then
  had_device=true
  mkdir -p "$keep/device"
  find "$device" -maxdepth 1 -type f -exec cp -p {} "$keep/device/" \;
fi
if [ -d "$user_dir/steam" ]; then
  while IFS= read -r -d '' path; do
    relative="${path#"$user_dir/steam/"}"
    mkdir -p "$(dirname "$keep/steam/$relative")"
    cp -p "$path" "$keep/steam/$relative"
  done < <(find "$user_dir/steam" -type f -name userSettings.json -print0)
fi
if [ -e "$appid" ]; then
  [ -f "$appid" ] || fail 'steam_appid.txt is not a regular file.'
  cp -p "$appid" "$keep/steam_appid.txt"
  had_appid=true
fi
ready=true
owns_mod=true
dotnet build "$source_root/Dev/TestHarness/TestHarness.csproj" -c Release -o "$mod" \
  -p:GameRoot="$game" -p:GameData="$game_data" -p:LoaderDir="$loader" --nologo -v q >/dev/null

if [ "$window" = true ]; then
  mkdir -p "$device"
  cat > "$device/deviceSettings.json" <<'SETTINGS'
{"Display":{"ScreenMode":1,"DisplaySize":{"Width":1600,"Height":900},"Screen":-1,"WindowPosition":{"X":100,"Y":60,"Width":1600,"Height":900},"AlwaysOnTop":false,"KeepDeviceScreenOn":false,"VSync":true,"ParticleEffects":true,"Animations":true,"UIScale":1,"MaxFPS":60},"Debug":{"LoadLocalDataPackages":false}}
SETTINGS
  cat > "$device/override.cfg" <<'SETTINGS'
config_version=5
[display]
window/size/mode=0
window/size/initial_position_type=0
window/size/initial_position=Vector2i(100, 60)
window/size/initial_screen=-1
window/size/borderless=false
window/size/window_width_override=1600
window/size/window_height_override=900
SETTINGS
fi
printf '3218350\n' > "$appid"
rm -f "$out"
export MML_TEST=1 MML_TEST_OUT="$out" MML_ONLY="$only"
export MELVOR_MODLOADER_USER_CONFIG="$device/override.cfg"
arguments=(--audio-driver Dummy)
[ "$window" = true ] || arguments+=(--headless)
cd "$game"
/bin/bash "$launcher" /usr/bin/arch "-$architecture" "$binary" "${arguments[@]}" 2>&3 &
game_pid=$!
SECONDS=0
while kill -0 "$game_pid" 2>/dev/null; do
  if [ "$SECONDS" -ge "$timeout" ]; then
    kill -TERM "$game_pid" 2>/dev/null || true
    sleep 1
    kill -KILL "$game_pid" 2>/dev/null || true
    wait "$game_pid" 2>/dev/null || true
    game_pid=""
    fail "Test run timed out after $timeout seconds."
  fi
  sleep 1
done
status=0
wait "$game_pid" || status=$?
game_pid=""
if [ -f "$out" ]; then printf 'Test results are in Dev/test-out.txt.\n'; else printf 'No test output was produced.\n' >&3; status=1; fi
exit "$status"
