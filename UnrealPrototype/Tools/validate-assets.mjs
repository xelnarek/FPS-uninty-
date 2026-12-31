import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import assert from 'node:assert/strict';
import {fileURLToPath} from 'node:url';
const project=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..');
const root=path.join(project,'GeneratedImport');
const report=JSON.parse(fs.readFileSync(path.join(root,'manifest.json')));
const expected={SM_AbyssFloor:[129,128],SM_RivenColumn:[2824,2576],SM_Knight:[1496,2880],SM_Maw:[1562,3000],SM_Oracle:[1980,3840],SM_Orb:[2212,1296]};
assert.equal(report.length,Object.keys(expected).length);
let vcount=0,tcount=0;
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
 for(let i=0;i<indices.length;i+=3){const [a,b,c]=indices.slice(i,i+3).map(x=>x*3);
 const u=[0,1,2].map(k=>points[b+k]-points[a+k]),v=[0,1,2].map(k=>points[c+k]-points[a+k]);
 const cross=[u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]];
 assert.ok(Math.hypot(...cross)>1e-10);
 assert.ok(cross.reduce((t,x,k)=>t+x*(normals[a+k]+normals[b+k]+normals[c+k]),0)>=-1e-7,'Face normal winding');
 }
 vcount+=item.vertices;tcount+=item.triangles;
}
assert.deepEqual(report.find(r=>r.name==='SM_AbyssFloor').bounds,[[-36,36],[0,0],[-36,36]]);
console.log('EMBER UE ASSET PASS: '+report.length+' meshes, '+vcount+' vertices, '+tcount+' triangles, bounds/index/normal/texture/hash verified.');
