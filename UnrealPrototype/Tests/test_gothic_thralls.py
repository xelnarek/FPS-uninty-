"""Portable exact RCW1 geometry, UV and provenance contracts for the two redesigns."""
import collections,hashlib,json,math,struct,unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
DETAIL=ROOT/'SourceAssets/ExpansionDetail'
BASE=ROOT/'SourceAssets/Expansion'
def digest(path): return hashlib.sha256(path.read_bytes()).hexdigest()
def decode(path):
    b=path.read_bytes();magic,n,m=struct.unpack_from('<4sII',b)
    assert magic==b'RCW1' and m%3==0 and len(b)==12+32*n+2*m
    v=list(struct.iter_unpack('<8f',b[12:12+32*n]));ind=struct.unpack_from('<'+'H'*m,b,12+32*n)
    return v,ind
def bounds(v):
    return [[min(p[k] for p in v),max(p[k] for p in v)] for k in range(3)]
def cross(a,b):return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
class GothicThralls(unittest.TestCase):
    def test_exact_source_and_closed_topology(self):
        proof=json.loads((DETAIL/'provenance.json').read_text())
        self.assertEqual(digest(ROOT/proof['author']),proof['authorSha256'])
        for record in proof['meshes']:
            with self.subTest(record['name']):
                path=DETAIL/record['file'];v,idx=decode(path)
                self.assertEqual(digest(path),record['sha256'])
                self.assertEqual((len(v),len(idx)//3),(record['vertices'],record['triangles']))
                self.assertEqual(bounds(v),record['sourceBounds'])
                self.assertEqual(bounds(v),bounds(decode(BASE/record['file'])[0]))
                self.assertEqual(len(set(idx)),len(v))
                self.assertTrue(all(math.isfinite(x) for p in v for x in p))
                self.assertTrue(all(abs(math.hypot(*p[3:6])-1)<1e-4 and all(0<=x<=1 for x in p[6:]) for p in v))
                edges=collections.Counter();dirs=collections.Counter()
                for off in range(0,len(idx),3):
                    a,b,c=(v[i] for i in idx[off:off+3])
                    u=tuple(b[k]-a[k] for k in range(3));w=tuple(c[k]-a[k] for k in range(3));n=cross(u,w)
                    self.assertGreater(math.hypot(*n),1e-10)
                    self.assertGreater(sum(n[k]*(a[3+k]+b[3+k]+c[3+k]) for k in range(3)),0)
                    self.assertGreater(abs((b[6]-a[6])*(c[7]-a[7])-(b[7]-a[7])*(c[6]-a[6])),1e-10)
                    p=[x[:3] for x in (a,b,c)]
                    for x,y in zip(p,p[1:]+p[:1]):
                        e=tuple(sorted((x,y)));edges[e]+=1;dirs[e]+=1 if x<y else -1
                self.assertEqual(len(edges),record['closed_edges'])
                self.assertTrue(all(x==2 for x in edges.values()))
                self.assertTrue(all(x==0 for x in dirs.values()))
        self.assertEqual([x['role'] for x in proof['textures']],['base','normal','orm'])
        for texture in proof['textures']:
            self.assertEqual(digest(DETAIL/texture['file']),texture['sha256'])
if __name__=='__main__':unittest.main()
