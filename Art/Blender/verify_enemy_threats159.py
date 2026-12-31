"""Independent validation of the shipped enemy resources (no Blender required)."""
import hashlib, json, struct
from collections import Counter, defaultdict
from pathlib import Path
from PIL import Image

root=Path(__file__).resolve().parents[2]
assets=root/'Assets/Resources/BlenderEnemies'
report=json.loads((root/'Art/Blender/enemy_threats159_report.json').read_text())
for name, limits, components in [('BellPriest',(.65,.8,.60),1),('Shatterling',(.54,.35,.455),6)]:
    result=[]
    for lod, budget in [('High',1800),('Low',650)]:
        key=name+lod
        raw=(assets/(key+'.bytes')).read_bytes()
        header,n,k=struct.unpack_from('<4sII',raw)
        assert header==b'UEM1' and 3<=n<=budget and 0<k<=budget*12 and k%3==0 and len(raw)==12+16*n+2*k
        data=[struct.unpack_from('<6h2H',raw,12+16*i) for i in range(n)]
        inds=struct.unpack_from('<'+'H'*k,raw,12+16*n)
        assert max(inds)<n and all(abs(v[i]/10000)<=limits[i] for v in data for i in range(3))
        assert all(.98<sum((x/32767)**2 for x in v[3:6])<1.02 for v in data)
        edges=Counter(); directions=Counter(); graph=defaultdict(set)
        for t in range(0,k,3):
            a,b,c=[data[i] for i in inds[t:t+3]]
            p,q,r=[v[:3] for v in (a,b,c)]
            u=[q[i]-p[i] for i in range(3)];v=[r[i]-p[i] for i in range(3)]
            cross=[u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]]
            assert any(cross)
            assert (b[6]-a[6])*(c[7]-a[7])-(b[7]-a[7])*(c[6]-a[6])!=0
            for x,y in [(p,q),(q,r),(r,p)]:
                edge=tuple(sorted((x,y)));edges[edge]+=1;directions[edge]+=1 if x<y else -1
                graph[x].add(y);graph[y].add(x)
        assert all(x==2 for x in edges.values()) and all(x==0 for x in directions.values())
        unseen=set(graph);count=0
        while unseen:
            count+=1;todo=[unseen.pop()]
            while todo:
                for other in graph[todo.pop()]&unseen:
                    unseen.remove(other);todo.append(other)
        assert count==components
        bounds=[min(v[i] for v in data) for i in range(3)]+[max(v[i] for v in data) for i in range(3)]
        assert report[key]['sha256']==hashlib.sha256(raw).hexdigest()
        assert report[key]['triangles']==k//3 and report[key]['vertices']==n
        result.append((n,k,bounds))
        print(f'{key}: {n} vertices {k//3} tris, {count} watertight components, UV/tangent inputs nondegenerate')
    assert result[1][0]<result[0][0] and result[1][1]<result[0][1] and result[0][2]==result[1][2]
    for suffix,size,mode,linear,normal in [('Plating.jpg',512,'RGB',False,False),('Normal.png',256,'RGB',True,True),('Packed.png',256,'RGBA',True,False)]:
        file=assets/(name+suffix)
        with Image.open(file) as im:
            assert im.mode==mode and im.size==(size,size)
            if mode=='RGBA':assert im.getextrema()[3][0]<im.getextrema()[3][1]
        meta=Path(str(file)+'.meta').read_text()
        assert 'enableMipMap: 1' in meta and f'sRGBTexture: {int(not linear)}' in meta and f'textureType: {int(normal)}' in meta
        if mode=='RGBA':assert 'alphaUsage: 1' in meta and 'alphaIsTransparency: 0' in meta
print('EMBER THREAT ART RESOURCE PASS')
