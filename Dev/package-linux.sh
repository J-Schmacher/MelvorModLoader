#!/usr/bin/env bash
set -euo pipefail
unset CDPATH

fail() { printf '%s\n' "$*" >&2; exit 1; }

[[ $# == 2 ]] || fail 'Usage: bash Dev/package-linux.sh GAME_DIR OUTPUT_ZIP'
[[ -n $1 && $2 == *.zip ]] || fail 'Specify a game directory and an output path ending in .zip.'
command -v dotnet >/dev/null || fail 'Install the .NET 10 SDK (dotnet is missing).'
command -v python3 >/dev/null || fail 'Install python3 to create the ZIP.'

root=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd -P)
game=$(cd -- "$1" 2>/dev/null && pwd -P) || fail 'Choose a native Linux Steam game directory.'
data="$game/data_GamesByMalcs.Melvor2_linuxbsd_x86_64"
[[ -f "$game/MelvorIdle2.x86_64" && -f "$data/GodotSharp.dll" && -f "$data/GamesByMalcs.Melvor2.dll" ]] ||
    fail 'Expected the native Linux x86_64 Steam executable and game assemblies.'

output=$2
[[ $output == /* ]] || output="$PWD/$output"
output_dir=$(cd -- "${output%/*}/" 2>/dev/null && pwd -P) || fail 'The output directory must already exist.'
output="$output_dir/${output##*/}"
[[ ! -e "$output" && ! -L "$output" ]] || fail "Output already exists: $output"
[[ $output_dir != "$game" && $output_dir != "$game/"* ]] || fail 'Choose an output directory outside the game install.'

cd -- "$root"
sdk=$(dotnet --version) || fail 'Could not select the .NET 10 SDK.'
[[ $sdk == 10.* ]] || fail "Select the .NET 10 SDK (found $sdk)."

temp_dir=$(cd -- "${TMPDIR:-/tmp}" && pwd -P)
[[ $temp_dir != "$game" && $temp_dir != "$game/"* ]] || fail 'Set TMPDIR outside the game install.'
stage=$(mktemp -d "$temp_dir/melvor-package.XXXXXXXX")
trap 'rm -rf -- "$stage"' EXIT
payload=data_MelvorModLoader_linuxbsd_x86_64

# GameDir and GamePlatform set the game's folders and the linux-x64 runtime (Directory.Build.props). Properties of these
# names in the environment would win over that, so they are left out.
env -u GameData -u RuntimeIdentifier dotnet build "$root/Loader/MelvorModLoader.csproj" -c Release \
    -p:GameDir="$game" -p:GamePlatform=linuxbsd \
    -p:BaseIntermediateOutputPath="$stage/obj/" \
    -p:DefaultItemExcludesInProjectFolder='obj/**%3Bbin/**' \
    -o "$stage/$payload"

for file in MelvorModLoader.dll MelvorModLoader.runtimeconfig.json MelvorModLoader.deps.json \
    libcoreclr.so libhostfxr.so System.Private.CoreLib.dll; do
    [[ -f "$stage/$payload/$file" ]] || fail "Missing file in the Linux loader payload: $file"
done
[[ ! -e "$stage/$payload/GodotSharp.dll" && ! -e "$stage/$payload/GamesByMalcs.Melvor2.dll" ]] ||
    fail 'Game assemblies must not be included in the ZIP.'

# The self-contained build omits the runtime pack's license and notices.
python3 - "$stage/obj/project.assets.json" "$stage/$payload" <<'PY'
import json
import sys
from pathlib import Path
from shutil import copyfile

assets, payload = map(Path, sys.argv[1:])
config = json.loads((payload / 'MelvorModLoader.runtimeconfig.json').read_text())
version = next(f['version'] for f in config['runtimeOptions']['includedFrameworks']
               if f['name'] == 'Microsoft.NETCore.App')
roots = json.loads(assets.read_text())['packageFolders']
for root in roots:
    pack = Path(root) / 'microsoft.netcore.app.runtime.linux-x64' / version
    if pack.is_dir():
        for name in ('LICENSE.TXT', 'THIRD-PARTY-NOTICES.TXT'):
            copyfile(pack / name, payload / name)
        break
else:
    sys.exit(f'Could not locate the .NET {version} Linux runtime pack notices.')
PY

printf '[dotnet]\nproject/assembly_name="MelvorModLoader"\n' > "$stage/override.cfg"
archive_name=${output##*/}
python3 - "$stage" "$payload" "$archive_name" <<'PY'
import sys
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile

stage = Path(sys.argv[1])
payload = stage / sys.argv[2]
with ZipFile(stage / sys.argv[3], 'w', compression=ZIP_DEFLATED, compresslevel=9) as archive:
    archive.write(stage / 'override.cfg', 'override.cfg')
    for path in sorted(payload.rglob('*')):
        if path.is_file() and path.name != 'createdump' and path.suffix.lower() != '.pdb':
            archive.write(path, path.relative_to(stage).as_posix())
PY
# Some versions of mv -n report success even when they skip an existing file.
mv -n -- "$stage/$archive_name" "$output_dir/" && [[ ! -e "$stage/$archive_name" ]] ||
    fail "Could not create output (it may already exist): $output"
printf 'Created %s\n' "$output"
