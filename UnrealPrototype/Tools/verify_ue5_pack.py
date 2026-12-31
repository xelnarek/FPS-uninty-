"""Standard-library preflight for the project's actual generated glTF 2.0 pack.
No authoring, no UE/Blender dependency and no material or geometry mutation.
The checked-in verified-export-manifest.json is the trusted source contract.
"""
import hashlib
import json
import math
from pathlib import Path

NAMES = frozenset("AbyssFloor AbyssFoundation AbyssRimInlay AbyssArches RivenColumn Knight Maw Oracle BellPriest Shatterling Orb Lance Star Joanna Kluska DarkCrossbow HangingCenser CrimsonBanner CinderGolem AshWisp OrbBolt LanceBolt StarBolt EmberCenser VoidGrimoire CentipedeHead CentipedeSegment NightmareColossus BoneBreaker WhisperMother GraveReaper".split())
NAMES = frozenset("SM_" + n for n in NAMES)
ROLE_FILE = {"base": {"base.jpg", "base.png"}, "normal": {"normal.png"},
             "orm": {"orm.png"}, "ao": {"ao.png"}, "emission": {"emission.png"}}

class PackError(RuntimeError):
    pass

def require(test, message):
    if not test:
        raise PackError(message)

def read_json(path):
    try:
        return json.loads(path.read_text(encoding="utf-8"))
    except (OSError, ValueError) as exc:
        raise PackError("Invalid or missing JSON: " + str(path)) from exc

def sha(path):
    try:
        with path.open("rb") as stream:
            digest=hashlib.sha256()
            for block in iter(lambda: stream.read(1024*1024), b""):
                digest.update(block)
            return digest.hexdigest()
    except OSError as exc:
        raise PackError("Invalid or missing binary: " + str(path)) from exc

def confined(root, name):
    """Only explicitly expected local relative files may escape this helper."""
    root = root.resolve()
    target = (root / name).resolve()
    require(target.is_relative_to(root) and target.is_file(), "Missing or out-of-pack path: " + str(name))
    return target

def by_name(data):
    require(isinstance(data, list) and len(data) == len(NAMES), "Expected all twenty-five unique entries")
    require(all(isinstance(x, dict) and isinstance(x.get("name"), str) for x in data), "Malformed manifest")
    result = {x["name"]: x for x in data}
    require(set(result) == NAMES and len(result) == len(data), "Unexpected or duplicate mesh ID")
    return result

def close(a, b, tol=1e-5):
    return math.isfinite(a) and math.isfinite(b) and abs(a - b) <= tol

def verify_gltf(directory, entry, trusted):
    name = entry["name"]
    base = name + ".gltf"
    require(entry["file"] == name + "/" + base, name + ": invalid path")
    path = confined(directory, base)
    g = read_json(path)
    require(g.get("asset", {}).get("version") == "2.0" and not g.get("extensionsUsed"), name + ": glTF 2.0 without extensions required")
    require(g.get("scene") == 0 and g.get("scenes") == [{"nodes": [0]}] and
            g.get("nodes") == [{"name": name, "mesh": 0}], name + ": identity pivot/node transform required")
    mesh = [{"name": name, "primitives": [{"attributes": {"POSITION": 0, "NORMAL": 1, "TEXCOORD_0": 2}, "indices": 3, "material": 0}]}]
    require(g.get("meshes") == mesh, name + ": stable mesh and primitive required")
    v, t = trusted["vertices"], trusted["triangles"]
    size = 32*v + 6*t
    padded = (size + 3) & ~3
    require(g.get("buffers") == [{"uri": name + ".bin", "byteLength": padded}], name + ": invalid buffer URI/size")
    binary = confined(directory, name + ".bin")
    require(binary.stat().st_size == padded and sha(binary) == trusted["bufferSha"], name + ": geometry bytes changed")
    views = [{"buffer":0, "byteOffset":off, "byteLength":length, "target":target}
             for off,length,target in [(0,12*v,34962),(12*v,12*v,34962),(24*v,8*v,34962),(32*v,6*t,34963)]]
    require(g.get("bufferViews") == views, name + ": unsafe buffer layout")
    ac = g.get("accessors", [])
    require(len(ac) == 4, name + ": unexpected accessors")
    for i, (count, dtype, ctype) in enumerate([(v,"VEC3",5126),(v,"VEC3",5126),(v,"VEC2",5126),(3*t,"SCALAR",5123)]):
        expected = {"bufferView": i, "count": count, "type":dtype, "componentType":ctype}
        extras = {"min","max"} if i == 0 else set()
        require(set(ac[i]) == set(expected) | extras and all(ac[i].get(k)==val for k,val in expected.items()), name + ": accessor contract changed")
    require(len(ac[0]["min"]) == len(ac[0]["max"]) == 3 and all(close(ac[0][key][axis], trusted["bounds"][axis][j]) for axis in range(3) for j,key in enumerate(("min","max"))), name + ": declared scale/bounds changed")
    bindings = entry["images"]
    roles = [b["role"] for b in bindings]
    require(len(set(roles)) == len(roles) and roles[:2] == ["base","normal"], name + ": duplicate or missing material role")
    require(all(r in ROLE_FILE and b["filename"] in ROLE_FILE[r] for b,r in zip(bindings,roles)), name + ": unsafe texture filename")
    expected_images = [{"uri":b["filename"], **({"mimeType":"image/png"} if b["role"]=="orm" else {})} for b in bindings]
    require(g.get("images") == expected_images and g.get("textures") == [{"sampler":0,"source":i} for i in range(len(bindings))], name + ": texture URI/order changed")
    require(g.get("samplers") == [{"wrapS":10497,"wrapT":10497,"minFilter":9987,"magFilter":9729}], name + ": sampler changed")
    for b in bindings:
        require(sha(confined(directory,b["filename"])) == b["sha"], name + ": texture bytes changed: " + b["filename"])
    materials = g.get("materials", [])
    require(len(materials) == 1, name + ": expected one PBR material")
    m = materials[0]
    mr = m.get("pbrMetallicRoughness", {})
    require(m.get("name") == "M_" + name[3:] and m.get("doubleSided") is False and m.get("alphaMode","OPAQUE")=="OPAQUE", name + ": material name/opacity changed")
    require(mr.get("baseColorTexture") == {"index":0}, name + ": base color role missing")
    normal = {"index":1}
    if "orm" in roles or "ao" in roles:
        normal["scale"] = .65
    require(m.get("normalTexture") == normal, name + ": normal binding/scale changed")
    if "orm" in roles:
        orm = roles.index("orm")
        require(mr.get("metallicRoughnessTexture") == {"index":orm,"texCoord":0} and
                m.get("occlusionTexture") == {"index":orm,"texCoord":0,"strength":.7} and
                mr.get("metallicFactor") == 1 and mr.get("roughnessFactor") == 1, name + ": packed ORM role changed")
    elif "ao" in roles:
        ao = roles.index("ao")
        require(m.get("occlusionTexture") == {"index":ao,"texCoord":0,"strength":.78} and not mr.get("metallicRoughnessTexture"), name + ": standalone AO role changed")
    else:
        require(not m.get("occlusionTexture") and not mr.get("metallicRoughnessTexture"), name + ": unexpected packed role")
    if "emission" in roles:
        require(m.get("emissiveTexture") == {"index":roles.index("emission"),"texCoord":0} and m.get("emissiveFactor")==[.85,.85,.85], name + ": emissive role changed")
    else:
        require(not m.get("emissiveTexture") and not m.get("emissiveFactor"), name + ": unexpected emissive role")
    expected_material_keys={"name","pbrMetallicRoughness","doubleSided","normalTexture"}
    if "orm" in roles or "ao" in roles:
        expected_material_keys.add("occlusionTexture")
    if "emission" in roles:
        expected_material_keys.update(("emissiveTexture","emissiveFactor"))
    require(set(m)==expected_material_keys, name + ": unexpected material parameters")
    expected_mr_keys={"metallicFactor","roughnessFactor","baseColorFactor","baseColorTexture"}
    if "orm" in roles:
        expected_mr_keys.add("metallicRoughnessTexture")
    require(set(mr)==expected_mr_keys,name+": unexpected PBR parameters")
    if "orm" not in roles:
        factors={"SM_Joanna":(.46,.41),"SM_DarkCrossbow":(.46,.41),"SM_Kluska":(.03,.77),
                 "SM_RivenColumn":(.08,.79),"SM_Orb":(.64,.64),"SM_Lance":(.64,.64),"SM_Star":(.64,.64)}
        require((mr.get("metallicFactor"),mr.get("roughnessFactor"))==factors.get(name),name+": constant PBR factor changed")
    expected_base = [.78,.74,.68,1] if name=="SM_AbyssFloor" else [1,1,1,1]
    require(mr.get("baseColorFactor") == expected_base, name + ": base color factor changed")
    for field in ("roughnessFactor","metallicFactor"):
        require(isinstance(mr.get(field),(int,float)) and 0<=mr[field]<=1, name + ": invalid PBR factor")
    return g

def verify_pack(generated, trusted_manifest, source_project=None):
    """Check all artifacts BEFORE an Editor mutation. Returns entries and exact digests."""
    generated = Path(generated).resolve()
    trusted = by_name(read_json(Path(trusted_manifest)))
    actual = by_name(read_json(confined(generated,"manifest.json")))
    result = []
    for name in sorted(NAMES):
        a,b = actual[name],trusted[name]
        for field in ("vertices","triangles","images","bufferSha","sourceSha","file","degenerate","degenerateRemoved"):
            require(a.get(field)==b.get(field), name + ": stale manifest field " + field)
        require(len(a["bounds"])==3 and all(len(x)==2 for x in a["bounds"]) and
                all(close(a["bounds"][i][j],b["bounds"][i][j]) for i in range(3) for j in range(2)), name + ": manifest bounds changed")
        directory = (generated / name).resolve()
        require(directory.is_relative_to(generated) and directory.is_dir(), name + ": unsafe asset directory")
        g = verify_gltf(directory,a,b)
        digest = hashlib.sha256(json.dumps([g,a["images"]],sort_keys=True).encode("utf-8")).hexdigest()
        result.append((a,digest))
    # Active CC0 material source provenance is not inferred from filenames.
    cc0 = {image["source"] for entry,_ in result for image in entry["images"] if image["source"].startswith("UnrealPrototype/SourceAssets/CC0Materials/")}
    if cc0:
        require(source_project is not None, "CC0 runtime source provenance unavailable")
        root = Path(source_project).resolve()/"SourceAssets/CC0Materials"
        records = read_json(confined(root,"provenance.json"))
        recorded = {"UnrealPrototype/SourceAssets/CC0Materials/"+r["runtime"]["filename"] for r in records}
        require(recorded==cc0 and len(records)==len(cc0), "CC0 binding provenance mismatch")
        for r in records:
            runtime=r["runtime"]
            require(r["license"]=="CC0 1.0" and r["license_url"]=="https://polyhaven.com/license" and
                    r["source"].startswith("https://dl.polyhaven.org/file/ph-assets/Textures/") and r["width"]==r["height"]==2048,
                    "CC0 provenance invalid")
            file=confined(root,runtime["filename"])
            record_source="UnrealPrototype/SourceAssets/CC0Materials/"+runtime["filename"]
            source_hashes={image["sourceSha"] for entry,_ in result for image in entry["images"] if image["source"]==record_source}
            require(source_hashes=={runtime["sha256"]} and file.stat().st_size==runtime["bytes"] and sha(file)==runtime["sha256"], "CC0 runtime source mismatch")
    # New original enemy inputs are independently pinned before Editor mutation.
    require(source_project is not None, "Enemy expansion source provenance unavailable")
    expansion = Path(source_project).resolve()/"SourceAssets/Expansion"
    provenance = read_json(confined(expansion,"provenance.json"))
    require(provenance.get("sourceCommit")=="fc0b777f22c12611cda8200588981209df9890f4" and
            provenance.get("generatorBlob")=="c33e389945b1fdbbe3005b42e2077a15f68da218",
            "Enemy expansion provenance invalid")
    expected = {"SM_CinderGolem":("CinderGolem.bytes","81d10f3a630f82ed24d73bf4d07fae19fca93d5b77a8c5c515fecd706b4ad0d3",5328,6744,55,6689),
                "SM_AshWisp":("AshWisp.bytes","7537ae848c9662e16d99ba42ec1de8ea1620c292be7141d696c9d28fcc08382d",4320,5440,91,5349)}
    textures = {"base":("ExpansionEnemy_Albedo.png","a7eabd539f298ac17639778c52c633f927c186fa50a46d5a5b2f866ea9d6c5a8"),
                "normal":("ExpansionEnemy_Normal.png","0bc2645afb25841734744d2b3488cee56baa7e39dcd08eb6661a51c0b65dee18"),
                "orm":("ExpansionEnemy_Packed.png","e8bf841fab29b242a4d4767cd8d5f247f0cf8bc4bd195d67ede82432ea4abc84")}
    mesh_records = provenance.get("meshes",[])
    texture_records = provenance.get("textures",[])
    require(len(mesh_records)==2 and len(texture_records)==3, "Enemy expansion provenance cardinality")
    require({x["name"]:(x["file"],x["sha256"],x["vertices"],x["sourceTriangles"],x["degenerateRemoved"],x["triangles"]) for x in mesh_records}==expected,
            "Enemy expansion source manifest mismatch")
    require({x["role"]:(x["file"],x["sha256"]) for x in texture_records}==textures,
            "Enemy expansion texture provenance mismatch")
    for name,(filename,digest,v,source_t,removed,t) in expected.items():
        f=confined(expansion,filename)
        require(sha(f)==digest and f.stat().st_size==12+32*v+6*source_t, name+": original RCW1 bytes changed")
        with f.open("rb") as stream:
            head=stream.read(12)
        require(head[:4]==b"RCW1" and int.from_bytes(head[4:8],"little")==v and int.from_bytes(head[8:12],"little")==source_t*3,
                name+": source geometry header mismatch")
    for filename,digest in textures.values():
        f=confined(expansion,filename)
        require(sha(f)==digest,"Enemy expansion texture bytes changed")
        with f.open("rb") as stream:
            head=stream.read(29)
        require(head[:8]==b"\x89PNG\r\n\x1a\n" and head[12:16]==b"IHDR" and
                int.from_bytes(head[16:20],"big")==1024 and int.from_bytes(head[20:24],"big")==1024 and head[24:29]==bytes([8,6,0,0,0]),
                "Enemy expansion texture must be 1024 RGBA8")

    # The original fc0 inputs above remain pinned. Only the two registered
    # meshes are replaced by original Blender redesigns with exact envelope.
    gothic = Path(source_project).resolve()/"SourceAssets/ExpansionDetail"
    proof=read_json(confined(gothic,"provenance.json"))
    require(proof.get("schema")=="ember.original-gothic-thralls.v1" and
            proof.get("baselineCommit")=="4c67502f0e80ac629880942ca358ab7e48d61b3d" and
            proof.get("rejectedCodexReference")=="3a1cb190851ec95498962bfe11d7b2e7cb8e77e5",
            "Gothic thrall provenance invalid")
    gothic_meshes={'SM_CinderGolem': ('CinderGolem.bytes', '5d8652a3326a73374023c91eaa184e97592dd2f77e2d795cf3e217bb2acfbd67', 6366, 9316, [[-0.9100000262260437, 0.9100000262260437], [-0.019999980926513672, 3.4700803756713867], [-1.769415259361267, 1.769415259361267]]), 'SM_AshWisp': ('AshWisp.bytes', 'c3638d12e8b03b35851769f8d0f455337e4b94ba640ab686364bac54dfeee04c', 9056, 14034, [[-0.6839120984077454, 0.6839120984077454], [-0.6193094849586487, 2.8550000190734863], [-1.0499999523162842, 1.0500000715255737]])}
    gothic_textures={'base': ('ThrallAlbedo.jpg', 'b2d51bb8bb1012c9a80786672d2a5811cb01a8cce300af70eac389dcbf116fa5', 2048, 2048), 'normal': ('ThrallNormal.png', '7dd556e128261d10b365a442f2c0048f01bc1691d0f2c74e27499777d8cd0e6a', 1024, 1024), 'orm': ('ThrallPacked.png', '9d3f7d4d4fdf9f463d12c7b0e225de0b96e52945e94090cc34e7a83a52714a8f', 1024, 1024)}
    require({e["name"]:(e["file"],e["sha256"],e["vertices"],e["triangles"],e["sourceBounds"]) for e in proof["meshes"]}==gothic_meshes,
            "Gothic thrall geometry proof mismatch")
    require({e["role"]:(e["file"],e["sha256"],e["width"],e["height"]) for e in proof["textures"]}==gothic_textures,
            "Gothic thrall texture proof mismatch")
    import struct
    for name,(filename,digest,v,t,bounds) in gothic_meshes.items():
        f=confined(gothic,filename);data=f.read_bytes()
        require(sha(f)==digest and len(data)==12+32*v+6*t and struct.unpack_from("<4sII",data)==(b"RCW1",v,t*3),name+": gothic RCW1 geometry mismatch")
        rec=actual[name]
        require((rec["sourceSha"],rec["vertices"],rec["triangles"],rec.get("degenerateRemoved"))==(digest,v,t,0),name+": gothic geometry contract mismatch")
        def rcw_bounds(buffer):
            count=struct.unpack_from("<I",buffer,4)[0]
            points=[struct.unpack_from("<3f",buffer,12+32*i) for i in range(count)]
            return [[min(p[k] for p in points),max(p[k] for p in points)] for k in range(3)]
        require(rcw_bounds(data)==bounds==rcw_bounds(confined(expansion,filename).read_bytes()),name+": gothic source envelope changed")
        require([i["role"] for i in rec["images"]]==["base","normal","orm"],name+": gothic roles changed")
        for entry in rec["images"]:
            file,hash_value,width,height=gothic_textures[entry["role"]]
            source=confined(gothic,file)
            require(entry["source"]=="UnrealPrototype/SourceAssets/ExpansionDetail/"+file and entry["sourceSha"]==hash_value==sha(source),name+": gothic texture source changed")
            if entry["role"]!="base":
                head=source.read_bytes()[:29]
                require(head[:8]==b"\x89PNG\r\n\x1a\n" and head[12:16]==b"IHDR" and
                        int.from_bytes(head[16:20],"big")==width and int.from_bytes(head[20:24],"big")==height and
                        head[24:29]==bytes([8,2 if entry["role"]=="normal" else 6,0,0,0]),name+": gothic PNG dimensions/format mismatch")
    magic={image["source"] for entry,_ in result for image in entry["images"] if image["source"].startswith("UnrealPrototype/SourceAssets/MagicBolts/")}
    if magic:
        require(source_project is not None, "Magic bolt source proof unavailable")
        root=Path(source_project).resolve()/"SourceAssets/MagicBolts"
        proof=read_json(confined(root,"provenance.json"))
        require(proof["sourceCommit"]=="7cf19c76d011e1fcb28f4bc75557fac40769cdf5" and len(proof["meshes"])==len(proof["textures"])==3,"Magic bolt proof mismatch")
        for record in proof["meshes"]+proof["textures"]:
            raw=confined(root/"Originals",Path(record["original"]["path"]).name)
            pinned={"OrbBolt.bytes":"4fee1e3039efe33edda94f28079bb6c298c3d14a","LanceBolt.bytes":"6d8acc566acda6de633ad1a487adbbf5d0c1e380","StarBolt.bytes":"9f0385bf71e2476db1e77aef4c75ae45a6921477",
                    "ExpansionRelic_Albedo.png":"a7a34f2984431f031724cb962a311d7f6d626bc7","ExpansionRelic_Normal.png":"15c96d8b9645a6e4e56e6c6886d1e7dfcb28dfef","ExpansionRelic_Packed.png":"6e6309770dee6c4b66b284d2484ae5e2adc6549d"}
            raw_bytes=raw.read_bytes()
            git_blob=hashlib.sha1(f"blob {len(raw_bytes)}\0".encode()+raw_bytes).hexdigest()
            require(record["original"]["git_blob"]==pinned.get(raw.name)==git_blob and sha(raw)==record["original"]["sha256"],"Magic bolt original bytes changed")
            ready=confined(root,record["derived"]["file"])
            require(sha(ready)==record["derived"]["sha256"],"Magic bolt derived bytes changed")
        require(magic=={"UnrealPrototype/SourceAssets/MagicBolts/"+r["derived"]["file"] for r in proof["textures"]},"Magic bolt texture binding mismatch")
        for r in proof["textures"]:
            path="UnrealPrototype/SourceAssets/MagicBolts/"+r["derived"]["file"]
            hashes={image["sourceSha"] for entry,_ in result for image in entry["images"] if image["source"]==path}
            require(hashes=={r["derived"]["sha256"]},"Magic bolt texture source proof mismatch")
        for r in proof["meshes"]:
            mesh=actual[r["name"]]
            require(mesh["sourceSha"]==r["derived"]["sha256"],"Magic bolt geometry source hash changed")
    # Check source geometry and texture bytes directly even during staged validation.
    detail = Path(source_project).resolve()/"SourceAssets/ThreatsDetail"
    for name, count, tris, bounds in (
            ("BellPriest",7580,12884,[[-.625,.625],[-.655,.755],[-.5687,.5687]]),
            ("Shatterling",4605,7400,[[-.5264,.5264],[-.3437,.3439],[-.3968,.416]])):
        row=actual["SM_"+name]
        require((row["vertices"],row["triangles"],row["bounds"])==(count,tris,bounds),
                name+": detailed threat dimensions/cardinality changed")
        geometry=confined(detail,name+".bytes")
        require(sha(geometry)==row["sourceSha"],name+": detailed threat source geometry changed")
        with geometry.open("rb") as stream:
            header=stream.read(12)
        require(header[:4]==b"UEM1" and int.from_bytes(header[4:8],"little")==count and
                int.from_bytes(header[8:12],"little")==tris*3 and geometry.stat().st_size==12+16*count+6*tris,
                name+": detailed threat source geometry header changed")
        for image, suffix in zip(row["images"],("Albedo.jpg","Normal.png","Packed.png")):
            source=confined(detail,name+suffix)
            require(image["source"]=="UnrealPrototype/SourceAssets/ThreatsDetail/"+source.name and
                    sha(source)==image["sourceSha"],name+": detailed threat source texture changed")
    # New authored FPP assets preserve the exact previous bounding envelopes;
    # all material source maps and the RCW1 geometry are independently checked.
    focus=Path(source_project).resolve()/"SourceAssets/FocusRelics"
    for name,count,tris,bounds in (
            ("Orb",9385,15680,[[-.99,.99],[-.7826,.7826],[-.99,.99]]),
            ("Star",8991,15000,[[-1.04,1.04],[-.09,.228],[-.9007,.9007]])):
        row=actual["SM_"+name]
        require((row["vertices"],row["triangles"])==(count,tris) and
                all(close(row["bounds"][i][j],bounds[i][j],1e-6) for i in range(3) for j in range(2)),
                name+": forged focus size/cardinality changed")
        geometry=confined(focus,name+".bytes")
        require(sha(geometry)==row["sourceSha"],name+": forged focus source geometry changed")
        with geometry.open("rb") as stream:
            header=stream.read(12)
        require(header[:4]==b"RCW1" and int.from_bytes(header[4:8],"little")==count and
                int.from_bytes(header[8:12],"little")==tris*3 and geometry.stat().st_size==12+32*count+6*tris,
                name+": forged focus source geometry header changed")
        require([i["role"] for i in row["images"]]==["base","normal","orm"],name+": forged focus material roles changed")
        for entry,file in zip(row["images"],("RelicAlbedo.jpg","RelicNormal.png","RelicPacked.png")):
            source=confined(focus,file)
            require(entry["source"]=="UnrealPrototype/SourceAssets/FocusRelics/"+file and
                    sha(source)==entry["sourceSha"],name+": forged focus source texture changed")
    # Final two authored first-person relics; the old identity transforms,
    # asymmetric extent/centres and original role count remain fixed.
    last=Path(source_project).resolve()/"SourceAssets/LastFocus"
    for name,count,tris,bounds,roles in (
            ("Lance",7643,12744,[[-.38,.38],[-.26,.26],[-2.1,.0975]],["base","normal","orm"]),
            ("DarkCrossbow",7276,12140,[[-.5198,.5198],[-.1877,.1516],[-.2502,.75]],["base","normal"])):
        row=actual["SM_"+name]
        require((row["vertices"],row["triangles"])==(count,tris) and
                all(close(row["bounds"][i][j],bounds[i][j],1e-6) for i in range(3) for j in range(2)),
                name+": final focus size/cardinality changed")
        geometry=confined(last,name+".bytes")
        require(sha(geometry)==row["sourceSha"],name+": final focus source geometry changed")
        with geometry.open("rb") as stream:
            header=stream.read(12)
        require(header[:4]==b"RCW1" and int.from_bytes(header[4:8],"little")==count and
                int.from_bytes(header[8:12],"little")==tris*3 and geometry.stat().st_size==12+32*count+6*tris,
                name+": final focus source geometry header changed")
        require([i["role"] for i in row["images"]]==roles,name+": final focus material roles changed")
        paths=["LastFocus/LastFocusAlbedo.jpg","FocusRelics/RelicNormal.png","FocusRelics/RelicPacked.png"]
        for entry,file in zip(row["images"],paths):
            source=confined(last.parent,file)
            require(entry["source"]=="UnrealPrototype/SourceAssets/"+file and
                    sha(source)==entry["sourceSha"],name+": final focus source texture changed")
    return result

def check_ue_cm_bounds(entry, center, extents):
    """Native UE Z-up. Check each horizontal size + center magnitude as a pair;
    allow handedness/XY permutation from Interchange, but no scale, pivot or height drift.
    Signed horizontal facing must still be inspected in native game.
    """
    bounds=entry["bounds"]
    expected_center=[(a+b)*50 for a,b in bounds]
    expected_extent=[(b-a)*50 for a,b in bounds]
    tolerance=max(.2,max(expected_extent)*.0002)
    require(len(center)==len(extents)==3 and all(math.isfinite(x) for x in (*center,*extents)), entry["name"]+": invalid native bounds")
    require(close(center[2],expected_center[1],tolerance) and close(extents[2],expected_extent[1],tolerance), entry["name"]+": vertical scale/pivot mismatch (cm)")
    expected=sorted([(expected_extent[i],abs(expected_center[i])) for i in (0,2)])
    actual=sorted([(extents[i],abs(center[i])) for i in (0,1)])
    require(all(close(x,y,tolerance) for a,b in zip(actual,expected) for x,y in zip(a,b)), entry["name"]+": horizontal scale/pivot mismatch (cm)")
