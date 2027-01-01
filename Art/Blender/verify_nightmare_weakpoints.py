"""Static visible-core clearance for all 15 modeled weak points; not a line-of-sight runtime test."""
import struct,pathlib
from mathutils import Vector
from mathutils.bvhtree import BVHTree
root=pathlib.Path(__file__).resolve().parents[2]/'Assets/Resources/NightmareArt'
weak={
'Squid':((.89,.08,0),.24),'OracleBoss':((0,.15,.88),.32),'VeilBoss':((0,.35,1.13),.30),
'Maw':((0,0,.91),.22),'RiftMoth':((0,.12,.4),.16),'BellPriest':((0,-.27,.36),.17),'Shatterling':((0,.12,.33),.17),
'AbyssKnight':((0,.21,-.58),.20),'Undertow':((0,0,.68),.22),'TideWarden':((0,0,.68),.22),'TideLord':((0,0,.68),.22),
'EchoStalker':((0,.04,.42),.07),'RuinHarbinger':((0,.12,.58),.08),'AbyssStitcher':((0,.12,.58),.11),'RiftFission':((0,.06,.55),.11)
}
for name,(p,r) in weak.items():
 data=(root/(name+'.bytes')).read_bytes();_,n,k=struct.unpack_from('<4sII',data)
 vs=[Vector(tuple(v[i]*.0001 for i in range(3))) for v in struct.iter_unpack('<6h2H',data[12:12+16*n])]
 idx=list(struct.unpack_from('<'+'H'*k,data,12+16*n));bvh=BVHTree.FromPolygons(vs,[idx[i:i+3] for i in range(0,k,3)],all_triangles=True)
 dist=bvh.find_nearest(Vector(p))[3]
 assert dist>=r+.02,(name,dist,r)
 print(f'{name}: gap={dist:.3f}, visible limit={r:.3f}, {dist-r:+.3f}',flush=True)

print('WEAK CORE CLEARANCE PASS',len(weak),'modeled cores')
