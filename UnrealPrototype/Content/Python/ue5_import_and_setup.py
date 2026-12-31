"""Run inside UE 5.9 Editor via Tools > Execute Python Script. Not a game script.
Preflight the whole pack and every existing destination before delegating to
the project's existing verified Interchange importer, then verify real units.
No renderer/config/geometry mutation beyond the existing import contract.
"""
import re
import runpy
from pathlib import Path

def main():
    import unreal
    version=unreal.SystemLibrary.get_engine_version()
    if not re.match(r"^5\.9(?:\.|[-+]|$)",version):
        raise RuntimeError("Expected UE 5.9 Editor, detected " + version)
    project=Path(unreal.Paths.convert_relative_path_to_full(unreal.Paths.project_dir())).resolve()
    expected_dir=Path(__file__).resolve().parents[2]
    if project!=expected_dir:
        raise RuntimeError("Refusing to import into a different project than this script")
    if not hasattr(unreal.StaticMesh,"get_bounds"):
        raise RuntimeError("This Editor lacks the StaticMesh bounds inspection API")
    if unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages() or unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages():
        raise RuntimeError("Save dirty map/content before importing; nothing discarded")
    helper=runpy.run_path(str(project/"Tools/verify_ue5_pack.py"))
    records=helper["verify_pack"](project/"GeneratedImport",project/"Docs/verified-export-manifest.json",project)
    observer=runpy.run_path(str(project/"Content/Python/import_observer_eye.py"))
    observer_records=observer["preflight_destinations"](project,unreal)
    if len(observer_records)!=3:
        raise RuntimeError("ObserverEye separate source preflight failed")
    unreal.log("EMBER OBSERVER SOURCE PREFLIGHT READY: 3 independent meshes / 6 texture bindings")
    library=unreal.EditorAssetLibrary
    # Check every existing mesh against the same material/geometry digest used by
    # import_ember.py. No partially updated asset set on predictable stale failure.
    for entry,digest in records:
        name=entry["name"]
        dest="/Game/Ember/Import/"+name
        final="/Game/Ember/Meshes/"+name
        if library.does_asset_exist(final):
            mesh=library.load_asset(final)
            if (not isinstance(mesh,unreal.StaticMesh) or
                library.get_metadata_tag(mesh,"EmberMaterialDigest")!=digest or
                library.get_metadata_tag(mesh,"EmberGeometryDigest")!=entry["bufferSha"]):
                raise RuntimeError("Stale generated asset: "+final+". Use clean staging; no asset replaced.")
        elif library.does_directory_exist(dest) and library.list_assets(dest,recursive=True):
            raise RuntimeError("Partial import exists: "+dest+". Use clean staging.")
    unreal.log("EMBER UE5 PREFLIGHT READY: 28 verified meshes; "+version)
    runpy.run_path(str(project/"Content/Python/import_ember.py"),run_name="__main__")
    for entry,_ in records:
        path="/Game/Ember/Meshes/"+entry["name"]
        asset=library.load_asset(path)
        if not isinstance(asset,unreal.StaticMesh):
            raise RuntimeError("Missing real imported mesh "+path)
        bounds=asset.get_bounds()
        c=bounds.origin;e=bounds.box_extent
        helper["check_ue_cm_bounds"](entry,(c.x,c.y,c.z),(e.x,e.y,e.z))
        unreal.log("EMBER UE5 UNIT READY "+entry["name"]+" center/extent cm: "+str(c)+" / "+str(e))
    unreal.log("EMBER UE5 PIPELINE READY: actual imported 28 cm-scale bounds verified; inspect signed facing and native gameplay before cook.")
if __name__=="__main__":
    main()
