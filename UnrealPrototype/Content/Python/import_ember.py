# Run from the Unreal Editor Python console after Tools/export-assets.mjs.
# Unreal imports glTF into separate per-object folders; mesh assets receive stable paths.
import hashlib
import json
import os
import unreal

def require_clean_editor():
    if unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages() or unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages():
        raise RuntimeError("Save your open map and content manually before importing; no dirty assets were discarded.")

require_clean_editor()

project = unreal.Paths.convert_relative_path_to_full(unreal.Paths.project_dir())
generated = os.path.join(project, "GeneratedImport")
with open(os.path.join(generated, "manifest.json"), encoding="utf-8") as handle:
    entries = json.load(handle)
expected = {"SM_AbyssFloor", "SM_AbyssFoundation", "SM_AbyssRimInlay", "SM_AbyssArches", "SM_RivenColumn", "SM_Knight", "SM_Maw", "SM_Oracle", "SM_BellPriest", "SM_Shatterling", "SM_Orb"}
if len(entries) != len(expected) or {e["name"] for e in entries} != expected:
    raise RuntimeError("Manifest must contain all 11 unique Ember assets")

assets = unreal.AssetToolsHelpers.get_asset_tools()
library = unreal.EditorAssetLibrary
subsystem = unreal.get_editor_subsystem(unreal.StaticMeshEditorSubsystem)
library.make_directory("/Game/Ember/Meshes")
for entry in entries:
    asset_name = entry["name"]
    dest = "/Game/Ember/Import/" + asset_name
    final = "/Game/Ember/Meshes/" + asset_name
    # Validate geometry payload, not just textures. Do not silently use older arena meshes.
    gltf_path = os.path.join(generated, entry["file"])
    with open(gltf_path, encoding="utf-8") as handle:
        gltf = json.load(handle)
    with open(os.path.join(os.path.dirname(gltf_path), gltf["buffers"][0]["uri"]), "rb") as handle:
        if hashlib.sha256(handle.read()).hexdigest() != entry["bufferSha"]:
            raise RuntimeError("Generated mesh SHA mismatch: " + gltf_path)
    geometry_digest = entry["bufferSha"]
    # All generated mesh geometry is part of the verified import identity.
    # Detect stale imports rather than silently accepting old constant PBR.
    # No generated Unreal asset is deleted or overwritten by this script.
    material_digest = hashlib.sha256(json.dumps(entry.get("images", []), sort_keys=True).encode("utf-8")).hexdigest()
    for image in entry.get("images", []):
        image_path = os.path.join(generated, os.path.dirname(entry["file"]), image["filename"])
        with open(image_path, "rb") as handle:
            if hashlib.sha256(handle.read()).hexdigest() != image["sha"]:
                raise RuntimeError("Generated image SHA mismatch: " + image_path)
    if library.does_asset_exist(final):
        existing = library.load_asset(final)
        if library.get_metadata_tag(existing, "EmberMaterialDigest") != material_digest:
            raise RuntimeError("Stale generated import: " + final + ". Reimport in a clean generated-content copy; no asset replaced.")
        if library.get_metadata_tag(existing, "EmberGeometryDigest") != geometry_digest:
            raise RuntimeError("Stale generated mesh: " + final + ". Reimport in a clean generated-content copy.")
        unreal.log("Using existing verified source digest " + final)
        continue
    task = unreal.AssetImportTask()
    task.set_editor_property("filename", os.path.join(generated, entry["file"]))
    task.set_editor_property("destination_path", dest)
    task.set_editor_property("automated", True)
    task.set_editor_property("async_", False)
    task.set_editor_property("replace_existing", False)
    task.set_editor_property("save", True)
    assets.import_asset_tasks([task])
    candidates = [obj for obj in task.get_objects() if isinstance(obj, unreal.StaticMesh)]
    if not candidates:
        candidates = [library.load_asset(p) for p in library.list_assets(dest, recursive=True) if isinstance(library.load_asset(p), unreal.StaticMesh)]
    if len(candidates) != 1:
        raise RuntimeError(f"{asset_name}: expected one imported static mesh, got {len(candidates)}")
    mesh = candidates[0]
    if not library.rename_asset(mesh.get_path_name(), final):
        raise RuntimeError("Rename failed: " + final)
    mesh = library.load_asset(final)
    if entry["name"] in ("SM_RivenColumn", "SM_AbyssFloor", "SM_AbyssFoundation", "SM_AbyssRimInlay", "SM_AbyssArches"):
        settings = subsystem.get_nanite_settings(mesh)
        settings.set_editor_property("enabled", True)
        subsystem.set_nanite_settings(mesh, settings, True)
    library.set_metadata_tag(mesh, "EmberMaterialDigest", material_digest)
    library.set_metadata_tag(mesh, "EmberGeometryDigest", geometry_digest)
    if not library.save_loaded_asset(mesh):
        raise RuntimeError("Asset save failed: " + final)
    unreal.log(f"EMBER UE IMPORT {asset_name}: {entry['vertices']} verts, {entry['triangles']} triangles")
map_path = "/Game/Ember/Maps/AbyssPrototype"
library.make_directory("/Game/Ember/Maps")
editor = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
if unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages():
    raise RuntimeError("Map is dirty; refusing to discard unsaved changes")
if not library.does_asset_exist(map_path):
    if not editor.new_level_from_template(map_path, "/Engine/Maps/Entry"):
        if not editor.new_level(map_path):
            raise RuntimeError("Unable to create prototype map")
else:
    if not editor.load_level(map_path, unreal.LevelEditorUnsavedChangesPolicy.FAIL):
        raise RuntimeError("Unable to load expected arena map")
if not editor.save_current_level() or not library.does_asset_exist(map_path):
    raise RuntimeError("Arena map not saved")
for asset_name in expected:
    if not library.does_asset_exist("/Game/Ember/Meshes/" + asset_name):
        raise RuntimeError("Missing imported mesh: " + asset_name)
unreal.log("EMBER UE IMPORT READY: start PIE on AbyssPrototype, use WASD, mouse, space and LMB.")
