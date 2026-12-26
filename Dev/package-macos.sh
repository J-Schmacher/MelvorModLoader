#!/bin/bash
# Build a zip with the game's layout, without installing or modifying the app.
set -euo pipefail
# Filesystem and compiler diagnostics can contain private paths.
exec 3>&2 2>/dev/null
trap 'printf "Packaging failed (line %s, exit %s).\n" "$LINENO" "$?" >&3' ERR
fail() { printf '%s\n' "$1" >&3; exit 1; }
[ "$#" -ge 1 ] && [ "$#" -le 2 ] || fail 'Usage: Dev/package-macos.sh "<game folder>/Melvor2.app" [output directory]; pass --payload-only instead of the game app to build without game files'
[ "$(uname -s)" = Darwin ] || fail 'Build this package on macOS.'
source_root="$(cd "$(dirname "$0")/.." && pwd -P)"
app=""
if [ "$1" != --payload-only ]; then
  app="$(cd "$1" && pwd -P)"
  [ -f "$app/Contents/Info.plist" ] || fail 'The game app was not found.'
  [ "$(/usr/libexec/PlistBuddy -c 'Print :CFBundleIdentifier' "$app/Contents/Info.plist")" = com.gamesbymalcs.melvoridle2 ] || fail 'Select the Melvor Idle 2 game app.'
fi
for tool in dotnet clang lipo codesign ditto; do command -v "$tool" >/dev/null || fail "Install the developer tool: $tool"; done
output="${2:-$source_root/dist}"
# Check the existing parent before creating an output directory.
parent="$output"
while [ ! -d "$parent" ]; do parent="$(dirname "$parent")"; done
case "$(cd "$parent" && pwd -P)/" in *.app/*) fail 'Build output must be outside the game app.' ;; esac
mkdir -p "$output"
output="$(cd "$output" && pwd -P)"
case "$output/" in *.app/*) fail 'Build output must be outside the game app.' ;; esac
version=$(sed -n 's:.*<Version>\([^<]*\)</Version>.*:\1:p' "$source_root/Loader/MelvorModLoader.csproj" | head -n 1)
[ -n "$version" ] || fail 'The loader version is missing.'
name="MelvorModLoader-$version-macos"
[ -n "$app" ] || name="$name-payload"
archive="$output/$name.zip"
[ ! -L "$archive" ] && { [ ! -e "$archive" ] || [ -f "$archive" ]; } || fail 'Invalid output archive path.'
temporary=$(mktemp -d "$output/.build-macos.XXXXXX")
trap 'rm -rf "$temporary"' EXIT
package="$temporary/$name"
data="$package/data_MelvorModLoader_macos_arm64_x86_64"
mkdir -p "$data"
# The separate bootstrap has no Godot/game references and is AnyCPU.
cp -R "$source_root/Loader" "$temporary/Loader"
cp "$source_root/Directory.Build.props" "$temporary/"
# Clean generated files that might exist in a developer's checkout.
find "$temporary/Loader" -type d \( -name bin -o -name obj \) -prune -exec rm -rf {} +
dotnet build "$temporary/Loader/MacOS/Bootstrap/MelvorModLoader.MacOS.csproj" -c Release -o "$temporary/bootstrap" --nologo -v q >/dev/null
if [ -n "$app" ]; then
  # Use the selected app even if it was renamed.
  env -u GameData -u RuntimeIdentifier dotnet build "$temporary/Loader/MelvorModLoader.csproj" -c Release -o "$temporary/managed" \
    -p:GameDir="$(dirname "$app")" -p:GamePlatform=macos -p:GameApp="$app" --nologo -v q >/dev/null ||
    fail 'Could not build the loader. Check the game DLLs in the selected app.'
  cp "$temporary/managed/MelvorModLoader.dll" "$data/"
fi
cp "$temporary/bootstrap/MelvorModLoader.MacOS.dll" "$data/"
bridge="$data/libmelvor_mod_loader.dylib"
for architecture in arm64 x86_64; do
  minimum=11.0; [ "$architecture" != x86_64 ] || minimum=10.13
  clang -arch "$architecture" -mmacosx-version-min="$minimum" -std=c11 -Wall -Wextra -Werror \
    -fvisibility=hidden -dynamiclib -Wl,-install_name,@rpath/libmelvor_mod_loader.dylib \
    -I "$source_root/Loader/MacOS/Native" "$source_root/Loader/MacOS/Native/bridge.c" \
    -o "$temporary/$architecture.dylib"
done
lipo -create "$temporary/arm64.dylib" "$temporary/x86_64.dylib" -output "$bridge"
codesign --force --sign - --timestamp=none "$bridge"
codesign --verify --strict --all-architectures "$bridge"
for file in melvor-mod-loader.sh uninstall-melvor-mod-loader.command; do
  cp "$source_root/Loader/MacOS/$file" "$package/"
done
for file in melvor_mod_loader.gd melvor_mod_loader.gdextension user-config.awk; do
  cp "$source_root/Loader/MacOS/$file" "$data/"
done
chmod 755 "$package/melvor-mod-loader.sh" "$package/uninstall-melvor-mod-loader.command"
cp "$source_root/LICENSE" "$data/LICENSE.txt"
cp "$source_root/Loader/MacOS/Native/LICENSE.Godot" "$data/GODOT-LICENSE.txt"
cp "$source_root/Loader/MacOS/README.txt" "$package/README.txt"
# Put the loader files at the root of the zip. Replace the previous zip only after compression succeeds.
ditto -c -k --norsrc "$package" "$temporary/$name.zip"
mv -f "$temporary/$name.zip" "$archive"
printf '%s\n' "$archive"
