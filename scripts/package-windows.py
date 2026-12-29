#!/usr/bin/env python3
"""Package a successfully built Windows portable distribution, never source-only."""
from pathlib import Path
import hashlib, zipfile, sys

root=Path(sys.argv[1] if len(sys.argv)>1 else 'Builds/Windows')
exe=root/'EmberAbyss.exe'
data=root/'EmberAbyss_Data'
if not exe.is_file() or not data.is_dir() or not (root/'UnityPlayer.dll').is_file():
    raise SystemExit('Missing verified native player (EXE, Data directory, UnityPlayer.dll). Build in Unity first.')
out=Path('Builds/EmberAbyss-Windows-portable.zip')
with zipfile.ZipFile(out,'w',zipfile.ZIP_DEFLATED) as z:
    for f in sorted(root.rglob('*')):
        if f.is_file():z.write(f,Path('EmberAbyss')/f.relative_to(root))
d=hashlib.sha256(out.read_bytes()).hexdigest()
(out.with_suffix('.sha256')).write_text(d+'  '+out.name+'\n')
print(f'{out}: {out.stat().st_size} bytes, SHA256 {d}')
