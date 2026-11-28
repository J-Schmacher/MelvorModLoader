#!/bin/bash
set -euo pipefail
root="$(cd "$(dirname "$0")" && pwd -P)"
fail() { printf '[Melvor Mod Loader] %s\n' "$1" >&2; exit 1; }
directory="$root/data_MelvorModLoader_macos"
[ ! -L "$directory" ] || fail "Loader paths must not be symbolic links."
if [ -d "$directory" ]; then
  [ -z "$(/usr/bin/find "$directory" -type l -print -quit)" ] || fail "The loader contains symbolic links; nothing was removed."
fi
for name in melvor-mod-loader.sh uninstall-melvor-mod-loader.command; do
  [ ! -L "$root/$name" ] || fail "Loader files must not be symbolic links."
done
/bin/bash "$root/melvor-mod-loader.sh" --remove-autoload
/bin/rm -rf -- "$root/data_MelvorModLoader_macos"
/bin/rm -f -- "$root/melvor-mod-loader.sh"
printf 'Melvor Mod Loader removed. Mods and saves were kept. Remove its Steam launch option.\n'
/bin/rm -f -- "$0"
