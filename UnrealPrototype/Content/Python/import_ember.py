# Run from the Unreal Editor Python console after Tools/export-assets.mjs.
# Unreal imports glTF into separate per-object folders; mesh assets receive stable paths.
import json
import os
import unreal

project = unreal.Paths.convert_relative_path_to_full(unreal.Paths.project_dir())
generated = os.path.join(project, "GeneratedImport")
with open(os.path.join(generated, "manifest.json"), encoding="utf-8") as handle:
    entries = json.load(handle)

assets = unreal.AssetToolsHelpers.get_asset_tools()
library = unreal.EditorAssetLibrary
subsystem = unreal.get_editor_subsystem(unreal.StaticMeshEditorSubsystem)
library.make_directory("/Game/Ember/Meshes")
for entry in entries:
    asset_name = entry["name"]
    dest = "/Game/Ember/Import/" + asset_name
    final = "/Game/Ember/Meshes/" + asset_name
    # Idempotent: do not rename a second copy over a built asset.
    if library.does_asset_exist(final):
        unreal.log("Using existing " + final)
        continue
    task = unreal.AssetImportTask()
    task.set_editor_property("filename", os.path.join(generated, entry["file"]))
    task.set_editor_property("destination_path", dest)
    task.set_editor_property("automated", True)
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
    if entry["name"] in ("SM_RivenColumn", "SM_AbyssFloor"):
        settings = subsystem.get_nanite_settings(mesh)
        settings.set_editor_property("enabled", True)
        subsystem.set_nanite_settings(mesh, settings, True)
    library.save_loaded_asset(mesh)
    unreal.log(f"EMBER UE IMPORT {asset_name}: {entry['vertices']} verts, {entry['triangles']} triangles")
map_path = "/Game/Ember/Maps/AbyssPrototype"
library.make_directory("/Game/Ember/Maps")
editor = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
if not library.does_asset_exist(map_path):
    if not editor.new_level_from_template(map_path, "/Engine/Maps/Entry"):
        if not editor.new_level(map_path):
            raise RuntimeError("Unable to create prototype map")
else:
    editor.load_level(map_path)
editor.save_current_level()
unreal.log("EMBER UE IMPORT READY: start PIE on AbyssPrototype, use WASD, mouse, space and LMB.")
