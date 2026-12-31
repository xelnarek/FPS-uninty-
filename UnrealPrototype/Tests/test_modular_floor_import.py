"""Portable exact payload and source contract checks; no native UE claim."""
from pathlib import Path
import runpy
import sys
import types
import unittest
from unittest.mock import patch
ROOT=Path(__file__).resolve().parents[1]
SCRIPT=ROOT/"Content/Python/import_modular_floor.py"
with patch.dict(sys.modules,{"unreal":types.ModuleType("unreal")}):
    M=runpy.run_path(str(SCRIPT))

class ModularFloorImport(unittest.TestCase):
    def test_bad_payload(self):
        for candidate in (b"",b"glTF",bytes(M["SIZE"])):
            with self.assertRaises(RuntimeError): M["verified_glb"](candidate)

    def test_exact_payload_when_staged(self):
        p=ROOT.joinpath(*M["SOURCE"])
        if not p.is_file(): self.skipTest("Exact separate art pack not staged")
        payload=p.read_bytes()
        self.assertEqual(M["verified_glb"](payload),[{"role":"base"},{"role":"normal"},{"role":"orm"}])
        damaged=bytearray(payload); damaged[-1]^=1
        with self.assertRaises(RuntimeError): M["verified_glb"](damaged)

    def test_signed_import_bounds(self):
        def vec(*v):return types.SimpleNamespace(x=v[0],y=v[1],z=v[2])
        def mesh(low,high):return types.SimpleNamespace(get_bounding_box=lambda:types.SimpleNamespace(min=vec(*low),max=vec(*high)))
        self.assertTrue(M["bounds_ok"](mesh((-3600,-3600,-14),(3600,3600,0))))
        for lo,hi in [((-36,-36,-.14),(36,36,0)),((-3600,-3600,0),(3600,3600,14)),((-3600,-3600,-14),(3600,3600,1)),((-3600,-3600,-13),(3600,3600,0))]:
            self.assertFalse(M["bounds_ok"](mesh(lo,hi)))

    def test_source_contract(self):
        importer=(ROOT/"Content/Python/import_ember.py").read_text()
        runtime=(ROOT/"Source/EmberUE/EmberArena.cpp").read_text()
        qa=(ROOT/"Tools/NativeQA.ps1").read_text()
        self.assertIn('os.environ.get("EMBER_MODULAR_FLOOR") == "1"',importer)
        self.assertIn('os.environ.get("EMBER_WET_FLOOR") == "1"',importer)
        self.assertIn('Place(W,Cylinder,FVector(0,0,-26),FVector(72.f,72.f,.5f),true,!Floor)',runtime)
        self.assertIn('Place(W,Floor,FVector(0,0,1),FVector(1),false)',runtime)
        self.assertIn('SafeRadius=3490.f',runtime)
        self.assertIn('Hit.GetComponent()!=C',runtime)
        self.assertIn('TryModularFloor(Surface,Floor,nullptr)',runtime)
        self.assertIn('TryModularFloor(Surface,Floor,Floor)',runtime)
        self.assertIn('Surface->GetMaterial(0)==Floor->GetMaterial(0)',runtime)
        self.assertIn('Surface->SetStaticMesh(Candidate)',runtime)
        self.assertIn('Surface->SetStaticMesh(Dry)',runtime)
        self.assertIn('EMBER FLOOR LOOKDEV CONFLICT',runtime)
        self.assertEqual(qa.count('EMBER NATIVE MODULAR FLOOR PASS: $selection actual mesh/material'),2)
        self.assertIn('EMBER MODULAR FLOOR IMPORT READY',qa)

if __name__=="__main__": unittest.main()
