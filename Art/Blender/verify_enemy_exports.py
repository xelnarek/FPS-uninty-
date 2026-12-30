"""Offline UEM1 checks. No Unity licence needed. Python 3, stdlib only."""
import struct, math, json, pathlib, hashlib
root=pathlib.Path(__file__).resolve().parents[2]
assets=root/'Assets/Resources/BlenderEnemies'
report=json.loads((root/'Art/Blender/enemy_export_report.json').read_text())
for name,spec in report.items():
    data=(assets/(name+'.bytes')).read_bytes(); magic,n,m=struct.unpack_from('<4sII',data)
    assert magic==b'UEM1' and n==spec['vertices'] and m==spec['triangles']*3
    assert len(data)==12+16*n+2*m and n<=2500 and m%3==0
    values=[struct.unpack_from('<6h2H',data,12+i*16) for i in range(n)]
    pos=[tuple(x/10000 for x in v[:3]) for v in values]
    normals=[tuple(x/32767 for x in v[3:6]) for v in values]
    indices=struct.unpack_from('<'+'H'*m,data,12+16*n)
    assert max(indices)<n and min(indices)>=0
    assert all(.98<sum(k*k for k in norm)<1.02 for norm in normals)
    mins=[min(v[k] for v in pos) for k in range(3)]; maxs=[max(v[k] for v in pos) for k in range(3)]
    assert mins==spec['min'] and maxs==spec['max']
    non_degenerate=positive=0
    for a,b,c in zip(indices[::3],indices[1::3],indices[2::3]):
        assert a!=b and a!=c and b!=c
        u=[pos[b][k]-pos[a][k] for k in range(3)];v=[pos[c][k]-pos[a][k] for k in range(3)]
        cross=(u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0])
        if sum(x*x for x in cross)<1e-14:continue
        non_degenerate+=1
        normal=[normals[a][k]+normals[b][k]+normals[c][k] for k in range(3)]
        positive+=sum(cross[k]*normal[k] for k in range(3))>0
    assert non_degenerate>=m/3*.99
    assert positive>=non_degenerate*.97,(name,positive,non_degenerate)
    print(f'{name}: {n} vertices, {m//3} tri, {positive}/{non_degenerate} outward-facing, {hashlib.sha256(data).hexdigest()}')
print('BLENDER ENEMY EXPORT VALIDATION PASS')
