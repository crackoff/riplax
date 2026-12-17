#!/usr/bin/env bash
set -euo pipefail

tag=${1:-v0.0.0}
engine=${GODOT:-godot}
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT

run_godot() {
    "$engine" --headless "$@" 2>&1 | tee "$work/godot.log"
    if grep -Eq '(^| )(SCRIPT )?ERROR:' "$work/godot.log"; then exit 1; fi
}

dotnet build Riplax.sln
dotnet build Riplax.sln -c ExportRelease
run_godot --editor --import --path .
for suite in Tests.tscn Tests/Simulation.tscn; do
    run_godot --path . --fixed-fps 60 --quit-after 2000 "$suite"
    grep -Eq '^PASS [1-9][0-9]* (simulation )?checks' "$work/godot.log"
done

python3 tools/package.py "$tag"
zip="Riplax-${tag#v}.zip"
(cd dist && shasum -a 256 -c "$zip.sha256")
unzip -q "dist/$zip" -d "$work"

# Build an empty consumer, with no access to the demo or the test assemblies.
cp Riplax.csproj "$work/Consumer.csproj"
sed -e '/^run\/main_scene=/d' -e 's/"Riplax"/"Consumer"/g' project.godot > "$work/project.godot"
cp tools/PackageTest.cs.txt "$work/PackageTest.cs"
sed 's|res://Tests/Tests.cs|res://PackageTest.cs|' Tests.tscn > "$work/PackageTest.tscn"
cd -P "$work"
dotnet build Consumer.csproj
run_godot --editor --import --path .
run_godot --path . --quit-after 60 PackageTest.tscn
grep -q '^PASS package' "$work/godot.log"
