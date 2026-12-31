import assert from 'node:assert/strict';
import zlib from 'node:zlib';
import {readPng,writeRgbPng,unityPackedToOrm,unityPackedToFloorOrm} from './png-orm.mjs';
function chunk(type,data){
 const b=Buffer.concat([Buffer.from(type),data]);let c=0xffffffff;
 for(const v of b){c^=v;for(let i=0;i<8;i++)c=(c>>>1)^((c&1)?0xedb88320:0);}
 const head=Buffer.alloc(4),tail=Buffer.alloc(4);head.writeUInt32BE(data.length);tail.writeUInt32BE((c^0xffffffff)>>>0);
 return Buffer.concat([head,b,tail]);
}
function fixture(gamma=false){
 const sig=Buffer.from('89504e470d0a1a0a','hex'),h=Buffer.alloc(13);h.writeUInt32BE(3);h.writeUInt32BE(5,4);h[8]=8;h[9]=6;
 const pixels=Buffer.from(Array.from({length:60},(_,i)=>(i*47+17)&255));pixels[3]=0;pixels[7]=255;
 const bytes=Buffer.alloc(65);
 for(let y=0;y<5;y++){
  bytes[y*13]=y;for(let x=0;x<12;x++){
   const k=y*12+x,a=x>=4?pixels[k-4]:0,b=y?pixels[k-12]:0,c=y&&x>=4?pixels[k-16]:0,p=a+b-c;
   const near=[a,b,c].sort((a,b)=>Math.abs(p-a)-Math.abs(p-b))[0];
   const predict=[0,a,b,Math.floor((a+b)/2),near][y];
   bytes[y*13+1+x]=(pixels[k]-predict)&255;
  }
 }
 return {pixels, png:Buffer.concat([sig,chunk('IHDR',h),...(gamma?[chunk('gAMA',Buffer.from([0,0,177,143]))]:[]),chunk('IDAT',zlib.deflateSync(bytes)),chunk('IEND',Buffer.alloc(0))])};
}
const f=fixture(),decoded=readPng(f.png);assert.deepEqual(decoded.pixels,f.pixels);
const orm=unityPackedToOrm(f.png),out=readPng(orm);
assert.equal(out.channels,3);assert.equal(out.colorChunks.length,0);assert.deepEqual([...out.pixels.subarray(0,6)],[64,255,17,252,0,205]);
for(let i=0;i<15;i++)assert.deepEqual([...out.pixels.subarray(i*3,i*3+3)],[f.pixels[i*4+1],255-f.pixels[i*4+3],f.pixels[i*4]]);
const altered=Buffer.from(f.png);altered[45]^=1;assert.throws(()=>unityPackedToOrm(altered),/checksum/);
assert.throws(()=>unityPackedToOrm(f.png.subarray(0,-10)));
assert.throws(()=>unityPackedToOrm(fixture(true).png),/gamma/);
assert.throws(()=>unityPackedToOrm(writeRgbPng(1,1,Buffer.from([1,2,3]))),/RGBA/);
assert.throws(()=>writeRgbPng(0,1,Buffer.alloc(0)));
assert.deepEqual(orm,unityPackedToOrm(f.png));
console.log('EMBER ORM FIXTURES PASS: all five PNG filters, alpha endpoints without premultiplication, exact channel conversion, CRC/corruption/gamma rejection and determinism.');

const floor=readPng(unityPackedToFloorOrm(f.png));for(let i=0;i<15;i++){const raw=255-f.pixels[i*4+3];assert.deepEqual([...floor.pixels.subarray(i*3,i*3+3)],[f.pixels[i*4+1],140+Math.round(115*raw/255),f.pixels[i*4]]);}assert.equal(floor.pixels[1],255);assert.equal(floor.pixels[4],140);assert.deepEqual(unityPackedToFloorOrm(f.png),unityPackedToFloorOrm(f.png));console.log('EMBER FLOOR MATTE FIXTURE PASS: AO/metal unchanged, exact roughness remap, linear PNG.');
