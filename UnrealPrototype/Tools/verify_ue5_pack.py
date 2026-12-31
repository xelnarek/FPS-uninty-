"""Standard-library preflight for the project's actual generated glTF 2.0 pack.
No authoring, no UE/Blender dependency and no material or geometry mutation.
The checked-in verified-export-manifest.json is the trusted source contract.
"""
import hashlib
import json
import math
from pathlib import Path

NAMES = frozenset("AbyssFloor AbyssFoundation AbyssRimInlay AbyssArches RivenColumn Knight Maw Oracle BellPriest Shatterling Orb Lance Star Joanna Kluska DarkCrossbow HangingCenser CrimsonBanner".split())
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
    require(isinstance(data, list) and len(data) == len(NAMES), "Expected all eighteen unique entries")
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
        for field in ("vertices","triangles","images","bufferSha","file","degenerate"):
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
