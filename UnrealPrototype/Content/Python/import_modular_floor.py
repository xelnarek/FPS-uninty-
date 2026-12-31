"""Optional, digest-pinned modular floor import. No existing floor assets replaced."""
import hashlib
import json
import os
import struct
import unreal

FOLDER = "/Game/Ember/LookDev/ModularFloor"
DEST = FOLDER + "/Import"
FINAL = FOLDER + "/SM_ModularAbyssFloor"
DRY = "/Game/Ember/Meshes/SM_AbyssFloor"
SHA = "5279518ebd398214c51a1fc679e8ab8bb822777a550b016e0cb56395ceca2433"
SIZE = 21980236
SOURCE = ("GeneratedImport", "Optional", "SM_AbyssFloor_Modular_LookDev.glb")
ROLE_NAMES = {"T_ModularFloor_BC":"base", "T_ModularFloor_N_GL":"normal", "T_ModularFloor_ORM":"orm"}


def verified_glb(payload):
    # No extra binary parser dependency on UE's Python.
    if len(payload) != SIZE or hashlib.sha256(payload).hexdigest() != SHA:
        raise RuntimeError("Modular floor GLB is missing, corrupt or unapproved; use the exact verified art pack")
    magic, version, length, jlen, jkind = struct.unpack_from("<4sIII4s", payload)
    if (magic, version, length, jkind) != (b"glTF", 2, SIZE, b"JSON"):
        raise RuntimeError("Modular floor GLB header")
    doc = json.loads(payload[20:20+jlen])
    if len(doc["meshes"]) != 1 or len(doc["nodes"]) != 1 or len(doc["materials"]) != 1:
        raise RuntimeError("Modular floor mesh/material count")
    q = doc["meshes"][0]["primitives"]
    if len(q) != 1:
        raise RuntimeError("Modular floor primitive count")
    a = doc["accessors"][q[0]["attributes"]["POSITION"]]
    if a["min"] != [-36, -0.14000000059604645, -36] or a["max"] != [36, 0, 36]:
        raise RuntimeError("Modular floor signed source bounds")
    if doc["accessors"][q[0]["indices"]]["count"] != 98844:
        raise RuntimeError("Modular floor triangle count")
    if any(k in doc["nodes"][0] for k in ("matrix","scale","rotation","translation")):
        raise RuntimeError("Modular floor source transform")
    m = doc["materials"][0]
    if m.get("doubleSided", False) or m.get("alphaMode","OPAQUE") != "OPAQUE":
        raise RuntimeError("Modular floor must be opaque and single-sided")
    p = m["pbrMetallicRoughness"]
    roles = {
        "base": p["baseColorTexture"]["index"],
        "normal": m["normalTexture"]["index"],
        "orm": p["metallicRoughnessTexture"]["index"]
    }
    if roles["orm"] != m["occlusionTexture"]["index"] or len(set(roles.values())) != 3:
        raise RuntimeError("Modular floor packed ORM bindings")
    for role, index in roles.items():
        name = doc["images"][doc["textures"][index]["source"]]["name"]
        if ROLE_NAMES.get(name) != role:
            raise RuntimeError("Modular floor source texture role: " + name)
    return [{"role":r} for r in sorted(roles)]


def bounds_ok(mesh):
    b = mesh.get_bounding_box()
    # UE imported centimetres, not the glTF Y-up metres.
    values = (b.min.x, b.min.y, b.min.z, b.max.x, b.max.y, b.max.z)
    expected = (-3600., -3600., -14., 3600., 3600., 0.)
    return all(abs(a-e) <= t for a,e,t in zip(values,expected,(5.,5.,.3,5.,5.,.2)))


def bound_textures(mesh, edit, library, repair=False):
    material = mesh.get_material(0)
    if not material or not material.get_path_name().startswith(DEST+"/"):
        raise RuntimeError("Modular floor material is not owned by its isolated import")
    roles = {}
    for tex in edit.get_material_used_textures(material):
        if not isinstance(tex, unreal.Texture2D) or not tex.get_path_name().startswith(DEST+"/"):
            raise RuntimeError("Unexpected external modular floor texture")
        name = tex.get_name()
        matches = [r for key,r in ROLE_NAMES.items() if name == key or name.startswith(key+"_")]
        if len(matches) != 1 or matches[0] in roles:
            raise RuntimeError("Ambiguous modular floor texture: " + name)
        roles[matches[0]] = tex
    if set(roles) != {"base","normal","orm"}:
        raise RuntimeError("Missing modular floor BC/N/ORM material binding")
    for role, tex in roles.items():
        comp = {"base":unreal.TextureCompressionSettings.TC_DEFAULT,
                "normal":unreal.TextureCompressionSettings.TC_NORMALMAP,
                "orm":unreal.TextureCompressionSettings.TC_MASKS}[role]
        srgb = role == "base"
        if repair:
            tex.set_editor_property("compression_settings", comp)
            tex.set_editor_property("srgb", srgb)
            tex.set_editor_property("virtual_texture_streaming", False)
            tex.set_editor_property("address_x", unreal.TextureAddress.TA_CLAMP)
            tex.set_editor_property("address_y", unreal.TextureAddress.TA_CLAMP)
            # Do NOT manually flip the green channel: Interchange translates
            # glTF tangent-space normal convention. Native WorldNormal A/B remains required.
            if not library.save_loaded_asset(tex, False):
                raise RuntimeError("Cannot save modular texture " + tex.get_path_name())
        if (tex.get_editor_property("compression_settings") != comp or
                tex.get_editor_property("srgb") != srgb or
                tex.get_editor_property("virtual_texture_streaming") or
                tex.get_editor_property("address_x") != unreal.TextureAddress.TA_CLAMP or
                tex.get_editor_property("address_y") != unreal.TextureAddress.TA_CLAMP):
            raise RuntimeError("Incorrect modular texture role " + role)
    return material


def install(project, verify_mesh):
    library = unreal.EditorAssetLibrary
    assets = unreal.AssetToolsHelpers.get_asset_tools()
    edit = unreal.MaterialEditingLibrary
    subsystem = unreal.get_editor_subsystem(unreal.StaticMeshEditorSubsystem)
    dry = library.load_asset(DRY)
    if not isinstance(dry, unreal.StaticMesh) or len(library.get_metadata_tag(dry,"EmberGeometryDigest")) != 64:
        raise RuntimeError("Verified dry floor required first")
    source = os.path.join(project,*SOURCE)
    if not os.path.isfile(source):
        raise RuntimeError("EMBER MODULAR FLOOR IMPORT REQUIRED: extract the exact verified GLB from the art pack to " + source)
    with open(source,"rb") as f:
        images = verified_glb(f.read())
    inherited = bool(subsystem.get_nanite_settings(dry).get_editor_property("enabled"))
    choice = os.environ.get("EMBER_MODULAR_FLOOR_NANITE")
    if choice not in (None,"0","1"):
        raise RuntimeError("EMBER_MODULAR_FLOOR_NANITE must be 0 or 1, or unset")
    nanite = inherited if choice is None else choice == "1"
    revision = SHA + (":nanite1" if nanite else ":nanite0")
    def verify(mesh, fix=False):
        if not isinstance(mesh, unreal.StaticMesh) or mesh.get_num_sections(0) != 1 or not bounds_ok(mesh):
            raise RuntimeError("Imported modular floor wrong mesh/section/signed bounds")
        if bool(subsystem.get_nanite_settings(mesh).get_editor_property("enabled")) != nanite:
            raise RuntimeError("Imported modular floor Nanite policy mismatch")
        if not mesh.get_material(0):
            raise RuntimeError("Imported modular floor no material")
        bound_textures(mesh,edit,library,fix)
        verify_mesh(mesh,"SM_ModularAbyssFloor",images)
    if library.does_asset_exist(FINAL):
        mesh=library.load_asset(FINAL)
        if library.get_metadata_tag(mesh,"EmberModularFloorRevision") != revision:
            raise RuntimeError("Stale modular floor or different Nanite policy; use a clean generated-content copy")
        verify(mesh)
    else:
        if library.does_directory_exist(FOLDER) and library.list_assets(FOLDER, recursive=True):
            raise RuntimeError("Partial modular floor import; refusing to overwrite")
        library.make_directory(DEST)
        task=unreal.AssetImportTask()
        task.set_editor_property("filename",source)
        task.set_editor_property("destination_path",DEST)
        task.set_editor_property("automated",True)
        task.set_editor_property("async_",False)
        task.set_editor_property("replace_existing",False)
        task.set_editor_property("save",True)
        assets.import_asset_tasks([task])
        found=[obj for obj in task.get_objects() if isinstance(obj,unreal.StaticMesh)]
        if not found:
            found=[library.load_asset(p) for p in library.list_assets(DEST,recursive=True)
                   if isinstance(library.load_asset(p),unreal.StaticMesh)]
        if len(found)!=1 or not library.rename_asset(found[0].get_path_name(),FINAL):
            raise RuntimeError("Expected exactly one modular floor mesh")
        mesh=library.load_asset(FINAL)
        settings=subsystem.get_nanite_settings(mesh)
        settings.set_editor_property("enabled",nanite)
        subsystem.set_nanite_settings(mesh,settings,True)
        verify(mesh,True)
        library.set_metadata_tag(mesh,"EmberModularFloorRevision",revision)
        if not library.save_loaded_asset(mesh,False):
            raise RuntimeError("Cannot save verified modular floor")
    unreal.log("EMBER MODULAR FLOOR IMPORT READY mesh="+FINAL+" signed bounds verified; roles=BC/N/ORM; nanite="+str(int(nanite)))
