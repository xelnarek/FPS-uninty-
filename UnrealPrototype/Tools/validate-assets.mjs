import fs from 'node:fs';
import {readPng,unityPackedToOrm,unityPackedToFloorOrm} from './png-orm.mjs';
import path from 'node:path';
import crypto from 'node:crypto';
import assert from 'node:assert/strict';
import {fileURLToPath} from 'node:url';
import {verifyEnemySources,gothicThrallsRoot,gothicThrallsMeshes,gothicThrallsTextures,verifyGothicThralls} from './enemy-expansion.mjs';
const project=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..');
const root=path.join(project,'GeneratedImport');
const staged=process.argv.includes('--staged');
const unityRoot=path.resolve(process.argv[2]&&!staged?process.argv[2]:path.join(project,'..'));
const trusted=staged?new Map(JSON.parse(fs.readFileSync(path.join(project,'Docs/verified-export-manifest.json'))).map(x=>[x.name,x])):null;
const originalSource=(p)=>p.startsWith("UnrealPrototype/SourceAssets/")?path.join(project,p.slice("UnrealPrototype/".length)):path.join(unityRoot,p);
const report=JSON.parse(fs.readFileSync(path.join(root,'manifest.json')));
verifyEnemySources(originalSource);verifyGothicThralls(originalSource);

const cc0Dir=path.join(project,'SourceAssets/CC0Materials');
const cc0=JSON.parse(fs.readFileSync(path.join(cc0Dir,'provenance.json')));
assert.equal(cc0.length,6);
assert.equal(new Set(cc0.map(x=>x.runtime.filename)).size,6);
for(const item of cc0){
 assert.equal(item.license,'CC0 1.0');
 assert.equal(item.license_url,'https://polyhaven.com/license');
 assert.ok(['monastery_stone_floor','castle_wall_varriation'].includes(item.asset));
 assert.ok(item.source.startsWith('https://dl.polyhaven.org/file/ph-assets/Textures/'));
 assert.deepEqual([item.width,item.height],[2048,2048]);
 const runtime=item.runtime,bytes=fs.readFileSync(path.join(cc0Dir,runtime.filename));
 const sha=crypto.createHash('sha256').update(bytes).digest('hex');
 assert.equal(sha,runtime.sha256);assert.equal(bytes.length,runtime.bytes);
 if(item.role==='base'){assert.equal(item.sha256,sha);assert.equal(item.source_bit_depth,8);}
 else {
  assert.equal(item.source_bit_depth,16);const image=readPng(bytes);
  assert.deepEqual([image.width,image.height],[2048,2048]);assert.equal(image.colorChunks.length,0);
  assert.equal(image.channels,item.role==='normal'?3:4);
 }
}
for(const [mesh,asset] of [['SM_AbyssFloor','monastery_stone_floor'],['SM_AbyssFoundation','castle_wall_varriation'],['SM_AbyssArches','castle_wall_varriation']]){
 const images=report.find(x=>x.name===mesh).images;
 assert.deepEqual(images.map(x=>x.role),['base','normal','orm']);
 for(const [role,sourceRole] of [['base','base'],['normal','normal'],['orm','arm']]){
  const item=cc0.find(x=>x.asset===asset&&x.role===sourceRole);
  const binding=images.find(x=>x.role===role);
  assert.equal(binding.source,'UnrealPrototype/SourceAssets/CC0Materials/'+item.runtime.filename);
  assert.equal(binding.sourceSha,item.runtime.sha256);
 }
}
console.log('EMBER CC0 SOURCE PASS: six provenance-bound 2048x2048 runtime textures, 3 unchanged source geometry bindings');

const expected={SM_Joanna:[38682,12894],SM_Kluska:[21792,7264],SM_DarkCrossbow:[7276,12140],SM_AbyssFloor:[129,128],SM_AbyssFoundation:[9216,3072],SM_AbyssRimInlay:[13824,4608],SM_AbyssArches:[37728,12576],SM_HangingCenser:[6923,11288],SM_CrimsonBanner:[3605,6112],SM_RivenColumn:[2824,2576],SM_Knight:[8632,12344],SM_Maw:[6827,10856],SM_Oracle:[8330,13840],SM_BellPriest:[7580,12884],SM_Shatterling:[4605,7400],SM_Orb:[9385,15680],SM_Lance:[7643,12744],SM_Star:[8991,15000],SM_CinderGolem:[6366,9316],SM_AshWisp:[9056,14034],SM_OrbBolt:[2773,3476],SM_LanceBolt:[1096,1328],SM_StarBolt:[2361,2876],SM_EmberCenser:[8537,13496],SM_VoidGrimoire:[6270,8800],SM_CentipedeHead:[3408,5392],SM_CentipedeSegment:[1505,2384],SM_NightmareColossus:[14793,23976],SM_BoneBreaker:[7361,11756],SM_WhisperMother:[8111,13116],SM_GraveReaper:[5532,8736]};
assert.equal(report.length,Object.keys(expected).length);
let vcount=0,tcount=0,texcount=0,ormpixels=0,exactPixels=0,derivedFloorPixels=0; const seenNames=new Set();
for(const item of report){
 assert.ok(expected[item.name]);assert.ok(!seenNames.has(item.name));seenNames.add(item.name);
 assert.equal(item.file,item.name+"/"+item.name+".gltf");
 if(staged){const known=trusted.get(item.name);assert.ok(known);assert.equal(item.sourceSha,known.sourceSha);assert.equal(item.bufferSha,known.bufferSha);assert.deepEqual(item.images,known.images);assert.deepEqual([item.vertices,item.triangles],[known.vertices,known.triangles]);}
 assert.deepEqual([item.vertices,item.triangles],expected[item.name]);
 assert.equal(item.degenerate,0);
 const expansion=gothicThrallsMeshes.find(x=>x.name===item.name);
 if(expansion){
  assert.equal(item.sourceSha,expansion.sha256);
  assert.equal(item.degenerateRemoved,expansion.degenerateRemoved);
  assert.deepEqual([item.vertices,item.triangles],[expansion.vertices,expansion.triangles]);
  assert.deepEqual(item.images.map(x=>x.role),gothicThrallsTextures.map(x=>x.role));
  for(const entry of item.images){
   const source=gothicThrallsTextures.find(x=>x.role===entry.role);
   assert.equal(entry.source,gothicThrallsRoot+source.file);assert.equal(entry.sourceSha,source.sha256);
  }
 }
 if(['SM_Joanna','SM_Kluska'].includes(item.name)){
   const original=originalSource('UnrealPrototype/SourceAssets/DarkHouse/'+item.name.slice(3)+'.bytes');
   assert.equal(crypto.createHash('sha256').update(fs.readFileSync(original)).digest('hex'),item.sourceSha);
   assert.deepEqual(item.images.map(image=>image.role),['base','normal']);
 }
 const file=path.join(root,item.file),g=JSON.parse(fs.readFileSync(file));
 assert.equal(g.buffers.length,1);assert.equal(g.buffers[0].uri,item.name+".bin");
 const dir=path.dirname(file),bin=fs.readFileSync(path.join(dir,g.buffers[0].uri));
 assert.equal(bin.length,g.buffers[0].byteLength);assert.equal(crypto.createHash('sha256').update(bin).digest('hex'),item.bufferSha);
 for(const view of g.bufferViews){assert.equal(view.byteOffset%4,0);assert.ok(view.byteOffset+view.byteLength<=bin.length);}
 const prim=g.meshes[0].primitives[0], read=(index,components)=>{
  const a=g.accessors[index],v=g.bufferViews[a.bufferView],offset=v.byteOffset+(a.byteOffset||0);
  return Array.from({length:a.count*components},(_,i)=>a.componentType===5123?bin.readUInt16LE(offset+i*2):bin.readFloatLE(offset+i*4));
 };
 const points=read(prim.attributes.POSITION,3),normals=read(prim.attributes.NORMAL,3),indices=read(prim.indices,1),uv=read(prim.attributes.TEXCOORD_0,2);
 if(item.name==='SM_AbyssFloor'){const span=axis=>{const values=uv.filter((_,k)=>k%2===axis);return Math.max(...values)-Math.min(...values)};assert.ok(Math.abs(span(0)-19.44)<1e-4&&Math.abs(span(1)-19.44)<1e-4,'Floor tile density');}
 assert.equal(uv.length,item.vertices*2);assert.equal(indices.length,item.triangles*3);assert.ok([...points,...normals,...uv].every(Number.isFinite));
 assert.ok(indices.every(i=>i<item.vertices));assert.ok(g.images?.every(i=>fs.existsSync(path.join(dir,i.uri)))??true);
 for(const entry of item.images){
  assert.equal(path.basename(entry.filename),entry.filename);
  const payload=fs.readFileSync(path.join(dir,entry.filename)),original=!staged||entry.source.startsWith("UnrealPrototype/SourceAssets/")?fs.readFileSync(originalSource(entry.source)):null;
  const sha=b=>crypto.createHash('sha256').update(b).digest('hex');
  assert.equal(sha(payload),entry.sha);if(original)assert.equal(sha(original),entry.sourceSha);
  assert.ok(g.images.some(img=>img.uri===entry.filename));
  const mat=g.materials[0],texUri=index=>g.images[g.textures[index].source].uri;
  if(entry.role==='base'){
   if(original)assert.deepEqual(payload,original);
   assert.equal(texUri(mat.pbrMetallicRoughness.baseColorTexture.index),entry.filename);
  }else if(entry.role==='normal'){
   if(original)assert.deepEqual(payload,original);
   assert.equal(texUri(mat.normalTexture.index),entry.filename);
  }else if(entry.role==='emission'){
   assert.ok(['SM_Maw','SM_Oracle','SM_EmberCenser','SM_VoidGrimoire'].includes(item.name));assert.ok(original&&payload.equals(original));
   assert.equal(texUri(mat.emissiveTexture.index),entry.filename);assert.equal(mat.emissiveTexture.texCoord,0);assert.deepEqual(mat.emissiveFactor,[.85,.85,.85]);
   const pixels=readPng(payload),relic=['SM_EmberCenser','SM_VoidGrimoire'].includes(item.name),size=relic?1024:512;assert.equal(pixels.width,size);assert.equal(pixels.height,size);assert.equal(pixels.channels,3);
   let glow=0;for(let i=0;i<pixels.pixels.length;i+=3)if(Math.max(...pixels.pixels.subarray(i,i+3))>24)glow++;
   assert.ok(glow>100&&glow<pixels.width*pixels.height*(relic?.1:.30),'Emission confined to small organ atlas region');
  }else if(entry.role==='ao'){
   assert.fail('Unexpected standalone AO binding; all current packed focus roles use ORM');
  }else if(entry.role==='orm'){
   const floor=item.name==='SM_AbyssFloor';
   const src=original?readPng(original):null,dst=readPng(payload);
   assert.equal(dst.channels,3);if(src)assert.equal(src.channels,4);
   if(src)assert.deepEqual([dst.width,dst.height],[src.width,src.height]);
   assert.deepEqual([dst.width,dst.height],[entry.width,entry.height]);
   assert.equal(dst.colorChunks.length,0);if(src)assert.equal(src.colorChunks.length,0);
   if(original)assert.deepEqual(payload,floor?unityPackedToFloorOrm(original):unityPackedToOrm(original),'deterministic encoding');
   ormpixels+=dst.width*dst.height;
   if(src)for(let i=0,j=0;i<src.pixels.length;i+=4,j+=3){
    assert.equal(dst.pixels[j],src.pixels[i+1]);
    const raw=255-src.pixels[i+3];assert.equal(dst.pixels[j+1],floor?140+Math.round(115*raw/255):raw);if(floor)derivedFloorPixels++;
    assert.equal(dst.pixels[j+2],src.pixels[i]);
    exactPixels++;
   }
   const mr=mat.pbrMetallicRoughness;
   assert.equal(mr.metallicFactor,1);assert.equal(mr.roughnessFactor,1);
   if(floor){assert.deepEqual(mr.baseColorFactor,[.78,.74,.68,1]);assert.ok(dst.pixels.every((x,k)=>k%3!==1||x>=140));assert.equal(entry.channels,'R=AO,G=140+round(115*(255-smoothness)/255),B=metal');}
   assert.equal(texUri(mr.metallicRoughnessTexture.index),entry.filename);
   assert.equal(mat.occlusionTexture.index,mr.metallicRoughnessTexture.index);
   assert.equal(mat.occlusionTexture.strength,.7);assert.equal(mat.normalTexture.scale,.65);
   assert.equal(mat.occlusionTexture.texCoord,0);assert.equal(mr.metallicRoughnessTexture.texCoord,0);
   assert.equal(mat.alphaMode??'OPAQUE','OPAQUE');
  }
  texcount++;
 }
 if(['SM_AbyssFloor','SM_AbyssFoundation','SM_AbyssRimInlay','SM_AbyssArches','SM_HangingCenser','SM_CrimsonBanner','SM_Orb','SM_Star','SM_Lance','SM_OrbBolt','SM_LanceBolt','SM_StarBolt','SM_Knight','SM_BellPriest','SM_Shatterling'].includes(item.name))assert.deepEqual(item.images.map(x=>x.role),['base','normal','orm']);
 for(let i=0;i<indices.length;i+=3){const [a,b,c]=indices.slice(i,i+3).map(x=>x*3);
 const u=[0,1,2].map(k=>points[b+k]-points[a+k]),v=[0,1,2].map(k=>points[c+k]-points[a+k]);
 const cross=[u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]];
 assert.ok(Math.hypot(...cross)>1e-10);
 assert.ok(cross.reduce((t,x,k)=>t+x*(normals[a+k]+normals[b+k]+normals[c+k]),0)>=-1e-7,'Face normal winding');
 }
 if(['SM_DarkCrossbow','SM_AbyssFoundation','SM_AbyssRimInlay','SM_AbyssArches','SM_HangingCenser','SM_CrimsonBanner','SM_Orb','SM_Star','SM_Lance','SM_OrbBolt','SM_LanceBolt','SM_StarBolt','SM_Knight','SM_BellPriest','SM_Shatterling','SM_Maw','SM_Oracle','SM_EmberCenser','SM_VoidGrimoire','SM_CentipedeHead','SM_CentipedeSegment','SM_NightmareColossus','SM_BoneBreaker','SM_WhisperMother','SM_GraveReaper'].includes(item.name)){
   const edges=new Map();let signedVolume=0;
   const p=i=>points.slice(i*3,i*3+3),weld=i=>p(i).map(x=>Math.round(x*1e5)).join(',');
   for(let i=0;i<indices.length;i+=3){
     const is=indices.slice(i,i+3),[a,b,c]=is.map(p);
     const [aUV,bUV,cUV]=is.map(j=>uv.slice(j*2,j*2+2));
     assert.ok(Math.abs((bUV[0]-aUV[0])*(cUV[1]-aUV[1])-(bUV[1]-aUV[1])*(cUV[0]-aUV[0]))>1e-8,'Nondegenerate UVs');
     signedVolume+=(a[0]*(b[1]*c[2]-b[2]*c[1])-a[1]*(b[0]*c[2]-b[2]*c[0])+a[2]*(b[0]*c[1]-b[1]*c[0]))/6;
     for(let j=0;j<3;j++){const x=weld(is[j]),y=weld(is[(j+1)%3]),key=[x,y].sort().join('|');const [n,d]=edges.get(key)??[0,0];edges.set(key,[n+1,d+(x<y?1:-1)]);}
   }
   assert.ok(signedVolume>0,'Outward normals');assert.ok([...edges.values()].every(([n,d])=>n===2&&d===0),'Closed watertight topology after seam welding');

   if(['SM_CentipedeHead','SM_CentipedeSegment','SM_NightmareColossus'].includes(item.name)){
     const name=item.name.slice(3),dir=path.join(project,'SourceAssets/SegmentedNightmares'),proof=JSON.parse(fs.readFileSync(path.join(dir,'report.json')))[name];
     const sourceHashes={"CentipedeHead": "1e7c17cc0f418dee887ca2048dd765100b0ce4f4b4b36131d62e3bef149de789", "CentipedeSegment": "f4ee36e37bb22b428110556180d2e5d523ff9235ba8b4ea6f1ad12c1d703932b", "NightmareColossus": "a3d72278deecf8e04b358a510c898c5058b019b9f307a7ada84a06aac8c76a01"};
     const signedBounds={CentipedeHead:[[-.4,.4],[-.32,.32],[-.4,.4]],CentipedeSegment:[[-.35,.35],[-.26,.26],[-.38,.38]],NightmareColossus:[[-.94,.94],[0,4],[-.94,.94]]};
     const radii={CentipedeHead:.52,CentipedeSegment:.46,NightmareColossus:1.0},counts={CentipedeHead:21,CentipedeSegment:9,NightmareColossus:71};
     assert.equal(crypto.createHash('sha256').update(fs.readFileSync(path.join(dir,name+'.bytes'))).digest('hex'),sourceHashes[name]);
     assert.equal(item.sourceSha,sourceHashes[name]);assert.equal(proof.sha256,item.sourceSha);
     assert.deepEqual([proof.vertices,proof.triangles],[item.vertices,item.triangles]);assert.equal(edges.size,proof.closed_edges);
     assert.ok(item.bounds.every((axis,i)=>axis.every((k,j)=>Math.abs(k-signedBounds[name][i][j])<1e-6)));
     let maxRadius=0;for(let i=0;i<points.length;i+=3)maxRadius=Math.max(maxRadius,Math.hypot(points[i],points[i+2]));
     assert.ok(maxRadius<=radii[name]&&Math.abs(maxRadius-proof.horizontalRadiusM)<1e-6);
     const graph=new Map();for(const k of edges.keys()){const [a,b]=k.split('|');if(!graph.has(a))graph.set(a,new Set());if(!graph.has(b))graph.set(b,new Set());graph.get(a).add(b);graph.get(b).add(a);}
     let components=0;const seen=new Set();for(const p of graph.keys())if(!seen.has(p)){components++;const todo=[p];seen.add(p);while(todo.length)for(const other of graph.get(todo.pop()))if(!seen.has(other)){seen.add(other);todo.push(other);}}
     assert.equal(components,counts[name]);assert.equal(components,proof.components);
     assert.deepEqual(item.images.map(x=>x.role),['base','normal','orm']);
     assert.ok(item.triangles<=({CentipedeHead:12000,CentipedeSegment:5000,NightmareColossus:24000})[name]);
     const textureHashes={"base": "b02e7065efb9c7c2ef17105827aaa5d6d6083f62f50ec48651e538c0d390f6ee", "normal": "1a207ba125ec7a882a6db845213481abb4c42ce702bc93d8044f6d15267247d2", "orm": "c87086df21aae6cfb08bbe83581bea9d89a7b8da5103dfdbde6c692e6ed31e21"};
     const textureFiles={base:'NightmareAlbedo.jpg',normal:'NightmareNormal.png',orm:'NightmarePacked.png'};
     for(const image of item.images){
       assert.equal(image.source,'UnrealPrototype/SourceAssets/SegmentedNightmares/'+textureFiles[image.role]);
       assert.equal(image.sourceSha,textureHashes[image.role]);
       const payload=fs.readFileSync(path.join(root,item.name,image.filename));
       if(image.role==='base'){
         // JPEG dimensions are not carried in the existing manifest schema.
         assert.equal(payload.readUInt16BE(0),0xffd8);
         let off=2,found=false;
         while(off+4<payload.length){
           assert.equal(payload[off++],0xff);
           while(payload[off]===0xff)off++;
           const marker=payload[off++],length=payload.readUInt16BE(off);
           assert.ok(length>=2&&off+length<=payload.length);
           if(marker===0xc0||marker===0xc1||marker===0xc2){
             assert.equal(payload.readUInt16BE(off+3),2048);
             assert.equal(payload.readUInt16BE(off+5),2048);found=true;break;
           }
           assert.notEqual(marker,0xda,'JPEG dimensions before compressed data');off+=length;
         }
         assert.ok(found,'JPEG SOF present');
       }else{
         const png=readPng(payload);assert.equal(png.width,1024);assert.equal(png.height,1024);
       }
     }
   }
   if(['SM_BoneBreaker','SM_WhisperMother','SM_GraveReaper'].includes(item.name)){
     const name=item.name.slice(3),dir=path.join(project,'SourceAssets/NightmareTrinity'),proof=JSON.parse(fs.readFileSync(path.join(dir,'report.json')))[name];
     const sourceHashes={"BoneBreaker": "701e7c034db041ec13f8082fc8fb22a179140c5e02a75295d8c366367f651b90", "WhisperMother": "d5084ad77484ba4fcf310bde8e785ce22a0445bb8ba3fb403744681426b78dfc", "GraveReaper": "3735adc1a1682b777b2394f523d484214bad464859a0278b01b6cc705052a0c2"};
     const signedBounds={BoneBreaker:[[-.8,.8],[-1.1,1.1],[-.8,.8]],WhisperMother:[[-.68,.68],[-1.05,1.05],[-.6,.6]],GraveReaper:[[-.62,.62],[-.42,.42],[-.73,.73]]};
     const radii={BoneBreaker:.90,WhisperMother:.78,GraveReaper:.80},counts={BoneBreaker:40,WhisperMother:41,GraveReaper:34};
     assert.equal(crypto.createHash('sha256').update(fs.readFileSync(path.join(dir,name+'.bytes'))).digest('hex'),sourceHashes[name]);
     assert.equal(item.sourceSha,sourceHashes[name]);assert.equal(proof.sha256,item.sourceSha);
     assert.deepEqual([proof.vertices,proof.triangles],[item.vertices,item.triangles]);assert.equal(edges.size,proof.closed_edges);
     assert.ok(item.bounds.every((axis,i)=>axis.every((k,j)=>Math.abs(k-signedBounds[name][i][j])<1e-6)));
     let maxRadius=0;for(let i=0;i<points.length;i+=3)maxRadius=Math.max(maxRadius,Math.hypot(points[i],points[i+2]));
     assert.ok(maxRadius<=radii[name]&&Math.abs(maxRadius-proof.horizontalRadiusM)<1e-6);
     const graph=new Map();for(const k of edges.keys()){const [a,b]=k.split('|');if(!graph.has(a))graph.set(a,new Set());if(!graph.has(b))graph.set(b,new Set());graph.get(a).add(b);graph.get(b).add(a);}
     let components=0;const seen=new Set();for(const p of graph.keys())if(!seen.has(p)){components++;const todo=[p];seen.add(p);while(todo.length)for(const other of graph.get(todo.pop()))if(!seen.has(other)){seen.add(other);todo.push(other);}}
     // Both welded vertex connectivity and closed triangle-edge shells must match the authored components.
     assert.equal(components,counts[name]);assert.equal(components,proof.components);
     const edgeOwners=new Map();
     for(let i=0;i<indices.length;i+=3){
       const face=indices.slice(i,i+3).map(weld);
       for(let j=0;j<3;j++){
         const key=[face[j],face[(j+1)%3]].sort().join('|');
         const owners=edgeOwners.get(key)??[];owners.push(i/3);edgeOwners.set(key,owners);
       }
     }
     assert.equal(edgeOwners.size,edges.size);
     const neighbors=Array.from({length:indices.length/3},()=>[]);
     for(const owners of edgeOwners.values()){
       assert.equal(owners.length,2);const [a,b]=owners;
       neighbors[a].push(b);neighbors[b].push(a);
     }
     const seenFaces=new Set();let shells=0;
     for(let i=0;i<neighbors.length;i++)if(!seenFaces.has(i)){
       shells++;seenFaces.add(i);const todo=[i];
       while(todo.length)for(const neighbor of neighbors[todo.pop()])if(!seenFaces.has(neighbor)){
         seenFaces.add(neighbor);todo.push(neighbor);
       }
     }
     assert.equal(seenFaces.size,item.triangles);
     assert.equal(shells,counts[name]);assert.equal(shells,proof.components);
     const target={BoneBreaker:[-80,0,25],WhisperMother:[55,0,20],GraveReaper:[65,0,-8]}[name];
     // Source atlas amber lane v>5/6 becomes glTF v<1/6 after export reflection.
     const lo=[Infinity,Infinity,Infinity],hi=[-Infinity,-Infinity,-Infinity];let amberCount=0;
     for(let i=0;i<points.length/3;i++)if(uv[i*2+1]<1/6){
       const marker=[-points[i*3+2]*100,points[i*3]*100,points[i*3+1]*100];amberCount++;
       for(let j=0;j<3;j++){lo[j]=Math.min(lo[j],marker[j]);hi[j]=Math.max(hi[j],marker[j]);}
     }
     assert.ok(amberCount>8);
     const marker=lo.map((x,j)=>(x+hi[j])/2);
     assert.ok(marker.every((x,j)=>Math.abs(x-proof.markerUEcm[j])<.001),'Actual amber geometry matches source proof');
     assert.ok(Math.hypot(...marker.map((x,j)=>x-target[j]))<4,'Physical weak point within 4cm of contracted query center');
     assert.deepEqual(item.images.map(x=>x.role),['base','normal','orm']);
     assert.ok(item.triangles<=({BoneBreaker:12000,WhisperMother:15000,GraveReaper:12000})[name]);
     const textureHashes={"base": "63a4c4554395bea1e0d3482af9282f0cb91c820e87d787f844f6fb6239bbed25", "normal": "6595047a7f6738dc555741e39ecc4e8e5e2e013d8908e3cbf76562dfe50932d6", "orm": "ac9e4956cb347d98be7840dcbc1ba8af1ab1d429a1d7a2f4e2c4262bb1f84af3"};
     const textureFiles={base:'TrinityAlbedo.jpg',normal:'TrinityNormal.png',orm:'TrinityPacked.png'};
     for(const image of item.images){
       assert.equal(image.source,'UnrealPrototype/SourceAssets/NightmareTrinity/'+textureFiles[image.role]);
       assert.equal(image.sourceSha,textureHashes[image.role]);
       const payload=fs.readFileSync(path.join(root,item.name,image.filename));
       if(image.role==='base'){
         // JPEG dimensions are not carried in the existing manifest schema.
         assert.equal(payload.readUInt16BE(0),0xffd8);
         let off=2,found=false;
         while(off+4<payload.length){
           assert.equal(payload[off++],0xff);
           while(payload[off]===0xff)off++;
           const marker=payload[off++],length=payload.readUInt16BE(off);
           assert.ok(length>=2&&off+length<=payload.length);
           if(marker===0xc0||marker===0xc1||marker===0xc2){
             assert.equal(payload.readUInt16BE(off+3),2048);
             assert.equal(payload.readUInt16BE(off+5),2048);found=true;break;
           }
           assert.notEqual(marker,0xda,'JPEG dimensions before compressed data');off+=length;
         }
         assert.ok(found,'JPEG SOF present');
       }else{
         const png=readPng(payload);assert.equal(png.width,1024);assert.equal(png.height,1024);
       }
     }
   }
   if(['SM_EmberCenser','SM_VoidGrimoire'].includes(item.name)){
     const name=item.name.slice(3),dir=path.join(project,'SourceAssets/ExpandedFocus'),proof=JSON.parse(fs.readFileSync(path.join(dir,'report.json')))[name];
     const sourceHashes={EmberCenser:'f7b15dc0339d39ae0a0c5261437b64977b43877a166b378bde296a983fa0be92',VoidGrimoire:'293a95a39fa58b0e4e9d6cc0aae14cac279a581af0d7f397efb0e082c5ba40cf'};
     assert.equal(crypto.createHash('sha256').update(fs.readFileSync(path.join(dir,name+'.bytes'))).digest('hex'),sourceHashes[name]);
     assert.equal(item.sourceSha,sourceHashes[name]);assert.equal(proof.sha256,item.sourceSha);
     assert.deepEqual([proof.vertices,proof.triangles],[item.vertices,item.triangles]);assert.equal(edges.size,proof.closed_edges);
     const bounds=proof.unityBounds.map((axis,i)=>i===2?[-axis[1],-axis[0]]:axis);
     assert.ok(item.bounds.every((axis,i)=>axis.every((k,j)=>Math.abs(k-bounds[i][j])<1e-6)));
     const graph=new Map();for(const k of edges.keys()){const [a,b]=k.split('|');if(!graph.has(a))graph.set(a,new Set());if(!graph.has(b))graph.set(b,new Set());graph.get(a).add(b);graph.get(b).add(a);}
     let components=0;const seen=new Set();for(const p of graph.keys())if(!seen.has(p)){components++;const todo=[p];seen.add(p);while(todo.length)for(const other of graph.get(todo.pop()))if(!seen.has(other)){seen.add(other);todo.push(other);}}
     assert.equal(components,name==='EmberCenser'?50:69);assert.equal(proof.components,components);
     assert.deepEqual(item.images.map(x=>x.role),['base','normal','orm','emission']);
     assert.equal(item.images.find(x=>x.role==='orm').width,1024);assert.equal(item.images.find(x=>x.role==='orm').height,1024);
     for(const [role,file] of [['base','FocusExpandedAlbedo.jpg'],['normal','FocusExpandedNormal.png'],['orm','FocusExpandedPacked.png'],['emission','FocusExpandedEmission.png']]){
       const digest=crypto.createHash('sha256').update(fs.readFileSync(path.join(dir,file))).digest('hex');
       assert.equal(item.images.find(x=>x.role===role).sourceSha,digest);
     }
   }
   if(['SM_Orb','SM_Star'].includes(item.name)){
     const name=item.name.slice(3),dir=path.join(project,'SourceAssets/FocusRelics'),proof=JSON.parse(fs.readFileSync(path.join(dir,'report.json')))[name];
     const bounds={Orb:[[-.99,.99],[-.7826,.7826],[-.99,.99]],Star:[[-1.04,1.04],[-.09,.228],[-.9007,.9007]]}[name];
     assert.ok(item.bounds.every((axis,i)=>axis.every((k,j)=>Math.abs(k-bounds[i][j])<1e-6)),'Preserved FPP pivot and prior extents');
     const expectedHash={Orb:'7088e2d0a23a3d6d51f2724cdf1401f568f6398b04d2a20338a6388b4742119c',Star:'48bf6345bcbd04a760af33b40d9d5713b4ae244455d5aee3b9ca55c58ebc3944'}[name];
     const hash=bytes=>crypto.createHash('sha256').update(bytes).digest('hex');
     assert.equal(hash(fs.readFileSync(path.join(dir,name+'.bytes'))),expectedHash);assert.equal(item.sourceSha,expectedHash);assert.equal(proof.sha256,expectedHash);
     assert.deepEqual([proof.vertices,proof.triangles],[item.vertices,item.triangles]);
     const graph=new Map();for(const k of edges.keys()){const [a,b]=k.split('|');if(!graph.has(a))graph.set(a,new Set());if(!graph.has(b))graph.set(b,new Set());graph.get(a).add(b);graph.get(b).add(a);}
     let components=0;const seen=new Set();for(const p of graph.keys())if(!seen.has(p)){components++;const todo=[p];seen.add(p);while(todo.length)for(const other of graph.get(todo.pop()))if(!seen.has(other)){seen.add(other);todo.push(other);}}
     assert.equal(components,33);assert.equal(proof.components,33);assert.equal(edges.size,proof.closed_edges);
     const hashes={RelicAlbedo:'a149dd8097f13f691a89ab41b8c3a46ade2b1d255075da3f4c2ae5f1b9c8e2ca',RelicNormal:'92877e0725401d043bb63e3af3e07948a5e0c67fc4653d8a83fb5ba1a07c5140',RelicPacked:'d5f0294b667fa1f11e7ca58e698d8ebe7d1c955819b41cfbefbb523a3dc2dc46'};
     for(const [role,file] of [['base','RelicAlbedo.jpg'],['normal','RelicNormal.png'],['orm','RelicPacked.png']]){
       const digest=hash(fs.readFileSync(path.join(dir,file)));
       assert.equal(digest,hashes[file.split('.')[0]]);
       assert.equal(item.images.find(x=>x.role===role).sourceSha,digest);
     }
     assert.deepEqual([item.images.find(x=>x.role==='orm').width,item.images.find(x=>x.role==='orm').height],[1024,1024]);
   }
   if(['SM_DarkCrossbow','SM_Lance'].includes(item.name)){
     const name=item.name.slice(3),dir=path.join(project,'SourceAssets/LastFocus'),proof=JSON.parse(fs.readFileSync(path.join(dir,'report.json')))[name];
     const bounds={Lance:[[-.38,.38],[-.26,.26],[-2.1,.0975]],DarkCrossbow:[[-.5198,.5198],[-.1877,.1516],[-.2502,.75]]}[name];
     assert.ok(item.bounds.every((axis,i)=>axis.every((k,j)=>Math.abs(k-bounds[i][j])<1e-6)),'Preserved signed FPP pivot and prior extents');
     const expectedHash={Lance:'860e0edbfc43f4cae6d316c8be16bd3e7c77e1c4ddf0ec792144f17cd5cdad28',DarkCrossbow:'d7900462fd82f36a7a30eb36dff1593c42f8b2df17dd8a4d7f63373500914653'}[name];
     const hash=bytes=>crypto.createHash('sha256').update(bytes).digest('hex');
     assert.equal(hash(fs.readFileSync(path.join(dir,name+'.bytes'))),expectedHash);assert.equal(item.sourceSha,expectedHash);assert.equal(proof.sha256,expectedHash);
     assert.deepEqual([proof.vertices,proof.triangles],[item.vertices,item.triangles]);
     const graph=new Map();for(const k of edges.keys()){const [a,b]=k.split('|');if(!graph.has(a))graph.set(a,new Set());if(!graph.has(b))graph.set(b,new Set());graph.get(a).add(b);graph.get(b).add(a);}
     let components=0;const seen=new Set();for(const p of graph.keys())if(!seen.has(p)){components++;const todo=[p];seen.add(p);while(todo.length)for(const other of graph.get(todo.pop()))if(!seen.has(other)){seen.add(other);todo.push(other);}}
     assert.equal(components,name==='Lance'?27:25);assert.equal(proof.components,components);assert.equal(edges.size,proof.closed_edges);
     const expectedMaps=[['base','LastFocus/LastFocusAlbedo.jpg','c9abfff60844f78b6d0fc4790cee108be7f91687a4ccadc4f91b58f5be25e460'],['normal','FocusRelics/RelicNormal.png','92877e0725401d043bb63e3af3e07948a5e0c67fc4653d8a83fb5ba1a07c5140']];
     if(name==='Lance')expectedMaps.push(['orm','FocusRelics/RelicPacked.png','d5f0294b667fa1f11e7ca58e698d8ebe7d1c955819b41cfbefbb523a3dc2dc46']);
     for(const [role,file,sha] of expectedMaps){
       const rel='UnrealPrototype/SourceAssets/'+file;assert.equal(hash(fs.readFileSync(originalSource(rel))),sha);
       const binding=item.images.find(x=>x.role===role);assert.equal(binding.source,rel);assert.equal(binding.sourceSha,sha);
     }
     if(name==='Lance')assert.deepEqual([item.images.find(x=>x.role==='orm').width,item.images.find(x=>x.role==='orm').height],[1024,1024]);
     else {assert.equal(g.materials[0].pbrMetallicRoughness.metallicFactor,.46);assert.equal(g.materials[0].pbrMetallicRoughness.roughnessFactor,.41);}
   }
   if(['SM_OrbBolt','SM_LanceBolt','SM_StarBolt'].includes(item.name)){
     const key=item.name.slice(3),dir=path.join(project,'SourceAssets/MagicBolts'),proof=JSON.parse(fs.readFileSync(path.join(dir,'provenance.json')));
     assert.equal(proof.sourceCommit,'7cf19c76d011e1fcb28f4bc75557fac40769cdf5');
     assert.equal(proof.meshes.length,3);assert.equal(proof.textures.length,3);
     const record=proof.meshes.find(x=>x.name===item.name),expectedHash={
       OrbBolt:'e6ff9c89a5ce5eb290e89029ed87e905599b853ec950158432750a192514fb70',
       LanceBolt:'ba9c4a3713a533ef33d3d2049c74855b06eaa127e47bee62bfd59e2f986f7351',
       StarBolt:'7f98fd9dbb32230133981ae14e2887a78744a21e6604d217cd1221445485afcc'};
     const hash=bytes=>crypto.createHash('sha256').update(bytes).digest('hex');
     const original=fs.readFileSync(path.join(dir,'Originals',key+'.bytes'));
     assert.equal(hash(original),record.original.sha256);
     const gitBlob=bytes=>crypto.createHash('sha1').update('blob '+bytes.length+'\0').update(bytes).digest('hex');
     assert.equal(gitBlob(original),record.original.git_blob);
     assert.equal(hash(fs.readFileSync(path.join(dir,key+'.bytes'))),expectedHash[key]);assert.equal(item.sourceSha,expectedHash[key]);assert.equal(record.derived.sha256,expectedHash[key]);
     assert.equal(record.derived.removedDegenerate,{OrbBolt:96,LanceBolt:36,StarBolt:128}[key]);
     assert.equal(item.images.find(x=>x.role==='orm').width,512);
     assert.deepEqual(item.images.map(x=>x.role),['base','normal','orm']);
     for(const tex of proof.textures){
       const raw=fs.readFileSync(path.join(dir,'Originals',path.basename(tex.original.path)));
       assert.equal(hash(raw),tex.original.sha256);assert.equal(gitBlob(raw),tex.original.git_blob);
       const ready=fs.readFileSync(path.join(dir,tex.derived.file));
       assert.equal(hash(ready),tex.derived.sha256);
       const binding=item.images.find(i=>i.source.endsWith('/'+tex.derived.file));
       assert.equal(binding.sourceSha,tex.derived.sha256);
     }
     const graph=new Map();for(const k of edges.keys()){const [a,b]=k.split('|');if(!graph.has(a))graph.set(a,new Set());if(!graph.has(b))graph.set(b,new Set());graph.get(a).add(b);graph.get(b).add(a);}
     let components=0;const seen=new Set();for(const p of graph.keys())if(!seen.has(p)){components++;const todo=[p];seen.add(p);while(todo.length)for(const other of graph.get(todo.pop()))if(!seen.has(other)){seen.add(other);todo.push(other);}}
     assert.equal(components,{OrbBolt:9,LanceBolt:6,StarBolt:12}[key]);assert.equal(edges.size,{OrbBolt:5214,LanceBolt:1992,StarBolt:4314}[key]);
   }
   if(['SM_HangingCenser','SM_CrimsonBanner'].includes(item.name)){
     const key=item.name.slice(3),source=fs.readFileSync(originalSource('UnrealPrototype/SourceAssets/GothicDecor/'+key+'.bytes'));
     const expectedHash={HangingCenser:'1077e0bf290bf08ab44188c81198785d31d43c5b34e07653f2193a1aefd97f4e',CrimsonBanner:'cc87dc997a7debb2ff605f765d983cf7b703aa43f535c014e637b0f2ce1534fe'};
     assert.equal(crypto.createHash('sha256').update(source).digest('hex'),expectedHash[key]);assert.equal(item.sourceSha,expectedHash[key]);
     assert.equal(item.images.find(x=>x.role==='orm').width,512);
     assert.deepEqual(item.images.map(x=>x.role),['base','normal','orm']);
     const graph=new Map();for(const k of edges.keys()){const [a,b]=k.split('|');if(!graph.has(a))graph.set(a,new Set());if(!graph.has(b))graph.set(b,new Set());graph.get(a).add(b);graph.get(b).add(a);}
     let components=0;const seen=new Set();for(const p of graph.keys())if(!seen.has(p)){components++;const todo=[p];seen.add(p);while(todo.length)for(const other of graph.get(todo.pop()))if(!seen.has(other)){seen.add(other);todo.push(other);}}
     assert.equal(components,key==='HangingCenser'?42:9);
     assert.equal(edges.size,key==='HangingCenser'?16932:9168);
     // Top pivots embedded in the stone, vertical cable/cloth lengths in metres.
     const range=key==='HangingCenser'?[-6.30,.026]:[-5.10,.047];
     assert.ok(item.bounds[1][0]>range[0]&&item.bounds[1][0]<range[0]+.02&&item.bounds[1][1]>0&&item.bounds[1][1]<range[1]);
     const radius=key==='HangingCenser'?.43:1.41;
     assert.ok(Math.max(...item.bounds[0].map(Math.abs))<radius);
   }
   if(item.name==='SM_Knight'){
     const original=fs.readFileSync(originalSource('UnrealPrototype/SourceAssets/GothicKnight/Knight.bytes'));
     assert.equal(crypto.createHash('sha256').update(original).digest('hex'),'782a5436008237d3ef6ad5f8027906f9d74e69212a693a047542752d60715233');
     assert.equal(item.sourceSha,'782a5436008237d3ef6ad5f8027906f9d74e69212a693a047542752d60715233');
     assert.deepEqual(item.bounds,[[-1.22,1.22],[-1.13,.81],[-.7002,.6304]]);
     assert.equal(item.images.find(x=>x.role==='orm').width,512);
     const graph=new Map();for(const k of edges.keys()){const [a,b]=k.split('|');if(!graph.has(a))graph.set(a,new Set());if(!graph.has(b))graph.set(b,new Set());graph.get(a).add(b);graph.get(b).add(a);}
     let components=0;const seen=new Set();for(const p of graph.keys())if(!seen.has(p)){components++;const todo=[p];seen.add(p);while(todo.length)for(const other of graph.get(todo.pop()))if(!seen.has(other)){seen.add(other);todo.push(other);}}
     assert.equal(components,73);
     assert.equal(edges.size,18516);
   }
   const organic=item.name==='SM_Maw'||item.name==='SM_Oracle';
   if(organic){
     const key=item.name.slice(3),source=fs.readFileSync(originalSource('UnrealPrototype/SourceAssets/OrganicThreats/'+key+'.bytes'));
     const expectedHash={Maw:'233eca5e10d52c8929c192b97cd70cbae59926ea46685d5b56584b981bbf573a',Oracle:'0d4ae977c9220312ad6baa49de442bdb270d8d722b8f4b4a88a2b1a67cdb410c'};
     assert.equal(crypto.createHash('sha256').update(source).digest('hex'),expectedHash[key]);assert.equal(item.sourceSha,expectedHash[key]);
     assert.deepEqual(item.images.map(x=>x.role),['base','normal','orm','emission']);
     assert.equal(item.images.find(x=>x.role==='orm').width,512);
     const oldBounds=key==='Maw'?[[-.54,.54],[-.34,.35],[-.3671,.455]]:[[-.95,.8991],[-.95,.93],[-.6139,.8]];
     for(let i=0;i<3;i++){assert.ok(Math.abs(item.bounds[i][0]-oldBounds[i][0])<1e-5);assert.ok(Math.abs(item.bounds[i][1]-oldBounds[i][1])<1e-5);}
     const graph=new Map();for(const k of edges.keys()){const [a,b]=k.split('|');if(!graph.has(a))graph.set(a,new Set());if(!graph.has(b))graph.set(b,new Set());graph.get(a).add(b);graph.get(b).add(a);}
     let components=0;const seen=new Set();for(const p of graph.keys())if(!seen.has(p)){components++;const todo=[p];seen.add(p);while(todo.length)for(const other of graph.get(todo.pop()))if(!seen.has(other)){seen.add(other);todo.push(other);}}
     assert.equal(components,key==='Maw'?40:33);
     assert.equal(edges.size,key==='Maw'?16284:20760);
     assert.ok(item.triangles<=14000,'Bounded dynamic nightmare anatomy');
   }
   const enemy=item.name==='SM_BellPriest'||item.name==='SM_Shatterling';
   if(enemy){
     const key=item.name.slice(3),source=fs.readFileSync(originalSource('UnrealPrototype/SourceAssets/ThreatsDetail/'+key+'.bytes'));
     const expectedHash={BellPriest:'9f505f3dcf1ad764e846e6e4089871d14e6fada0ff851947ebe281ce1e7b98b2',Shatterling:'8f883f3bb6d239bb78e84755c6d0f1116d5d23aaa2c40387654d5e3e2c3afacf'};
     assert.equal(crypto.createHash('sha256').update(source).digest('hex'),expectedHash[key]);assert.equal(item.sourceSha,expectedHash[key]);
     const graph=new Map();for(const k of edges.keys()){const [a,b]=k.split('|');if(!graph.has(a))graph.set(a,new Set());if(!graph.has(b))graph.set(b,new Set());graph.get(a).add(b);graph.get(b).add(a);}
     let components=0;const seen=new Set();for(const p of graph.keys())if(!seen.has(p)){components++;const todo=[p];seen.add(p);while(todo.length)for(const other of graph.get(todo.pop()))if(!seen.has(other)){seen.add(other);todo.push(other);}}
     assert.equal(components,key==='BellPriest'?27:23);
     assert.equal(edges.size,key==='BellPriest'?19326:11100);
     const bounds=key==='BellPriest'?[[-.625,.625],[-.655,.755],[-.5687,.5687]]:[[-.5264,.5264],[-.3437,.3439],[-.3968,.416]];
     assert.deepEqual(item.bounds,bounds);
     assert.ok(item.triangles<=16000,'Bounded dynamic enemy mesh');
     assert.deepEqual(item.images.map(x=>x.role),['base','normal','orm']);
     const sizes=item.images.filter(x=>x.role==='orm');assert.equal(sizes[0].width,512);assert.equal(sizes[0].height,512);
   }
   for(let i=0;i<points.length;i+=3){const r=Math.hypot(points[i],points[i+2]),y=points[i+1];
     if(item.name==='SM_AbyssArches')assert.ok(r>38.5,'Architecture beyond safe radius');
     if(item.name==='SM_AbyssFoundation')assert.ok(y<-.1,'Foundation below playable floor');
     if(item.name==='SM_AbyssRimInlay')assert.ok(r>34.83&&r<35.93&&y<=.035,'Flush, visible edge inlay');
     if(item.name==='SM_BellPriest')assert.ok(Math.abs(points[i])<=.65&&Math.abs(y)<=.8&&Math.abs(points[i+2])<=.60,'Original bell envelope');
     if(item.name==='SM_Shatterling')assert.ok(Math.abs(points[i])<=.54&&Math.abs(y)<=.35&&Math.abs(points[i+2])<=.455,'Original shard envelope');
   }
 }
 vcount+=item.vertices;tcount+=item.triangles;
}
assert.deepEqual(report.find(r=>r.name==='SM_AbyssFloor').bounds,[[-36,36],[0,0],[-36,36]]);
assert.deepEqual(report.find(r=>r.name==='SM_Lance').images.map(x=>x.role),['base','normal','orm']);
assert.deepEqual(report.find(r=>r.name==='SM_DarkCrossbow').images.map(x=>x.role),['base','normal']);
for(const name of ['SM_Orb','SM_Star'])assert.deepEqual(report.find(r=>r.name===name).images.map(x=>x.role),['base','normal','orm']);
assert.equal(texcount,93);
console.log((staged?'EMBER UE STAGING PASS: ':'EMBER UE ASSET PASS: ')+report.length+' meshes, '+vcount+' vertices, '+tcount+' triangles, bounds/index/normal/texture/hash verified; '+texcount+' texture bindings, '+ormpixels+' ORM pixels / '+(exactPixels*3)+' verified source channel comparisons ('+derivedFloorPixels+' derived floor roughness; '+(exactPixels*3-derivedFloorPixels)+' raw channel matches)'+(staged?' (remaining staged textures verified against committed hashes).':'.'));
