"""Independent, fail-closed original ObserverEye import. Called by import_ember.py."""
import hashlib
import json
from pathlib import Path

NAMES={"SM_ObserverSclera","SM_ObserverIris","SM_ObserverPupil"}

def verify_payload(source):
    source=Path(source)
    entries=json.loads((source/"manifest.json").read_text(encoding="utf-8"))
    if len(entries)!=3 or {e["name"] for e in entries}!=NAMES:
        raise RuntimeError("ObserverEye manifest must have three unique original meshes")
    for e in entries:
        name=e["name"];folder=source/name
        expected={name+".gltf","Mesh.bin","Base.png","Normal.png"}
        if set(e["files"])!=expected:
            raise RuntimeError("ObserverEye unexpected source files " + name)
        for file in expected:
            if hashlib.sha256((folder/file).read_bytes()).hexdigest()!=e["files"][file]:
                raise RuntimeError("ObserverEye source SHA mismatch " + file)
        gltf=json.loads((folder/(name+".gltf")).read_text(encoding="utf-8"))
        if len(gltf["materials"])!=1 or len(gltf["meshes"])!=1 or len(gltf["meshes"][0]["primitives"])!=1:
            raise RuntimeError("ObserverEye mesh/material count " + name)
        mat=gltf["materials"][0]
        if mat.get("emissiveTexture") or any(mat.get("emissiveFactor",[0,0,0])) or mat.get("extensions",{}).get("KHR_materials_unlit") is not None:
            raise RuntimeError("ObserverEye must remain nonemissive and physically lit")
        if mat.get("alphaMode","OPAQUE")!="OPAQUE" or "baseColorTexture" not in mat["pbrMetallicRoughness"] or "normalTexture" not in mat:
            raise RuntimeError("ObserverEye missing PBR channels " + name)
        if [x["uri"] for x in gltf["images"]]!=["Base.png","Normal.png"] or gltf["buffers"]!=[{"uri":"Mesh.bin","byteLength":(folder/"Mesh.bin").stat().st_size}]:
            raise RuntimeError("ObserverEye external image/mesh bindings")
        e["identity"]=hashlib.sha256(json.dumps(e["files"],sort_keys=True).encode()).hexdigest()
    return entries

def preflight_destinations(project,unreal):
    """Validate all source and destination identities BEFORE any import mutation."""
    source=Path(project)/"SourceAssets"/"ObserverEye"
    entries=verify_payload(source)
    library=unreal.EditorAssetLibrary
    prefix="/Game/Ember/ObserverEye/"
    for e in entries:
        name=e["name"];dest=prefix+"Import/"+name;final=prefix+"Meshes/"+name
        if library.does_asset_exist(final):
            existing=library.load_asset(final)
            if not isinstance(existing,unreal.StaticMesh) or library.get_metadata_tag(existing,"EmberObserverDigest")!=e["identity"]:
                raise RuntimeError("Stale ObserverEye asset; use clean generated-content copy "+final)
        elif library.does_directory_exist(dest) and library.list_assets(dest,recursive=True):
            raise RuntimeError("Partial ObserverEye import; no existing asset replaced "+dest)
    return entries

def install():
    import unreal
    project=Path(unreal.Paths.convert_relative_path_to_full(unreal.Paths.project_dir()))
    source=project/"SourceAssets"/"ObserverEye"
    entries=preflight_destinations(project,unreal)
    library=unreal.EditorAssetLibrary
    assets=unreal.AssetToolsHelpers.get_asset_tools()
    editing=unreal.MaterialEditingLibrary
    prefix="/Game/Ember/ObserverEye/"
    final_folder=prefix+"Meshes"
    library.make_directory(final_folder)

    def verify_mesh(mesh,name):
        if not isinstance(mesh,unreal.StaticMesh) or not mesh.get_num_sections(0):
            raise RuntimeError("ObserverEye renderable LOD missing "+name)
        material=mesh.get_material(0)
        if not material or not material.get_path_name().startswith(prefix):
            raise RuntimeError("ObserverEye unexpected material or fallback "+name)
        # Interchange may finalize Nanite after the first verification call on a
        # freshly imported mesh. Persist the usage permutation for each of the
        # three project-owned Eye materials without enabling Nanite on any mesh.
        usage=unreal.MaterialUsage.MATUSAGE_NANITE
        # An inherited usage flag can appear true before the newly imported
        # instance itself has a persistent override. Require the actual override.
        if isinstance(material,unreal.MaterialInstanceConstant):
            editing.set_material_usage_override(material,usage,True,True)
            editing.update_material_instance(material)
            if not editing.has_material_usage_override(material,usage):
                raise RuntimeError("ObserverEye missing persistent Nanite override "+name)
        elif isinstance(material,unreal.Material):
            editing.set_base_material_usage(material,usage,True)
            editing.recompile_material(material)
        else:
            raise RuntimeError("ObserverEye unsupported material class "+name)
        if not library.save_loaded_asset(material,False):
            raise RuntimeError("ObserverEye Nanite material usage save failed "+name)
        if not editing.has_material_usage(material,usage):
            raise RuntimeError("ObserverEye missing Nanite shader permutation "+name)
        base=material.get_base_material()
        if not base or base.get_editor_property("shading_model")==unreal.MaterialShadingModel.MSM_UNLIT:
            raise RuntimeError("ObserverEye actual material is unlit "+name)
        if material.get_blend_mode()!=unreal.BlendMode.BLEND_OPAQUE:
            raise RuntimeError("ObserverEye actual material is not opaque "+name)
        roles=set()
        for texture in editing.get_material_used_textures(material):
            if not texture or not texture.get_path_name().startswith(prefix):
                continue
            srgb=texture.get_editor_property("srgb")
            normal=texture.get_editor_property("compression_settings")==unreal.TextureCompressionSettings.TC_NORMALMAP
            if normal:
                if srgb:raise RuntimeError("ObserverEye normal incorrectly sRGB "+name)
                roles.add("normal")
            elif srgb:
                roles.add("base")
        if roles!={"base","normal"}:
            raise RuntimeError(f"ObserverEye actual material missing PBR textures {name} {roles}")
        unreal.log(f"EMBER OBSERVER MATERIAL READY {name}: opaque lit base/linear normal")

    for e in entries:
        name=e["name"];dest=prefix+"Import/"+name;final=final_folder+"/"+name
        if library.does_asset_exist(final):
            existing=library.load_asset(final)
            if library.get_metadata_tag(existing,"EmberObserverDigest")!=e["identity"]:
                raise RuntimeError("Stale ObserverEye asset; use clean generated-content copy "+final)
            verify_mesh(existing,name)
            continue
        if library.does_directory_exist(dest) and library.list_assets(dest,recursive=True):
            raise RuntimeError("Partial ObserverEye import; no existing asset replaced "+dest)
        task=unreal.AssetImportTask()
        task.set_editor_property("filename",str(source/name/(name+".gltf")))
        task.set_editor_property("destination_path",dest)
        task.set_editor_property("automated",True)
        task.set_editor_property("async_",False)
        task.set_editor_property("replace_existing",False)
        task.set_editor_property("save",True)
        assets.import_asset_tasks([task])
        candidates=[x for x in task.get_objects() if isinstance(x,unreal.StaticMesh)]
        if not candidates:
            candidates=[library.load_asset(p) for p in library.list_assets(dest,recursive=True) if isinstance(library.load_asset(p),unreal.StaticMesh)]
        if len(candidates)!=1:
            raise RuntimeError("ObserverEye expected exactly one imported mesh "+name)
        if not library.rename_asset(candidates[0].get_path_name(),final):
            raise RuntimeError("ObserverEye stable path rename failed "+name)
        mesh=library.load_asset(final);verify_mesh(mesh,name)
        library.set_metadata_tag(mesh,"EmberObserverDigest",e["identity"])
        if not library.save_loaded_asset(mesh,False):
            raise RuntimeError("ObserverEye asset save failed "+name)
    unreal.log("EMBER OBSERVER IMPORT READY: three original verified PBR meshes")
