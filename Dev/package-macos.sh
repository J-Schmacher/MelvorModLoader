#!/bin/bash
# Build a folder with the game's layout, without installing or modifying the app.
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
for tool in dotnet clang lipo codesign; do command -v "$tool" >/dev/null || fail "Install the developer tool: $tool"; done
output="${2:-$source_root/dist}"
mkdir -p "$output"
output="$(cd "$output" && pwd -P)"
case "$output/" in "${app:-/nonexistent}/"*) fail 'Build output must be outside the game app.' ;; esac
version=$(sed -n 's:.*<Version>\([^<]*\)</Version>.*:\1:p' "$source_root/Loader/MelvorModLoader.csproj" | head -n 1)
[ -n "$version" ] || fail 'The loader version is missing.'
name="MelvorModLoader-$version-macos"
[ -n "$app" ] || name="$name-payload"
[ ! -L "$output/$name" ] || fail 'The output package is a symbolic link.'
temporary=$(mktemp -d "$output/.build-macos.XXXXXX")
trap 'rm -rf "$temporary"' EXIT
package="$temporary/$name"
data="$package/data_MelvorModLoader_macos_arm64_x86_64"
mkdir -p "$data"
# The separate bootstrap has no Godot/game references and is AnyCPU.
cp -R "$source_root/Loader" "$temporary/Loader"
if [ -f "$source_root/Directory.Build.props" ]; then
  cp "$source_root/Directory.Build.props" "$temporary/"
fi
# Clean generated files that might exist in a developer's checkout.
find "$temporary/Loader" -type d \( -name bin -o -name obj \) -prune -exec rm -rf {} +
dotnet build "$temporary/Loader/MacOS/Bootstrap/MelvorModLoader.MacOS.csproj" -c Release -o "$temporary/bootstrap" --nologo -v q >/dev/null
if [ -n "$app" ]; then
  game_data="$app/Contents/Resources/data_GamesByMalcs.Melvor2_macos_arm64"
  [ -f "$game_data/GamesByMalcs.Melvor2.dll" ] && [ -f "$game_data/GodotSharp.dll" ] || fail 'Missing arm64 game DLLs'
  dotnet build "$temporary/Loader/MelvorModLoader.csproj" -c Release -o "$temporary/managed" \
    -p:RuntimeIdentifier=osx-arm64 -p:SelfContained=false -p:PublishReadyToRun=false \
    -p:GameData="$game_data" --nologo -v q >/dev/null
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
# Publish only this version; keep every other package and restore on failure.
backup="$temporary/previous"
if [ -d "$output/$name" ]; then mv "$output/$name" "$backup"; fi
if ! mv "$package" "$output/$name"; then
  [ ! -d "$backup" ] || mv "$backup" "$output/$name"
  fail 'Could not publish the package; the previous package was restored.'
fi
printf '%s\n' "$output/$name"
