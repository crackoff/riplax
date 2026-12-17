import hashlib
import re
import subprocess
import sys
from pathlib import Path
from zipfile import ZipFile, ZipInfo


if len(sys.argv) != 2 or not re.fullmatch(r"v(0|[1-9][0-9]*)(\.(0|[1-9][0-9]*)){2}", sys.argv[1]):
    sys.exit("Expected a stable release tag such as v1.0.0")

version = sys.argv[1][1:]
tracked = subprocess.check_output(["git", "ls-files", "Riplax"], text=True).splitlines()
scripts = sorted(Path(name) for name in tracked if name.endswith(".cs"))
if not scripts:
    sys.exit("No Riplax scripts found")

files = [Path("LICENSE")]
for script in scripts:
    uid = Path(str(script) + ".uid")
    if script.parent != Path("Riplax") or str(uid) not in tracked:
        sys.exit(f"Expected one top-level script and tracked UID for {script}")
    files.extend([script, uid])

output = Path("dist") / f"Riplax-{version}.zip"
output.parent.mkdir(exist_ok=True)
with ZipFile(output, "w") as archive:
    for path in files:
        # Fixed timestamps, permissions and ordering keep the digest stable across checkouts.
        entry = ZipInfo("addons/riplax/" + path.name)
        entry.create_system = 3
        entry.external_attr = 0o100644 << 16
        archive.writestr(entry, path.read_bytes())

digest = hashlib.sha256(output.read_bytes()).hexdigest()
output.with_suffix(".zip.sha256").write_text(f"{digest}  {output.name}\n")
print(f"{output} ({len(scripts)} scripts)  {digest}")
