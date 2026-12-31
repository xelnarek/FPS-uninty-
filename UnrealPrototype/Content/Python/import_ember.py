# Run from the Unreal Editor Python console after Tools/export-assets.mjs.
# Unreal imports glTF into separate per-object folders; mesh assets receive stable paths.
import hashlib
import json
import os
import runpy
import unreal

def require_clean_editor():
    if unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages() or unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages():
        raise RuntimeError("Save your open map and content manually before importing; no dirty assets were discarded.")

require_clean_editor()

project = unreal.Paths.convert_relative_path_to_full(unreal.Paths.project_dir())
generated = os.path.join(project, "GeneratedImport")
with open(os.path.join(generated, "manifest.json"), encoding="utf-8") as handle:
    entries = json.load(handle)
expected = {"SM_AbyssFloor", "SM_AbyssFoundation", "SM_AbyssRimInlay", "SM_AbyssArches", "SM_RivenColumn", "SM_Knight", "SM_Maw", "SM_Oracle", "SM_BellPriest", "SM_Shatterling", "SM_Orb", "SM_Lance", "SM_Star", "SM_Joanna", "SM_Kluska", "SM_DarkCrossbow", "SM_HangingCenser", "SM_CrimsonBanner", "SM_CinderGolem", "SM_AshWisp", "SM_OrbBolt", "SM_LanceBolt", "SM_StarBolt", "SM_EmberCenser", "SM_VoidGrimoire", "SM_CentipedeHead", "SM_CentipedeSegment", "SM_NightmareColossus", "SM_BoneBreaker", "SM_WhisperMother", "SM_GraveReaper"}
if len(entries) != len(expected) or {e["name"] for e in entries} != expected:
    raise RuntimeError("Manifest must contain all 31 unique Ember assets")

assets = unreal.AssetToolsHelpers.get_asset_tools()
library = unreal.EditorAssetLibrary
subsystem = unreal.get_editor_subsystem(unreal.StaticMeshEditorSubsystem)
architecture = {"SM_RivenColumn", "SM_AbyssFloor", "SM_AbyssFoundation", "SM_AbyssRimInlay", "SM_AbyssArches"}
editing = unreal.MaterialEditingLibrary


def verify_mesh(mesh, name, images):
    if not isinstance(mesh, unreal.StaticMesh) or not mesh.get_num_sections(0):
        raise RuntimeError(f"{name}: no renderable LOD 0")
    if name in architecture and not subsystem.get_nanite_settings(mesh).get_editor_property("enabled"):
        raise RuntimeError(f"{name}: Nanite disabled after import")
    material = mesh.get_material(0)
    if not material:
        raise RuntimeError(f"{name}: missing material")
    # Persist actual material shader permutations before runtime. Interchange
    # creates project-owned instances of shared plugin materials: override only
    # the instance, never modify the shared plugin/Engine material parent.
    if not material.get_path_name().startswith("/Game/Ember/"):
        raise RuntimeError(f"{name}: unexpected non-Ember material")
    usages = [unreal.MaterialUsage.MATUSAGE_INSTANCED_STATIC_MESHES]
    if subsystem.get_nanite_settings(mesh).get_editor_property("enabled"):
        usages.append(unreal.MaterialUsage.MATUSAGE_NANITE)
    changed = False
    for usage in usages:
        if not editing.has_material_usage(material, usage):
            if isinstance(material, unreal.MaterialInstanceConstant):
                editing.set_material_usage_override(material, usage, True, True)
            elif isinstance(material, unreal.Material):
                editing.set_base_material_usage(material, usage, True)
            else:
                raise RuntimeError(f"{name}: unsupported material class")
            changed = True
    if changed:
        if isinstance(material, unreal.Material):
            editing.recompile_material(material)
        else:
            editing.update_material_instance(material)
        if not library.save_loaded_asset(material, False):
            raise RuntimeError(f"{name}: failed to persist material usages")
    for usage in usages:
        if not editing.has_material_usage(material, usage):
            raise RuntimeError(f"{name}: missing material shader permutation {usage}")
    # Inspect the actual material interface (Interchange may create instances).
    roles = set()
    srgb_textures = set()
    for texture in editing.get_material_used_textures(material):
        if not texture or not texture.get_path_name().startswith("/Game/Ember/"):
            continue
        compression = texture.get_editor_property("compression_settings")
        srgb = texture.get_editor_property("srgb")
        if compression == unreal.TextureCompressionSettings.TC_NORMALMAP:
            if srgb:
                raise RuntimeError(f"{name}: sRGB normal {texture.get_path_name()}")
            roles.add("normal")
        elif srgb:
            roles.add("base")
            srgb_textures.add(texture.get_path_name())
        else:
            roles.add("mask")
            if compression != unreal.TextureCompressionSettings.TC_MASKS:
                unreal.log_warning(f"{name}: check linear mask compression {texture.get_path_name()} {compression}")
    required = {"base", "normal"}
    if any(i["role"] in ("orm", "ao") for i in images):
        required.add("mask")
    if any(i["role"] == "emission" for i in images) and len(srgb_textures) < 2:
        raise RuntimeError(f"{name}: distinct emissive texture missing from imported material")
    if required - roles:
        raise RuntimeError(f"{name}: missing material inputs or wrong color space {sorted(required - roles)}")
    unreal.log(f"EMBER MATERIAL READY {name} roles={sorted(roles)} nanite={name in architecture}")


def ensure_effect_material(eclipse=False):
    folder = "/Game/Ember/Materials"
    name = "M_Eclipse" if eclipse else "M_EmberRadiance"
    path = folder + "/" + name
    if library.does_asset_exist(path):
        material = library.load_asset(path)
        if not isinstance(material, unreal.Material) or library.get_metadata_tag(material, "EmberFX") != "2":
            raise RuntimeError("Unexpected existing FX material, refusing to overwrite " + path)
    else:
        library.make_directory(folder)
        material = assets.create_asset(name, folder, unreal.Material, unreal.MaterialFactoryNew())
        if not material:
            raise RuntimeError("Cannot create " + path)
        material.set_editor_property("shading_model", unreal.MaterialShadingModel.MSM_UNLIT)
        if not eclipse:
            material.set_editor_property("used_with_instanced_static_meshes", True)
        tint = editing.create_material_expression(material, unreal.MaterialExpressionVectorParameter, -320, 0)
        tint.set_editor_property("parameter_name", "Color")
        tint.set_editor_property("default_value", unreal.LinearColor(5.0, 1.0, 0.15, 1.0))
        output = tint
        if eclipse:
            # A view-dependent copper corona wraps the dark side of the sphere.
            tint.set_editor_property("default_value", unreal.LinearColor(19.0, 3.1, 0.45, 1.0))
            rim = editing.create_material_expression(material, unreal.MaterialExpressionFresnel, -320, 220)
            rim.set_editor_property("exponent", 3.2)
            rim.set_editor_property("base_reflect_fraction", 0.0)
            output = editing.create_material_expression(material, unreal.MaterialExpressionMultiply, -140, 0)
            if not (editing.connect_material_expressions(tint, "", output, "A") and
                    editing.connect_material_expressions(rim, "", output, "B")):
                raise RuntimeError("Cannot connect eclipse rim")
        if not editing.connect_material_property(output, "", unreal.MaterialProperty.MP_EMISSIVE_COLOR):
            raise RuntimeError("Cannot connect emissive color")
        editing.recompile_material(material)
        library.set_metadata_tag(material, "EmberFX", "2")
        if not library.save_loaded_asset(material, False):
            raise RuntimeError("Cannot save " + path)
    if not eclipse:
        # Runtime impact meshes and instanced particles can use this generated
        # project-owned material on Nanite geometry. Save both permutations.
        for usage in (unreal.MaterialUsage.MATUSAGE_INSTANCED_STATIC_MESHES,
                      unreal.MaterialUsage.MATUSAGE_NANITE):
            editing.set_base_material_usage(material, usage, True)
            if not editing.has_material_usage(material, usage):
                raise RuntimeError("Missing FX usage permutation " + path)
        editing.recompile_material(material)
        if not library.save_loaded_asset(material, False):
            raise RuntimeError("Cannot persist FX usage permutations " + path)
    if "Color" not in [str(n) for n in editing.get_vector_parameter_names(material)]:
        raise RuntimeError("Missing emissive Color parameter in " + path)


def import_audio():
    script = os.path.join(project, "Tools", "ember_sfx.py")
    synth = runpy.run_path(script)
    with open(script, "rb") as handle:
        version = hashlib.sha256(handle.read()).hexdigest()
    directory = os.path.join(project, "Saved", "EmberWaves", version)
    os.makedirs(directory, exist_ok=True)
    dest = "/Game/Ember/Audio"
    library.make_directory(dest)
    for name in synth["CUES"]:
        path = dest + "/S_" + name
        if library.does_asset_exist(path):
            sound = library.load_asset(path)
            if not isinstance(sound, unreal.SoundWave) or library.get_metadata_tag(sound, "EmberSFX") != version:
                raise RuntimeError("Unexpected or stale sound: " + path)
            continue
        task = unreal.AssetImportTask()
        task.set_editor_property("filename", synth["write_wave"](directory, name))
        task.set_editor_property("destination_path", dest)
        task.set_editor_property("automated", True)
        task.set_editor_property("async_", False)
        task.set_editor_property("replace_existing", False)
        assets.import_asset_tasks([task])
        sound = next((o for o in task.get_objects() if isinstance(o, unreal.SoundWave)), None)
        if not sound or sound.get_path_name().split(".")[0] != path:
            raise RuntimeError("Sound import failed: " + path)
        ambient = name in ("Wind", "Heart")
        sound.set_editor_property("looping", ambient)
        if ambient:
            sound.set_editor_property("virtualization_mode", unreal.VirtualizationMode.PLAY_WHEN_SILENT)
        library.set_metadata_tag(sound, "EmberSFX", version)
        if not library.save_loaded_asset(sound, False):
            raise RuntimeError("Sound save failed: " + path)
    unreal.log(f"EMBER AUDIO IMPORT READY count={len(synth['CUES'])}")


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
    material_digest = hashlib.sha256(json.dumps([gltf, entry["images"]], sort_keys=True).encode("utf-8")).hexdigest()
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
        verify_mesh(existing, asset_name, entry["images"])
        unreal.log("Using existing verified source digest " + final)
        continue
    if library.does_directory_exist(dest) and library.list_assets(dest, recursive=True):
        raise RuntimeError("Partial import already exists, refusing to reuse or replace " + dest)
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
    if asset_name in architecture:
        if asset_name in ("SM_AbyssArches", "SM_AbyssFoundation"):
            # A single imported mesh spans the entire circumference.
            build = subsystem.get_lod_build_settings(mesh, 0)
            build.set_editor_property("max_lumen_mesh_cards", 48)
            subsystem.set_lod_build_settings(mesh, 0, build)
        settings = subsystem.get_nanite_settings(mesh)
        settings.set_editor_property("enabled", True)
        subsystem.set_nanite_settings(mesh, settings, True)
    verify_mesh(mesh, asset_name, entry["images"])
    library.set_metadata_tag(mesh, "EmberMaterialDigest", material_digest)
    library.set_metadata_tag(mesh, "EmberGeometryDigest", geometry_digest)
    if not library.save_loaded_asset(mesh):
        raise RuntimeError("Asset save failed: " + final)
    unreal.log(f"EMBER UE IMPORT {asset_name}: {entry['vertices']} verts, {entry['triangles']} triangles")
if os.environ.get("EMBER_WET_FLOOR") == "1":
    runpy.run_path(os.path.join(project, "Content", "Python", "import_wet_floor.py"))["install"](project)
if os.environ.get("EMBER_MODULAR_FLOOR") == "1":
    runpy.run_path(os.path.join(project, "Content", "Python", "import_modular_floor.py"))["install"](project, verify_mesh)
ensure_effect_material()
ensure_effect_material(eclipse=True)
runpy.run_path(os.path.join(project, "Content", "Python", "import_observer_eye.py"))["install"]()
import_audio()
map_path = "/Game/Ember/Maps/AbyssPrototype"
library.make_directory("/Game/Ember/Maps")
editor = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
if unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages():
    raise RuntimeError("Map is dirty; refusing to discard unsaved changes")
if not library.does_asset_exist(map_path):
    if not editor.new_level_from_template(map_path, "/Engine/Maps/Entry"):
        if not editor.new_level(map_path):
            raise RuntimeError("Unable to create prototype map")
    if not editor.save_current_level():
        raise RuntimeError("Arena map not saved")
else:
    if not editor.load_level(map_path, unreal.LevelEditorUnsavedChangesPolicy.FAIL):
        raise RuntimeError("Unable to load expected arena map")
if not library.does_asset_exist(map_path):
    raise RuntimeError("Arena map not saved")
for asset_name in expected:
    if not library.does_asset_exist("/Game/Ember/Meshes/" + asset_name):
        raise RuntimeError("Missing imported mesh: " + asset_name)
unreal.log("EMBER UE IMPORT READY: start PIE on AbyssPrototype, use WASD, mouse, space and LMB.")
