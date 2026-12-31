// Original arena geometry in glTF coordinates (+Y up, metres). No external assets.
// All raised scenery stays beyond the playable disc; the rim inlays are 2-4 cm tall.
import crypto from 'node:crypto';
import fs from 'node:fs';
import {fileURLToPath} from 'node:url';
const TAU=Math.PI*2;
const sub=(a,b)=>a.map((v,k)=>v-b[k]), add=(a,b)=>a.map((v,k)=>v+b[k]);
const mul=(a,s)=>a.map(v=>v*s);
const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const norm=a=>mul(a,1/Math.hypot(...a));
function mesh(){
 const p=[],normals=[],uv=[],idx=[];
 const tri=(a,b,c,ta,tb,tc)=>{
   const n=norm(cross(sub(b,a),sub(c,a)));
   if(n.some(x=>!Number.isFinite(x)))throw Error('Degenerate architecture face');
   const i=p.length/3;p.push(...a,...b,...c);normals.push(...n,...n,...n);uv.push(...ta,...tb,...tc);idx.push(i,i+1,i+2);
 };
 const quad=(a,b,c,d,u0,u1,v0,v1)=>{
   tri(a,b,c,[u0,v0],[u1,v0],[u1,v1]);tri(a,c,d,[u0,v0],[u1,v1],[u0,v1]);
 };
 return {p,normals,uv,idx,tri,quad};
}
function ring(m,profile,N=192){
 const pt=(j,k)=>{const a=j*TAU/N,[r,y]=profile[k];return [r*Math.cos(a),y,r*Math.sin(a)];};
 const repeats=Math.round(profile[0][0]*TAU*.65),v=[0];
 for(let k=0;k<profile.length;k++)v.push(v[k]+Math.hypot(...sub(profile[(k+1)%profile.length],profile[k]))*.65);
 for(let j=0;j<N;j++)for(let k=0;k<profile.length;k++){
   let n=(k+1)%profile.length,a=pt(j,k),b=pt(j+1,k),c=pt(j+1,n),d=pt(j,n);
   if(j===N-1){b=pt(0,k);c=pt(0,n);}
   m.quad(a,b,c,d,j/N*repeats,(j+1)/N*repeats,v[k],v[k+1]);
 }
}
function arc(m,i,depth,thick,bevel,offsetY,offsetR){
 const A=i*TAU/12,B=A+TAU/12,mid=(A+B)/2,rad=[Math.cos(mid),0,Math.sin(mid)];
 const start=[41*Math.cos(A),0,41*Math.sin(A)],end=[41*Math.cos(B),0,41*Math.sin(B)];
 const path=[];
 for(let j=0;j<=32;j++){
   const t=j/32,s=2*t-1;
   let p=add(mul(start,1-t),mul(end,t));
   p[1]=8.85+8.9*Math.sqrt(Math.max(0,1-Math.abs(s)))+offsetY;
   path.push(add(p,mul(rad,offsetR)));
 }
 const corners=[[-thick+bevel,-depth], [thick-bevel,-depth], [thick,-depth+bevel],[thick,depth-bevel],
   [thick-bevel,depth],[-thick+bevel,depth],[-thick,depth-bevel],[-thick,-depth+bevel]];
 const rings=path.map((p,j)=>{
   const t=norm(sub(path[Math.min(j+1,32)],path[Math.max(0,j-1)]));
   const n=norm(cross(t,rad));return corners.map(([u,v])=>add(add(p,mul(n,u)),mul(rad,v)));
 });
 const u=[0],v=[0];
 for(let k=0;k<8;k++)u.push(u[k]+Math.hypot(...sub(corners[(k+1)%8],corners[k]))*.65);
 for(let j=0;j<32;j++)v.push(v[j]+Math.hypot(...sub(path[j+1],path[j]))*.65);
 for(let j=0;j<32;j++)for(let k=0;k<8;k++){
   const n=(k+1)%8,a=rings[j][k],b=rings[j][n],c=rings[j+1][n],d=rings[j+1][k];
   m.quad(a,b,c,d,u[k],u[k+1],v[j],v[j+1]);
 }
 for(const j of [0,32])for(let k=1;k<7;k++){
   const r=rings[j], c=corners, i1=j===0?k+1:k,i2=j===0?k:k+1;
   m.tri(r[0],r[i1],r[i2],c[0],c[i1],c[i2]);
 }
}
function finish(m,kind){
 // Canonical source provenance is identical for LF and CRLF checkouts.
 const script=fs.readFileSync(fileURLToPath(import.meta.url),'utf8').replace(/\r\n/g,'\n');
 const digest=crypto.createHash('sha256').update(script).update(kind).digest('hex');
 return {p:m.p,norm:m.normals,uv:m.uv,idx:m.idx,sourceSha:digest,reordered:0,degenerate:0};
}
export function foundations(){
 const m=mesh();
 // Profile is the solid outer foundation under the playable disk; no upper ledge outside.
 ring(m,[[32,-.13],[35.96,-.13],[36.46,-.9],[40.6,-2.4],[41.65,-3.3],[40.4,-5.7],[34.6,-6.8],[32,-2.1]]);
 return finish(m,'foundation');
}
export function inlays(){
 const m=mesh();
 ring(m,[[34.84,.016],[34.85,.024],[35.02,.024],[35.03,.016],[35.03,.009],[34.84,.009]]);
 ring(m,[[35.65,.016],[35.66,.034],[35.90,.034],[35.91,.016],[35.91,.009],[35.65,.009]]);
 return finish(m,'inlay');
}
export function arches(){
 const m=mesh();
 for(let i=0;i<12;i++){
   arc(m,i,.58,.68,.12,0,0);
   // Slim offset architrave: independent stone rib with a true bevel and gap between profiles.
   arc(m,i,.14,.27,.055,.65,-.84);
 }
 // The radial sweep's initial traversal gives consistently inward winding.
 for(let i=0;i<m.idx.length;i+=3)[m.idx[i+1],m.idx[i+2]]=[m.idx[i+2],m.idx[i+1]];
 for(let i=0;i<m.normals.length;i++)m.normals[i]*=-1;
 return finish(m,'arches');
}
