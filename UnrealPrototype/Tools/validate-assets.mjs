import fs from 'node:fs';
import {readPng,unityPackedToOrm} from './png-orm.mjs';
import path from 'node:path';
import crypto from 'node:crypto';
import assert from 'node:assert/strict';
import {fileURLToPath} from 'node:url';
const project=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..');
const root=path.join(project,'GeneratedImport');
const unityRoot=path.resolve(process.argv[2]||path.join(project,'..'));
const report=JSON.parse(fs.readFileSync(path.join(root,'manifest.json')));
const expected={SM_AbyssFloor:[129,128],SM_RivenColumn:[2824,2576],SM_Knight:[1496,2880],SM_Maw:[1562,3000],SM_Oracle:[1980,3840],SM_Orb:[2212,1296]};
assert.equal(report.length,Object.keys(expected).length);
let vcount=0,tcount=0,texcount=0,ormpixels=0;
for(const item of report){
 assert.ok(expected[item.name]);
 assert.deepEqual([item.vertices,item.triangles],expected[item.name]);
 assert.equal(item.degenerate,0);
 const file=path.join(root,item.file),g=JSON.parse(fs.readFileSync(file));
 const dir=path.dirname(file),bin=fs.readFileSync(path.join(dir,g.buffers[0].uri));
 assert.equal(bin.length,g.buffers[0].byteLength);assert.equal(crypto.createHash('sha256').update(bin).digest('hex'),item.bufferSha);
 for(const view of g.bufferViews){assert.equal(view.byteOffset%4,0);assert.ok(view.byteOffset+view.byteLength<=bin.length);}
 const prim=g.meshes[0].primitives[0], read=(index,components)=>{
  const a=g.accessors[index],v=g.bufferViews[a.bufferView],offset=v.byteOffset+(a.byteOffset||0);
  return Array.from({length:a.count*components},(_,i)=>a.componentType===5123?bin.readUInt16LE(offset+i*2):bin.readFloatLE(offset+i*4));
 };
 const points=read(prim.attributes.POSITION,3),normals=read(prim.attributes.NORMAL,3),indices=read(prim.indices,1),uv=read(prim.attributes.TEXCOORD_0,2);
 assert.equal(uv.length,item.vertices*2);assert.equal(indices.length,item.triangles*3);assert.ok([...points,...normals,...uv].every(Number.isFinite));
 assert.ok(indices.every(i=>i<item.vertices));assert.ok(g.images?.every(i=>fs.existsSync(path.join(dir,i.uri)))??true);
 for(const entry of item.images){
  const payload=fs.readFileSync(path.join(dir,entry.filename)),original=fs.readFileSync(path.join(unityRoot,entry.source));
  const sha=b=>crypto.createHash('sha256').update(b).digest('hex');
  assert.equal(sha(payload),entry.sha);assert.equal(sha(original),entry.sourceSha);
  assert.ok(g.images.some(img=>img.uri===entry.filename));
  const mat=g.materials[0],texUri=index=>g.images[g.textures[index].source].uri;
  if(entry.role==='base'){
   assert.deepEqual(payload,original);
   assert.equal(texUri(mat.pbrMetallicRoughness.baseColorTexture.index),entry.filename);
  }else if(entry.role==='normal'){
   assert.deepEqual(payload,original);
   assert.equal(texUri(mat.normalTexture.index),entry.filename);
  }else if(entry.role==='orm'){
   const src=readPng(original),dst=readPng(payload);
   assert.equal(src.channels,4);assert.equal(dst.channels,3);
   assert.deepEqual([dst.width,dst.height],[src.width,src.height]);
   assert.deepEqual([dst.width,dst.height],[entry.width,entry.height]);
   assert.equal(dst.colorChunks.length,0);assert.equal(src.colorChunks.length,0);
   assert.deepEqual(payload,unityPackedToOrm(original),'deterministic encoding');
   for(let i=0,j=0;i<src.pixels.length;i+=4,j+=3){
    assert.equal(dst.pixels[j],src.pixels[i+1]);
    assert.equal(dst.pixels[j+1]+src.pixels[i+3],255);
    assert.equal(dst.pixels[j+2],src.pixels[i]);
    ormpixels++;
   }
   const mr=mat.pbrMetallicRoughness;
   assert.equal(mr.metallicFactor,1);assert.equal(mr.roughnessFactor,1);
   assert.equal(texUri(mr.metallicRoughnessTexture.index),entry.filename);
   assert.equal(mat.occlusionTexture.index,mr.metallicRoughnessTexture.index);
   assert.equal(mat.occlusionTexture.strength,.7);assert.equal(mat.normalTexture.scale,.65);
   assert.equal(mat.occlusionTexture.texCoord,0);assert.equal(mr.metallicRoughnessTexture.texCoord,0);
   assert.equal(mat.alphaMode??'OPAQUE','OPAQUE');
  }
  texcount++;
 }
 if(item.name==='SM_AbyssFloor')assert.deepEqual(item.images.map(x=>x.role),['base','normal','orm']);
 for(let i=0;i<indices.length;i+=3){const [a,b,c]=indices.slice(i,i+3).map(x=>x*3);
 const u=[0,1,2].map(k=>points[b+k]-points[a+k]),v=[0,1,2].map(k=>points[c+k]-points[a+k]);
 const cross=[u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]];
 assert.ok(Math.hypot(...cross)>1e-10);
 assert.ok(cross.reduce((t,x,k)=>t+x*(normals[a+k]+normals[b+k]+normals[c+k]),0)>=-1e-7,'Face normal winding');
 }
 vcount+=item.vertices;tcount+=item.triangles;
}
assert.deepEqual(report.find(r=>r.name==='SM_AbyssFloor').bounds,[[-36,36],[0,0],[-36,36]]);
console.log('EMBER UE ASSET PASS: '+report.length+' meshes, '+vcount+' vertices, '+tcount+' triangles, bounds/index/normal/texture/hash verified; '+texcount+' texture bindings, '+ormpixels+' ORM pixels / '+(ormpixels*3)+' exact channel comparisons.');
