import fs from 'node:fs';
import {foundations,inlays,arches} from './abyss-architecture.mjs';
import {unityPackedToOrm,unityPackedToFloorOrm,readPng} from './png-orm.mjs';
import path from 'node:path';
import crypto from 'node:crypto';
import {fileURLToPath} from 'node:url';
const project=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..');
const root=path.resolve(process.argv[2]||path.join(project,'..'));
const out=path.join(project,'GeneratedImport');
if(!fs.existsSync(path.join(root,'Assets','Resources','BlenderEnemies')))throw Error('Point to Ember Abyss Unity checkout');
fs.mkdirSync(out,{recursive:true});
const source=(p)=>p.startsWith("UnrealPrototype/SourceAssets/")?path.join(project,p.slice("UnrealPrototype/".length)):path.join(root,p);
const sha=(b)=>crypto.createHash('sha256').update(b).digest('hex');
function decode(file){
 const b=fs.readFileSync(file), magic=b.subarray(0,4).toString('ascii'), n=b.readUInt32LE(4), m=b.readUInt32LE(8), stride=magic==='UEM1'?16:magic==='RCW1'?32:0;
 if(!stride||n<3||n>65535||m<3||m%3||m>n*12||b.length!==12+n*stride+m*2)throw Error('Bad mesh: '+file);
 const p=[],norm=[],uv=[],idx=[],sourceTriangles=m/3;
 for(let i=0;i<n;i++){
  const a=12+i*stride;let v,e,t;
  if(stride===16){v=[0,2,4].map(o=>b.readInt16LE(a+o)/10000);e=[6,8,10].map(o=>b.readInt16LE(a+o)/32767);t=[12,14].map(o=>b.readUInt16LE(a+o)/65535);}
  else{v=[0,4,8].map(o=>b.readFloatLE(a+o));e=[12,16,20].map(o=>b.readFloatLE(a+o));t=[24,28].map(o=>b.readFloatLE(a+o));}
  const l=Math.hypot(...e);if(![...v,...e,...t].every(Number.isFinite)||l<.8||l>1.2)throw Error('Bad vertex: '+file);
  p.push(v[0],v[1],-v[2]);norm.push(e[0]/l,e[1]/l,-e[2]/l);uv.push(t[0],1-t[1]);
 }
 for(let i=0;i<m;i++){let q=b.readUInt16LE(12+n*stride+i*2);if(q>=n)throw Error('Invalid index');idx.push(q);}
 // Correct reflected handedness by checking geometric orientation against imported normals.
 let reordered=0,degenerate=0;const clean=[];
 for(let i=0;i<idx.length;i+=3){
  const [a,c,d]=idx.slice(i,i+3).map(x=>x*3);
  const u=[p[c]-p[a],p[c+1]-p[a+1],p[c+2]-p[a+2]],v=[p[d]-p[a],p[d+1]-p[a+1],p[d+2]-p[a+2]];
  const cross=[u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]];
  if(Math.hypot(...cross)<1e-10){degenerate++;continue;}
  let dot=cross.reduce((s,x,k)=>s+x*(norm[a+k]+norm[c+k]+norm[d+k]),0);
  if(dot<0){[idx[i+1],idx[i+2]]=[idx[i+2],idx[i+1]];reordered++;}
  clean.push(idx[i],idx[i+1],idx[i+2]);
 }
 idx.splice(0,idx.length,...clean);
 return {p,norm,uv,idx,sourceSha:sha(b),sourceTriangles,reordered,degenerate:0,degenerateRemoved:degenerate};
}
function floor(){
 const p=[0,0,0],norm=[0,1,0],uv=[12,12],idx=[],N=192;
 for(let i=0;i<N;i++){const a=i*2*Math.PI/N,x=Math.cos(a)*52,z=Math.sin(a)*52;p.push(x,0,z);norm.push(0,1,0);uv.push(x*.27+12,-z*.27+12);}
 for(let i=0;i<N;i++)idx.push(0,1+(i+1)%N,1+i);
 return {p,norm,uv,idx,sourceSha:'procedural matching 52m radius',reordered:0,degenerate:0};
}
function write(name,mesh,albedo,normal,metal,rough,packed=null,ao=null){
 const dir=path.join(out,name);fs.mkdirSync(dir,{recursive:true});
 const parts=[],views=[],accessors=[];let offset=0;
 const add=(arr,type,target,component,components)=>{
  const raw=Buffer.alloc(arr.length*(component===5123?2:4));
  for(let i=0;i<arr.length;i++)component===5123?raw.writeUInt16LE(arr[i],2*i):raw.writeFloatLE(arr[i],4*i);
  if(offset%4)throw Error('unaligned');
  const view=views.push({buffer:0,byteOffset:offset,byteLength:raw.length,target})-1;parts.push(raw);offset+=raw.length;
  const pad=(4-offset%4)%4;if(pad){parts.push(Buffer.alloc(pad));offset+=pad;}
  const ac={bufferView:view,componentType:component,count:arr.length/components,type};
  if(type==='VEC3'&&accessors.length===0){ac.min=[0,1,2].map(k=>Math.min(...arr.filter((_,i)=>i%3===k)));ac.max=[0,1,2].map(k=>Math.max(...arr.filter((_,i)=>i%3===k)));}
  return accessors.push(ac)-1;
 };
 const position=add(mesh.p,'VEC3',34962,5126,3),n=add(mesh.norm,'VEC3',34962,5126,3),u=add(mesh.uv,'VEC2',34962,5126,2),i=add(mesh.idx,'SCALAR',34963,5123,1);
 const images=[],textures=[],imageInfo=[];
 const mat={name:'M_'+name.substring(3),pbrMetallicRoughness:{metallicFactor:metal,roughnessFactor:rough,baseColorFactor:[1,1,1,1]},doubleSided:false};
 for(const [rel,role] of [[albedo,'base'],[normal,'normal']]){
  if(!rel)continue;const original=source(rel);if(!fs.existsSync(original))throw Error('Missing texture '+rel);
  const target=role+path.extname(original); fs.copyFileSync(original,path.join(dir,target));
  const bytes=fs.readFileSync(original);imageInfo.push({role,filename:target,source:rel,sourceSha:sha(bytes),sha:sha(bytes)});
  const image=images.push({uri:target})-1,tex=textures.push({sampler:0,source:image})-1;
  if(role==='base')mat.pbrMetallicRoughness.baseColorTexture={index:tex};else mat.normalTexture={index:tex};
 }
 if(packed){
  const packedBytes=fs.readFileSync(source(packed)),orm=name==='SM_AbyssFloor'?unityPackedToFloorOrm(packedBytes):unityPackedToOrm(packedBytes),meta=readPng(orm);
  fs.writeFileSync(path.join(dir,'orm.png'),orm);
  const image=images.push({uri:'orm.png',mimeType:'image/png'})-1,tex=textures.push({sampler:0,source:image})-1;
  mat.pbrMetallicRoughness.metallicFactor=1;
  mat.pbrMetallicRoughness.roughnessFactor=1;
  if(name==='SM_AbyssFloor')mat.pbrMetallicRoughness.baseColorFactor=[.78,.74,.68,1];
  mat.pbrMetallicRoughness.metallicRoughnessTexture={index:tex,texCoord:0};
  mat.occlusionTexture={index:tex,texCoord:0,strength:.7};
  mat.normalTexture.scale=.65;
  imageInfo.push({role:'orm',filename:'orm.png',source:packed,sourceSha:sha(packedBytes),sha:sha(orm),width:meta.width,height:meta.height,channels:name==='SM_AbyssFloor'?'R=AO,G=140+round(115*(255-smoothness)/255),B=metal':'R=AO,G=255-smoothness,B=metal'});
 }
 if(ao){
  const payload=fs.readFileSync(source(ao)),filename='ao.png';
  fs.writeFileSync(path.join(dir,filename),payload);
  const image=images.push({uri:filename})-1,tex=textures.push({sampler:0,source:image})-1;
  mat.occlusionTexture={index:tex,texCoord:0,strength:.78};
  mat.normalTexture.scale=.65;
  imageInfo.push({role:'ao',filename,source:ao,sourceSha:sha(payload),sha:sha(payload)});
 }
 const binary=Buffer.concat(parts);fs.writeFileSync(path.join(dir,name+'.bin'),binary);
 const gltf={asset:{version:'2.0',generator:'Ember Abyss Unity source converter'},scene:0,scenes:[{nodes:[0]}],nodes:[{name,mesh:0}],meshes:[{name,primitives:[{attributes:{POSITION:position,NORMAL:n,TEXCOORD_0:u},indices:i,material:0}]}],materials:[mat],buffers:[{uri:name+'.bin',byteLength:binary.length}],bufferViews:views,accessors};
 if(images.length){gltf.images=images;gltf.textures=textures;gltf.samplers=[{wrapS:10497,wrapT:10497,minFilter:9987,magFilter:9729}];}
 const gltfFile=path.join(dir,name+'.gltf');fs.writeFileSync(gltfFile,JSON.stringify(gltf,null,2));
 return {name,file:path.relative(out,gltfFile).split(path.sep).join('/'),vertices:mesh.p.length/3,triangles:mesh.idx.length/3,sourceSha:mesh.sourceSha,reordered:mesh.reordered,degenerate:mesh.degenerate,degenerateRemoved:mesh.degenerateRemoved,bufferSha:sha(binary),images:imageInfo,bounds:accessors[0].min.map((x,k)=>[x,accessors[0].max[k]])};
}
const r='Assets/Resources/',enemies=r+'BlenderEnemies/',world=r+'BlenderWorld/',pbr='Assets/Art/MaterialLibrary/',threats='UnrealPrototype/SourceAssets/Threats159/';
const focus=r+'BlenderFocus/';
const house='UnrealPrototype/SourceAssets/DarkHouse/';
const specs=[
 ...['Joanna','Kluska','DarkCrossbow'].map(name=>['SM_'+name,decode(source(house+name+'.bytes')),
     house+'Albedo.png',house+'Normal.png',name==='Kluska'?.03:.46,name==='Kluska'?.77:.41]),
 ['SM_AbyssFloor',floor(),pbr+'WetBasalt_Albedo.png',pbr+'WetBasalt_Normal.png',.04,.78,pbr+'WetBasalt_MetalAO_Smooth.png'],
 ['SM_AbyssFoundation',foundations(),pbr+'OssifiedStone_Albedo.png',pbr+'OssifiedStone_Normal.png',.04,.78,pbr+'OssifiedStone_MetalAO_Smooth.png'],
 ['SM_AbyssRimInlay',inlays(),pbr+'PatinatedBronze_Albedo.png',pbr+'PatinatedBronze_Normal.png',.55,.55,pbr+'PatinatedBronze_MetalAO_Smooth.png'],
 ['SM_AbyssArches',arches(),pbr+'OssifiedStone_Albedo.png',pbr+'OssifiedStone_Normal.png',.04,.78,pbr+'OssifiedStone_MetalAO_Smooth.png'],
 ['SM_RivenColumn',decode(source(world+'RivenColumn.bytes')),world+'RivenColumnAlbedo.jpg',world+'RivenColumnNormal.png',.08,.79],
 ...['Knight','Maw','Oracle'].map(name=>['SM_'+name,decode(source(enemies+name+'.bytes')),enemies+name+'Plating.jpg',enemies+name+'Normal.png',.18,.74]),
 ...['BellPriest','Shatterling'].map(name=>['SM_'+name,decode(source(threats+name+'High.bytes')),threats+name+'Plating.jpg',threats+name+'Normal.png',.32,.56,threats+name+'Packed.png']),
 ...['Orb','Lance','Star'].map(name=>['SM_'+name,decode(source(focus+name+'High.bytes')),
     focus+'FocusAlbedo.png',focus+'FocusNormal.png',.64,.64,null,focus+'FocusAO.png'])
];
const expansionRoot='UnrealPrototype/SourceAssets/Expansion/';
const expansionManifestPath=source(expansionRoot+'manifest.json');
if(!fs.existsSync(expansionManifestPath))throw Error('Run Art/Blender/build_unreal_expansion.py first; expansion manifest is missing');
const expansionManifest=JSON.parse(fs.readFileSync(expansionManifestPath,'utf8'));
const expansionMap={
 SM_CinderGolem:['CinderGolem.bytes','ExpansionEnemy_Albedo.png','ExpansionEnemy_Normal.png','ExpansionEnemy_Packed.png',.38,.55],
 SM_AshWisp:['AshWisp.bytes','ExpansionEnemy_Albedo.png','ExpansionEnemy_Normal.png','ExpansionEnemy_Packed.png',.38,.55],
 SM_DarkCrossbowForge:['DarkCrossbowForge.bytes','ExpansionRelic_Albedo.png','ExpansionRelic_Normal.png','ExpansionRelic_Packed.png',.72,.38],
 SM_OrbFocusMk2:['OrbFocusMk2.bytes','ExpansionRelic_Albedo.png','ExpansionRelic_Normal.png','ExpansionRelic_Packed.png',.72,.38],
 SM_LanceFocusMk2:['LanceFocusMk2.bytes','ExpansionRelic_Albedo.png','ExpansionRelic_Normal.png','ExpansionRelic_Packed.png',.72,.38],
 SM_StarFocusMk2:['StarFocusMk2.bytes','ExpansionRelic_Albedo.png','ExpansionRelic_Normal.png','ExpansionRelic_Packed.png',.72,.38],
 SM_AbyssGate:['AbyssGate.bytes','ExpansionStone_Albedo.png','ExpansionStone_Normal.png','ExpansionStone_Packed.png',.18,.68],
 SM_AbyssObelisk:['AbyssObelisk.bytes','ExpansionStone_Albedo.png','ExpansionStone_Normal.png','ExpansionStone_Packed.png',.18,.68],
 SM_AbyssBrazier:['AbyssBrazier.bytes','ExpansionStone_Albedo.png','ExpansionStone_Normal.png','ExpansionStone_Packed.png',.24,.58],
 SM_AbyssReliquary:['AbyssReliquary.bytes','ExpansionStone_Albedo.png','ExpansionStone_Normal.png','ExpansionStone_Packed.png',.28,.52],
 SM_AbyssRubble:['AbyssRubble.bytes','ExpansionStone_Albedo.png','ExpansionStone_Normal.png','ExpansionStone_Packed.png',.12,.78],
 SM_AbyssTerrace:['AbyssTerrace.bytes','ExpansionStone_Albedo.png','ExpansionStone_Normal.png','ExpansionStone_Packed.png',.18,.68],
 SM_OrbBolt:['OrbBolt.bytes','ExpansionRelic_Albedo.png','ExpansionRelic_Normal.png','ExpansionRelic_Packed.png',.72,.38],
 SM_LanceBolt:['LanceBolt.bytes','ExpansionRelic_Albedo.png','ExpansionRelic_Normal.png','ExpansionRelic_Packed.png',.72,.38],
 SM_StarBolt:['StarBolt.bytes','ExpansionRelic_Albedo.png','ExpansionRelic_Normal.png','ExpansionRelic_Packed.png',.72,.38]
};
const generatedExpansion=new Map((expansionManifest.assets||[]).map(x=>[x.name,x]));
if(generatedExpansion.size!==Object.keys(expansionMap).length)throw Error('Blender manifest does not contain exactly 15 expansion models');
const expansionSpecs=[];
for(const [name,parts] of Object.entries(expansionMap)){
 const [binary,albedo,normal,packed,metal,rough]=parts;
 const item=generatedExpansion.get(name);
 if(!item||item.file!==binary||item.format!=='RCW1')throw Error('Invalid Blender manifest entry: '+name);
 const binaryPath=source(expansionRoot+binary),mesh=decode(binaryPath);
 if(mesh.sourceSha!==item.sha256||mesh.p.length/3!==item.vertices||mesh.sourceTriangles!==item.triangles)throw Error('Blender source digest/geometry mismatch: '+name);
 expansionSpecs.push([name,mesh,expansionRoot+albedo,expansionRoot+normal,metal,rough,expansionRoot+packed]);
}
const report=[...specs,...expansionSpecs].map(s=>write(...s));
fs.writeFileSync(path.join(out,'manifest.json'),JSON.stringify(report,null,2));
console.log(JSON.stringify(report.map(({name,vertices,triangles,degenerate,bounds})=>({name,vertices,triangles,degenerate,bounds})),null,2));
