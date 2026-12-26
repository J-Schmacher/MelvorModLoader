#!/bin/bash
# Build and place the loader beside the game, from a sibling source checkout.
set -euo pipefail
# Filesystem and compiler diagnostics can contain private paths.
exec 3>&2 2>/dev/null
trap 'printf "Installation failed (line %s, exit %s).\n" "$LINENO" "$?" >&3' ERR
fail() { printf '%s\n' "$1" >&3; exit 1; }
[ "$#" -eq 0 ] || fail 'Usage: /bin/bash ./Dev/build-macos.sh (from MelvorModLoader_src beside the game app)'
[ "$(uname -s)" = Darwin ] || fail 'Run this build on macOS.'
source_root="$(cd "$(dirname "$0")/.." && pwd -P)"
game="$(dirname "$source_root")"
app=""
for candidate in "$game"/*.app; do
  [ -d "$candidate/Contents" ] || continue
  identifier="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleIdentifier' "$candidate/Contents/Info.plist" 2>/dev/null || true)"
  if [ "$identifier" = com.gamesbymalcs.melvoridle2 ]; then
    [ -z "$app" ] || fail 'More than one Melvor Idle 2 app was found beside the source folder.'
    app="$candidate"
  fi
done
[ -n "$app" ] || fail 'Place MelvorModLoader_src beside Melvor2.app in the Steam game folder.'
items=(data_MelvorModLoader_macos_arm64_x86_64 melvor-mod-loader.sh uninstall-melvor-mod-loader.command README.txt)
for item in "${items[@]}"; do
  destination="$game/$item"
  [ ! -L "$destination" ] || fail "Cannot replace a symbolic link: $item"
  if [ -e "$destination" ]; then
    if [ "$item" = "${items[0]}" ]; then [ -d "$destination" ] || fail "Not a directory: $item"
    else [ -f "$destination" ] || fail "Not a regular file: $item"; fi
  fi
done
temporary="$(mktemp -d "$game/.mml-build.XXXXXX")"
mkdir "$temporary/previous"
replacing=false
cleanup() {
  local status=$? item restored=true
  trap - EXIT
  if [ "$replacing" = true ]; then
    for item in "${items[@]}"; do
      if [ -e "$temporary/previous/$item" ]; then
        if ! rm -rf -- "$game/$item" || ! mv "$temporary/previous/$item" "$game/$item"; then restored=false; fi
      elif [ ! -e "$package/$item" ]; then
        rm -rf -- "$game/$item" || restored=false
      fi
    done
  fi
  if [ "$restored" = true ]; then rm -rf -- "$temporary"
  else printf 'Previous files were kept for recovery in the game folder under %s/previous\n' "${temporary##*/}" >&3; fi
  exit "$status"
}
trap cleanup EXIT
trap 'exit 130' INT
trap 'exit 143' TERM
/bin/bash "$source_root/Dev/package-macos.sh" "$app" "$temporary" >/dev/null 2>&3
packages=("$temporary"/MelvorModLoader-*-macos)
[ "${#packages[@]}" -eq 1 ] && [ -d "${packages[0]}" ] || fail 'The package build did not produce one loader folder.'
package="${packages[0]}"
for item in "${items[@]}"; do
  [ -e "$package/$item" ] || fail "The package is missing $item"
done
replacing=true
for item in "${items[@]}"; do
  if [ -e "$game/$item" ]; then
    mv "$game/$item" "$temporary/previous/$item"
  fi
  mv "$package/$item" "$game/$item"
done
replacing=false
printf '\nLoader built and placed beside the game app.\n'
printf 'Add this line in Steam > Properties > General > Launch Options:\n'
printf '/bin/bash ./melvor-mod-loader.sh %%command%%\n'
