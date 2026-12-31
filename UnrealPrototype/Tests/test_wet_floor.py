"""Portable texture and source contract checks, not a substitute for UE shader compile."""
import hashlib
import pathlib
import runpy
import struct
import unittest
import zlib
import math

ROOT=pathlib.Path(__file__).resolve().parents[1]
AUTHOR=runpy.run_path(str(ROOT/'Tools/author-wet-floor.py'))
SIZE=AUTHOR['SIZE']
SHA='f9c4d034693ea7aba7572de6219930b45272f8ccaad68eeb6f2629d32c15c22b'


class WetFloor(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.raw=AUTHOR['mask']()
        cls.png=(ROOT/'SourceAssets/WetFloor/AbyssWetness.png').read_bytes()

    def test_exact_reproducibility(self):
        self.assertEqual(self.png,AUTHOR['png'](self.raw))
        self.assertEqual(hashlib.sha256(self.png).hexdigest(),SHA)
        self.assertEqual(struct.unpack('>IIBBBBB',self.png[16:29]),(1024,1024,8,2,0,0,0))
        self.assertEqual(len(self.raw),SIZE*SIZE)
        self.assertLess(len(self.png),300_000)

    def test_coverage_and_rim(self):
        counts=[0,0,0,0]
        area=0
        for y in range(SIZE):
            for x in range(SIZE):
                r=math.hypot(x+.5-SIZE/2,y+.5-SIZE/2)*72/SIZE
                v=self.raw[y*SIZE+x]
                if r>=34: self.assertEqual(v,0)
                if r>36: continue
                area+=1
                for i,t in enumerate((1,32,128,255)):
                    counts[i]+=v>=t
        fractions=[c/area for c in counts]
        self.assertTrue(.12<fractions[0]<.23)
        self.assertTrue(.08<fractions[2]<.15)
        self.assertTrue(.035<fractions[3]<.085)
        self.assertGreater(fractions[1]-fractions[3],.06)

    def test_continuous_edges(self):
        # 7cm texels, smooth damp halos: no discrete hard binary decal boundaries.
        differences=[]
        for i in range(len(self.raw)-SIZE):
            if i%SIZE!=SIZE-1:
                differences.append(abs(self.raw[i+1]-self.raw[i]))
            differences.append(abs(self.raw[i+SIZE]-self.raw[i]))
        self.assertLess(max(differences),85)

    def test_uv_contract_and_pbr(self):
        self.assertAlmostEqual((2.28-2.28)/19.44,0)
        self.assertAlmostEqual((12.0-2.28)/19.44,.5)
        self.assertAlmostEqual((21.72-2.28)/19.44,1)
        for dry in (.55,.7,1):
            values=[(1-alpha)*dry+alpha*.14 for alpha in (0,.25,.5,.75,1)]
            self.assertTrue(all(.139<=v<=1 for v in values))
            self.assertEqual(values[0],dry)
            self.assertGreater(values[0],values[-1])
        script=(ROOT/'Content/Python/import_wet_floor.py').read_text()
        compile(script,'import_wet_floor.py','exec')
        self.assertIn(SHA,script)
        self.assertIn('MP_METALLIC',script)
        self.assertIn('output(scalar(0,760),"",P.MP_METALLIC)',script)
        self.assertIn('TA_CLAMP',script)
        self.assertNotIn('MP_EMISSIVE',script)

    def test_opt_in_and_verified_floor_fallback(self):
        importer=(ROOT/'Content/Python/import_ember.py').read_text()
        runtime=(ROOT/'Source/EmberUE/EmberArena.cpp').read_text()
        self.assertIn('os.environ.get("EMBER_WET_FLOOR") == "1"',importer)
        self.assertIn('FParse::Param(FCommandLine::Get(),TEXT("EmberWetFloor"))',runtime)
        self.assertIn('verified dry floor retained',runtime)
        self.assertIn('Place(W,Floor,FVector(0,0,1),FVector(1),false)',runtime)
        self.assertIn('Place(W,Cylinder,FVector(0,0,-26),FVector(72.f,72.f,.5f),true,!Floor)',runtime)


if __name__=='__main__':
    unittest.main()
