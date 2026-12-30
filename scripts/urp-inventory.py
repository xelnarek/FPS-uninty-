#!/usr/bin/env python3
"""Report renderer migration dependencies. This does not validate URP shaders."""
import argparse
import json
from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[1]

def inventory(root):
    shaders = []
    for path in sorted((root / 'Assets/Resources').glob('*.shader')):
        text = path.read_text(encoding='utf-8')
        name = re.search(r'\bShader\s+"([^"\n]+)"', text)
        shaders.append({
            'path': path.relative_to(root).as_posix(),
            'name': name.group(1) if name else None,
            'includes': sorted(set(re.findall(r'#\s*include\s+"([^"\n]+)"', text))),
            'pragmas': sorted(set(re.findall(r'^\s*#\s*pragma\s+([^\n\r]+)', text, re.M))),
            'resources_loaders': sorted(p.relative_to(root).as_posix() for p in (root / 'Assets').rglob('*.cs')
                if re.search(r'Resources\.Load<Shader>\s*\(\s*"' + re.escape(path.stem) + r'"', p.read_text(encoding='utf-8'))),
        })
    sources = {}
    for name in ['Assets/Scripts/RetroAssets.cs', 'Assets/Scripts/RetroRenderer.cs', 'Assets/Editor/ArenaBuild.cs']:
        path = root / name
        lines = path.read_text(encoding='utf-8').splitlines()
        patterns = r'Shader\.Find\s*\(|Resources\.Load<Shader>|new\s+Material\s*\(|RenderTexture|targetTexture|RawImage|_Glossiness|_Metallic|_BumpMap|_NORMALMAP|_EMISSION'
        sources[name] = [{'line': i, 'text': line.strip()} for i, line in enumerate(lines, 1) if re.search(patterns, line)]
    return {'version': 1, 'unity': (root / 'ProjectSettings/ProjectVersion.txt').read_text(encoding='utf-8').strip(),
            'shaders': shaders, 'sources': sources}

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--root', type=Path, default=ROOT)
    parser.add_argument('--output', type=Path, help='Write report to this file instead of stdout')
    args = parser.parse_args()
    try:
        data = inventory(args.root.resolve())
    except (OSError, UnicodeError) as error:
        print(f'URP inventory failed: {error}', file=sys.stderr)
        return 1
    report = json.dumps(data, ensure_ascii=False, indent=2) + '\n'
    if args.output:
        args.output.write_text(report, encoding='utf-8')
    else:
        sys.stdout.write(report)
    return 0

if __name__ == '__main__':
    sys.exit(main())
