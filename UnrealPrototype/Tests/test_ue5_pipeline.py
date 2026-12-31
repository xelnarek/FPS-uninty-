"""Portable regressions against the real generated pack. No Unreal required."""
import json
from pathlib import Path
import shutil
import sys
import tempfile
import unittest
PROJECT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(PROJECT/"Tools"))
from verify_ue5_pack import verify_pack, PackError, check_ue_cm_bounds
TRUSTED=PROJECT/"Docs/verified-export-manifest.json"
class PipelineTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.tmp=tempfile.TemporaryDirectory()
        cls.pack=Path(cls.tmp.name)/"GeneratedImport"
        shutil.copytree(PROJECT/"GeneratedImport",cls.pack)
    @classmethod
    def tearDownClass(cls):
        cls.tmp.cleanup()
    def verify(self):
        return verify_pack(self.pack,TRUSTED,PROJECT)
    def rejected_json(self,rel,mutate,match):
        p=self.pack/rel;original=p.read_bytes()
        try:
            data=json.loads(original);mutate(data)
            p.write_text(json.dumps(data))
            with self.assertRaisesRegex(PackError,match): self.verify()
        finally: p.write_bytes(original)
    def rejected_bytes(self,rel,remove=False):
        p=self.pack/rel;original=p.read_bytes()
        try:
            if remove: p.unlink()
            else: p.write_bytes(original[:-1]+bytes([original[-1]^1]))
            with self.assertRaises(PackError): self.verify()
        finally: p.write_bytes(original)
    def test_real_pack(self):
        records=self.verify()
        self.assertEqual(len(records),31)
        self.assertEqual(sum(len(x["images"]) for x,_ in records),93)
        self.assertEqual(sum(x["triangles"] for x,_ in records if x["name"] not in {"SM_EmberCenser","SM_VoidGrimoire","SM_CentipedeHead","SM_CentipedeSegment","SM_NightmareColossus","SM_BoneBreaker","SM_WhisperMother","SM_GraveReaper"}),204436)
        self.assertEqual(sum(x["triangles"] for x,_ in records),292092)
        self.assertEqual(next(x["triangles"] for x,_ in records if x["name"]=="SM_Knight"),12344)
        names={x["name"]:{i["role"] for i in x["images"]} for x,_ in records}
        for name in ("SM_EmberCenser","SM_VoidGrimoire"):
            self.assertEqual(names[name],{"base","normal","orm","emission"})
    def test_new_relic_corruption(self):
        self.rejected_bytes("SM_EmberCenser/SM_EmberCenser.bin")
        self.rejected_bytes("SM_VoidGrimoire/emission.png")
    def test_segmented_nightmare_pack(self):
        records={e["name"]:e for e,_ in self.verify()}
        for name,v,t,center,extent in (
            ("SM_CentipedeHead",3408,5392,(0,0,0),(40,40,32)),
            ("SM_CentipedeSegment",1505,2384,(0,0,0),(38,35,26)),
            ("SM_NightmareColossus",14793,23976,(0,0,200),(94,94,200))):
            record=records[name]
            self.assertEqual((record["vertices"],record["triangles"]),(v,t))
            self.assertEqual([x["role"] for x in record["images"]],["base","normal","orm"])
            check_ue_cm_bounds(record,center,extent)
            self.rejected_bytes(name+"/"+name+".bin")
            self.rejected_bytes(name+"/orm.png")
    def test_nightmare_trinity_pack(self):
        records={e["name"]:e for e,_ in self.verify()}
        for name,v,t,extent in (
            ("SM_BoneBreaker",7361,11756,(80,80,110)),
            ("SM_WhisperMother",8111,13116,(60,68,105)),
            ("SM_GraveReaper",5532,8736,(73,62,42))):
            record=records[name]
            self.assertEqual((record["vertices"],record["triangles"]),(v,t))
            self.assertEqual([x["role"] for x in record["images"]],["base","normal","orm"])
            check_ue_cm_bounds(record,(0,0,0),extent)
            self.rejected_bytes(name+"/"+name+".bin")
            self.rejected_bytes(name+"/orm.png")
    def test_duplicate_manifest_id(self):
        self.rejected_json("manifest.json",lambda x:x.__setitem__(1,x[0]),"duplicate mesh ID")
    def test_stale_manifest_image(self):
        self.rejected_json("manifest.json",lambda x:x[0]["images"][0].__setitem__("sha","bad"),"stale manifest field images")
    def test_path_escape(self):
        self.rejected_json("SM_Knight/SM_Knight.gltf",lambda x:x["buffers"][0].__setitem__("uri","../../outside.bin"),"buffer URI")
    def test_transformed_pivot(self):
        self.rejected_json("SM_Knight/SM_Knight.gltf",lambda x:x["nodes"][0].__setitem__("translation",[1,0,0]),"identity pivot")
    def test_wrong_unit_bounds(self):
        self.rejected_json("SM_Knight/SM_Knight.gltf",lambda x:x["accessors"][0].__setitem__("max",[122,81,63]),"scale/bounds")
    def test_wrong_accessor_offset(self):
        self.rejected_json("SM_Knight/SM_Knight.gltf",lambda x:x["bufferViews"][2].__setitem__("byteOffset",0),"buffer layout")
    def test_wrong_normal_input(self):
        self.rejected_json("SM_Knight/SM_Knight.gltf",lambda x:x["materials"][0]["normalTexture"].__setitem__("index",0),"normal binding")
    def test_wrong_orm_input(self):
        self.rejected_json("SM_Knight/SM_Knight.gltf",lambda x:x["materials"][0]["occlusionTexture"].__setitem__("index",0),"packed ORM")
    def test_wrong_constant_pbr(self):
        self.rejected_json("SM_DarkCrossbow/SM_DarkCrossbow.gltf",lambda x:x["materials"][0]["pbrMetallicRoughness"].__setitem__("metallicFactor",0),"constant PBR")
    def test_wrong_image(self): self.rejected_bytes("SM_Knight/normal.png")
    def test_missing_image(self): self.rejected_bytes("SM_Knight/orm.png",remove=True)
    def test_wrong_geometry_bytes(self): self.rejected_bytes("SM_Knight/SM_Knight.bin")
    def test_new_enemy_tamper(self):
        self.rejected_bytes("SM_CinderGolem/SM_CinderGolem.bin")
        self.rejected_bytes("SM_AshWisp/normal.png")
        self.rejected_json("manifest.json",lambda x:next(e for e in x if e["name"]=="SM_AshWisp").__setitem__("degenerateRemoved",1),"stale manifest field degenerateRemoved")
        self.rejected_json("manifest.json",lambda x:next(e for e in x if e["name"]=="SM_CinderGolem").__setitem__("sourceSha","bad"),"stale manifest field sourceSha")
    def test_forged_focus_contract(self):
        self.rejected_bytes("SM_Orb/SM_Orb.bin")
        self.rejected_bytes("SM_Star/orm.png")
        self.rejected_json("SM_Orb/SM_Orb.gltf",lambda x:x["materials"][0]["occlusionTexture"].__setitem__("index",0),"packed ORM")
        self.rejected_json("SM_Star/SM_Star.gltf",lambda x:x["nodes"][0].__setitem__("translation",[0,0,.1]),"identity pivot")
    def test_repaired_bolt_corrupt_geometry(self):
        self.rejected_bytes("SM_OrbBolt/SM_OrbBolt.bin")
    def test_repaired_bolt_corrupt_orm(self):
        self.rejected_bytes("SM_StarBolt/orm.png")
    def test_repaired_bolt_stale_provenance(self):
        self.rejected_json("manifest.json",lambda x:next(e for e in x if e["name"]=="SM_LanceBolt").__setitem__("sourceSha","bad"),"stale manifest field sourceSha")
    def test_detailed_threats_source_contract(self):
        records={e["name"]:e for e,_ in self.verify()}
        for name,v,t in (("SM_BellPriest",7580,12884),("SM_Shatterling",4605,7400)):
            self.assertEqual((records[name]["vertices"],records[name]["triangles"]),(v,t))
            self.assertEqual([x["role"] for x in records[name]["images"]],["base","normal","orm"])
        self.rejected_bytes("SM_BellPriest/SM_BellPriest.bin")
        self.rejected_bytes("SM_Shatterling/normal.png")
        self.rejected_json("manifest.json",lambda x:next(e for e in x if e["name"]=="SM_BellPriest").__setitem__("sourceSha","bad"),"stale manifest field sourceSha")
    def test_nightmare_threats_source_contract(self):
        records={e["name"]:e for e,_ in self.verify()}
        for name,v,t in (("SM_Maw",6827,10856),("SM_Oracle",8330,13840)):
            self.assertEqual((records[name]["vertices"],records[name]["triangles"]),(v,t))
            self.assertEqual([x["role"] for x in records[name]["images"]],["base","normal","orm","emission"])
            self.rejected_bytes(name+"/"+name+".bin")
            self.rejected_bytes(name+"/emission.png")
    def test_last_focus_contract(self):
        for name,v,t in (("SM_Lance",7643,12744),("SM_DarkCrossbow",7276,12140)):
            records={e["name"]:e for e,_ in self.verify()}
            self.assertEqual((records[name]["vertices"],records[name]["triangles"]),(v,t))
            self.rejected_bytes(name+"/"+name+".bin")
        self.rejected_bytes("SM_Lance/orm.png")
        self.rejected_bytes("SM_DarkCrossbow/normal.png")
        self.rejected_json("SM_Lance/SM_Lance.gltf",lambda x:x["nodes"][0].__setitem__("translation",[0,0,.1]),"identity pivot")
    def test_native_centimeters_contract(self):
        records=dict((entry["name"],entry) for entry,_ in self.verify())
        floor=records["SM_AbyssFloor"]
        check_ue_cm_bounds(floor,(0,0,0),(3600,3600,0))
        with self.assertRaisesRegex(PackError,"horizontal scale/pivot"):
            check_ue_cm_bounds(floor,(0,0,0),(36,36,0))
        knight=records["SM_Knight"];b=knight["bounds"]
        c=[(x+y)*50 for x,y in b];e=[(y-x)*50 for x,y in b]
        check_ue_cm_bounds(knight,(-c[2],c[0],c[1]),(e[2],e[0],e[1]))
        with self.assertRaisesRegex(PackError,"vertical scale/pivot"):
            check_ue_cm_bounds(knight,(-c[2],c[0],c[1]+100),(e[2],e[0],e[1]))
if __name__=="__main__": unittest.main(verbosity=2)
