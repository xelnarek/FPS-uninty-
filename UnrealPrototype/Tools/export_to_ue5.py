#!/usr/bin/env python3
"""Reproduce the existing registered art pack through its actual exporter.
No generic .blend conversion, no second coordinate/normal transformation.
"""
import argparse
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
from verify_ue5_pack import verify_pack

PROJECT = Path(__file__).resolve().parents[1]
TOOLS = ("export-assets.mjs","validate-assets.mjs","test-orm.mjs","png-orm.mjs",
         "abyss-architecture.mjs","check-blender.py","enemy-expansion.mjs")
def run(command, cwd):
    subprocess.run([str(x) for x in command],cwd=cwd,check=True)
def verify_blender(blender, tools):
    run([blender,"-b","--factory-startup","--python-exit-code","1","--python",
         tools/"check-blender.py"],tools.parent)
def report(pack,manifest,project):
    data=verify_pack(pack,manifest,project)
    print("EMBER PIPELINE PACK PASS",len(data),"meshes",sum(len(e["images"]) for e,_ in data),"texture bindings",flush=True)
def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--verify-only",action="store_true",help="Verify existing GeneratedImport; never regenerate or overwrite")
    parser.add_argument("--blender",metavar="EXE",help="Optional actual Blender executable for independent round-trip validation")
    parser.add_argument("--node",default="node",help="Node.js executable")
    a=parser.parse_args()
    project=PROJECT
    destination=project/"GeneratedImport"
    manifest=project/"Docs/verified-export-manifest.json"
    if a.verify_only:
        report(destination,manifest,project)
        run([a.node,project/"Tools/validate-assets.mjs",project.parent],project.parent)
        run([a.node,project/"Tools/validate-assets.mjs","--staged"],project.parent)
        if a.blender: verify_blender(a.blender,project/"Tools")
        return
    if destination.exists() or destination.is_symlink():
        raise RuntimeError("GeneratedImport already exists. Use --verify-only or move it explicitly to a backup before exporting. No overwrite.")
    # Temporary isolated project lets the validated existing exporter write its fixed
    # GeneratedImport path without ever touching the live generated directory.
    with tempfile.TemporaryDirectory(prefix=".ember-export-",dir=project) as tmp:
        stage=Path(tmp)
        tools=stage/"Tools";tools.mkdir()
        (stage/"Docs").mkdir()
        for name in TOOLS: shutil.copy2(project/"Tools"/name,tools/name)
        shutil.copy2(manifest,stage/"Docs/verified-export-manifest.json")
        shutil.copytree(project/"SourceAssets",stage/"SourceAssets")
        run([a.node,tools/"export-assets.mjs",project.parent],project.parent)
        run([a.node,tools/"validate-assets.mjs",project.parent],project.parent)
        run([a.node,tools/"test-orm.mjs"],project.parent)
        run([a.node,tools/"validate-assets.mjs","--staged"],project.parent)
        report(stage/"GeneratedImport",manifest,stage)
        if a.blender: verify_blender(a.blender,tools)
        if destination.exists() or destination.is_symlink():
            raise RuntimeError("GeneratedImport appeared during export; leave it untouched.")
        (stage/"GeneratedImport").rename(destination)
    print("EMBER PIPELINE EXPORT READY",destination,flush=True)
if __name__=="__main__":
    try: main()
    except Exception as exc:
        print("EMBER PIPELINE EXPORT FAILED:",exc,file=sys.stderr)
        sys.exit(1)
