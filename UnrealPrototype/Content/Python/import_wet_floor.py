"""Opt-in wet stone look development. Never overwrite the verified dry floor."""
import hashlib
import os
import unreal

FLOOR = "/Game/Ember/Meshes/SM_AbyssFloor"
FOLDER = "/Game/Ember/LookDev/WetFloor"
MATERIAL = FOLDER + "/M_AbyssWetStone"
MASK = FOLDER + "/AbyssWetness"
MASK_SHA = "f9c4d034693ea7aba7572de6219930b45272f8ccaad68eeb6f2629d32c15c22b"


def sha(path):
    with open(path, "rb") as f:
        return hashlib.sha256(f.read()).hexdigest()


def install(project):
    lib = unreal.EditorAssetLibrary
    edit = unreal.MaterialEditingLibrary
    assets = unreal.AssetToolsHelpers.get_asset_tools()
    floor = lib.load_asset(FLOOR)
    if not isinstance(floor, unreal.StaticMesh):
        raise RuntimeError("Import the verified catalogue before optional wet floor")
    baseline = floor.get_material(0)
    if not baseline:
        raise RuntimeError("Verified dry material missing")
    digest = lib.get_metadata_tag(floor, "EmberMaterialDigest")
    if len(digest) != 64:
        raise RuntimeError("Dry floor is not from verified import")
    source = os.path.join(project, "SourceAssets", "WetFloor", "AbyssWetness.png")
    if sha(source) != MASK_SHA:
        raise RuntimeError("Wet floor mask SHA mismatch")
    script = os.path.join(project, "Content", "Python", "import_wet_floor.py")
    revision = hashlib.sha256((digest + MASK_SHA + sha(script)).encode("ascii")).hexdigest()
    roles = {}
    for tex in edit.get_material_used_textures(baseline):
        if not isinstance(tex, unreal.Texture2D) or not tex.get_path_name().startswith("/Game/Ember/"):
            continue
        compression = tex.get_editor_property("compression_settings")
        srgb = tex.get_editor_property("srgb")
        if compression == unreal.TextureCompressionSettings.TC_NORMALMAP and not srgb:
            kind = "normal"
        elif srgb:
            kind = "base"
        elif compression == unreal.TextureCompressionSettings.TC_MASKS and not srgb:
            kind = "orm"
        else:
            raise RuntimeError("Unexpected floor texture role " + tex.get_path_name())
        if kind in roles:
            raise RuntimeError("Ambiguous dry floor texture role " + kind)
        if tex.get_editor_property("virtual_texture_streaming"):
            raise RuntimeError("Optional wet look requires ordinary non-virtual textures")
        roles[kind] = tex
    if set(roles) != {"base", "normal", "orm"}:
        raise RuntimeError("Wet look requires all three verified PBR bindings")

    lib.make_directory(FOLDER)
    if lib.does_asset_exist(MASK):
        mask = lib.load_asset(MASK)
        if not isinstance(mask, unreal.Texture2D) or lib.get_metadata_tag(mask,"EmberWetMask") != MASK_SHA:
            raise RuntimeError("Unexpected or stale mask, no overwrite")
    else:
        task = unreal.AssetImportTask()
        task.set_editor_property("filename", source)
        task.set_editor_property("destination_path", FOLDER)
        task.set_editor_property("automated", True)
        task.set_editor_property("async_", False)
        task.set_editor_property("replace_existing", False)
        assets.import_asset_tasks([task])
        mask = next((o for o in task.get_objects() if isinstance(o,unreal.Texture2D)),None)
        if not mask or mask.get_path_name().split(".")[0] != MASK:
            raise RuntimeError("Wet mask import failed")
        mask.set_editor_property("srgb", False)
        mask.set_editor_property("compression_settings", unreal.TextureCompressionSettings.TC_MASKS)
        mask.set_editor_property("address_x", unreal.TextureAddress.TA_CLAMP)
        mask.set_editor_property("address_y", unreal.TextureAddress.TA_CLAMP)
        lib.set_metadata_tag(mask,"EmberWetMask",MASK_SHA)
        if not lib.save_loaded_asset(mask,False):
            raise RuntimeError("Wet mask save failed")
    if (mask.get_editor_property("srgb") or
        mask.get_editor_property("compression_settings") != unreal.TextureCompressionSettings.TC_MASKS or
        mask.get_editor_property("address_x") != unreal.TextureAddress.TA_CLAMP or
        mask.get_editor_property("address_y") != unreal.TextureAddress.TA_CLAMP):
        raise RuntimeError("Wet mask wrong color space or addressing")

    if lib.does_asset_exist(MATERIAL):
        mat = lib.load_asset(MATERIAL)
        if not isinstance(mat,unreal.Material) or lib.get_metadata_tag(mat,"EmberWetLook") != revision:
            raise RuntimeError("Unexpected or stale wet look, no overwrite")
    else:
        mat = assets.create_asset("M_AbyssWetStone",FOLDER,unreal.Material,unreal.MaterialFactoryNew())
        if not mat:
            raise RuntimeError("Wet material creation failed")
        mat.set_editor_property("blend_mode",unreal.BlendMode.BLEND_OPAQUE)
        mat.set_editor_property("shading_model",unreal.MaterialShadingModel.MSM_DEFAULT_LIT)
        mat.set_editor_property("two_sided",False)
        def node(cls,x,y,**kwargs):
            result=edit.create_material_expression(mat,cls,x,y)
            if not result: raise RuntimeError("Material node creation failed")
            for key,val in kwargs.items(): result.set_editor_property(key,val)
            return result
        def wire(src,out,dst,inp):
            if not edit.connect_material_expressions(src,out,dst,inp):
                raise RuntimeError(f"Cannot connect {out} to {inp}")
        def output(src,out,prop):
            if not edit.connect_material_property(src,out,prop):
                raise RuntimeError(f"Cannot connect material property {prop}")
        def scalar(v,y):
            return node(unreal.MaterialExpressionConstant,-1000,y,r=v)
        def vector(r,g,b,x,y):
            return node(unreal.MaterialExpressionConstant3Vector,x,y,constant=unreal.LinearColor(r,g,b,1))
        def sample(tex,typ,x,y):
            return node(unreal.MaterialExpressionTextureSample,x,y,texture=tex,sampler_type=typ)
        def multiply(src,out,b,x,y):
            result=node(unreal.MaterialExpressionMultiply,x,y,const_b=b)
            wire(src,out,result,"A")
            return result
        def lerp(a,aout,b,bout,alpha,alphaout,x,y):
            result=node(unreal.MaterialExpressionLinearInterpolate,x,y)
            wire(a,aout,result,"A");wire(b,bout,result,"B");wire(alpha,alphaout,result,"Alpha")
            return result
        T=unreal.MaterialSamplerType
        P=unreal.MaterialProperty
        # The imported floor defines UV0=(12+0.27*x,12-0.27*z).
        # Remap only the wet texture UV. Original tiled CC0 sampling is untouched.
        uv=node(unreal.MaterialExpressionTextureCoordinate,-1500,-400)
        scaled=multiply(uv,"",1/19.44,-1320,-400)
        shifted=node(unreal.MaterialExpressionAdd,-1140,-400,const_b=-2.28/19.44)
        wire(scaled,"",shifted,"A")
        wet=sample(mask,T.SAMPLERTYPE_MASKS,-950,-400)
        wire(shifted,"",wet,"UVs")
        stone=sample(roles["base"],T.SAMPLERTYPE_COLOR,-1500,0)
        dryColor=vector(.78,.74,.68,-1500,210)
        tint=node(unreal.MaterialExpressionMultiply,-1220,0)
        wire(stone,"RGB",tint,"A");wire(dryColor,"",tint,"B")
        darker=multiply(tint,"",.67,-1000,0)
        color=lerp(tint,"",darker,"",wet,"R",-520,0)
        output(color,"",P.MP_BASE_COLOR)
        orm=sample(roles["orm"],T.SAMPLERTYPE_MASKS,-1500,500)
        rough=lerp(orm,"G",scalar(.14,500),"",wet,"R",-520,500)
        output(rough,"",P.MP_ROUGHNESS)
        # Dielectric water film: no metallic or emissive contribution.
        output(scalar(0,760),"",P.MP_METALLIC)
        spec=lerp(scalar(.5,830),"",scalar(.25,910),"",wet,"R",-520,850)
        output(spec,"",P.MP_SPECULAR)
        dryAO=multiply(orm,"R",.7,-1100,1250)
        ao=node(unreal.MaterialExpressionAdd,-900,1250,const_b=.3)
        wire(dryAO,"",ao,"A")
        output(ao,"",P.MP_AMBIENT_OCCLUSION)
        normal=sample(roles["normal"],T.SAMPLERTYPE_NORMAL,-1500,1500)
        flat=vector(0,0,1,-1500,1720)
        # Retain exact dry normal strength and gently submerge relief in wet cores.
        strength=lerp(scalar(.65,1450),"",scalar(.18,1550),"",wet,"R",-900,1480)
        blended=lerp(flat,"",normal,"RGB",strength,"",-520,1500)
        # Unreal normalises the connected tangent-space material normal.
        output(blended,"",P.MP_NORMAL)
        for usage in (unreal.MaterialUsage.MATUSAGE_NANITE,unreal.MaterialUsage.MATUSAGE_INSTANCED_STATIC_MESHES):
            if not edit.has_material_usage(mat,usage):
                edit.set_base_material_usage(mat,usage,True)
        edit.recompile_material(mat)
        lib.set_metadata_tag(mat,"EmberWetLook",revision)
        if not lib.save_loaded_asset(mat,False):
            raise RuntimeError("Wet material save failed")
    for usage in (unreal.MaterialUsage.MATUSAGE_NANITE,unreal.MaterialUsage.MATUSAGE_INSTANCED_STATIC_MESHES):
        if not edit.has_material_usage(mat,usage):
            raise RuntimeError("Wet material usage missing")
    expected={o.get_path_name() for o in [*roles.values(),mask]}
    actual={o.get_path_name() for o in edit.get_material_used_textures(mat) if o}
    if expected != actual:
        raise RuntimeError("Wet material binding mismatch")
    if (mat.get_editor_property("blend_mode") != unreal.BlendMode.BLEND_OPAQUE or
        mat.get_editor_property("shading_model") != unreal.MaterialShadingModel.MSM_DEFAULT_LIT):
        raise RuntimeError("Unexpected wet material shading model")
    unreal.log("EMBER WET FLOOR LOOKDEV READY 4 texture bindings, opaque dielectric")
