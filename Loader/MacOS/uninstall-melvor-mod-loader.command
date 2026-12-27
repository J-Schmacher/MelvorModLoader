#!/bin/bash
set -euo pipefail
# Keep filesystem errors containing local paths out of terminal logs.
exec 3>&2 2>/dev/null
fail() { printf '[Melvor Mod Loader] %s\n' "$1" >&3; exit 1; }
trap 'fail "Removal failed (line $LINENO, exit $?)."' ERR
root="$(cd "$(dirname "$0")" && pwd -P)"
directory="$root/data_MelvorModLoader_macos_arm64_x86_64"
[ ! -L "$directory" ] || fail "Loader paths must not be symbolic links."
if [ -d "$directory" ]; then
  link="$(/usr/bin/find "$directory" -type l -print -quit)" ||
    fail "Could not check the loader folder for symbolic links. Nothing was removed."
  [ -z "$link" ] || fail "The loader folder contains symbolic links. Nothing was removed."
fi
for name in melvor-mod-loader.sh uninstall-melvor-mod-loader.command; do
  [ ! -L "$root/$name" ] || fail "Loader files must not be symbolic links."
done
if [ -f "$root/melvor-mod-loader.sh" ] && [ -s "$directory/user-config.awk" ]; then
  /bin/bash "$root/melvor-mod-loader.sh" --remove-autoload 2>&3 || exit 1
else
  printf '%s\n' 'Settings helper unavailable. Check device_settings/override.cfg for a leftover MelvorModLoader autoload.'
fi
if [ ! -L "$root/README.txt" ] && [ -f "$root/README.txt" ] &&
   /usr/bin/grep -q '^Melvor Mod Loader .* (macOS)' "$root/README.txt"; then
  /bin/rm -f -- "$root/README.txt"
fi
/bin/rm -rf -- "$directory"
/bin/rm -f -- "$root/melvor-mod-loader.sh"
printf 'Melvor Mod Loader removed. Mods and saves were kept. Remove its Steam launch option.\n'
/bin/rm -f -- "$0"
