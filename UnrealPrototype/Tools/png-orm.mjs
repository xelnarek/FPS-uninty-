import zlib from 'node:zlib';
const signature=Buffer.from([137,80,78,71,13,10,26,10]);
const maxPixels=4096*4096;
const table=Uint32Array.from({length:256},(_,i)=>{let c=i;for(let j=0;j<8;j++)c=c&1?0xedb88320^(c>>>1):c>>>1;return c>>>0;});
function crc(b){let c=0xffffffff;for(const x of b)c=table[(c^x)&255]^(c>>>8);return (c^0xffffffff)>>>0;}
function chunk(name,data){const header=Buffer.alloc(8);header.writeUInt32BE(data.length);header.write(name,4,'ascii');const tail=Buffer.alloc(4);tail.writeUInt32BE(crc(Buffer.concat([header.subarray(4),data])));return Buffer.concat([header,data,tail]);}
function paeth(a,b,c){const p=a+b-c,pa=Math.abs(p-a),pb=Math.abs(p-b),pc=Math.abs(p-c);return pa<=pb&&pa<=pc?a:pb<=pc?b:c;}
export function readPng(buf){
 if(!buf.subarray(0,8).equals(signature))throw Error('PNG signature');
 let width,height,channels,ended=false,parts=[], colorChunks=[];
 for(let pos=8;pos<buf.length;){
  if(pos+12>buf.length)throw Error('Truncated PNG');
  const n=buf.readUInt32BE(pos),name=buf.toString('ascii',pos+4,pos+8),end=pos+8+n;
  if(end+4>buf.length||crc(buf.subarray(pos+4,end))!==buf.readUInt32BE(end))throw Error('PNG chunk checksum/length');
  const data=buf.subarray(pos+8,end);pos=end+4;
  if(name==='IHDR'){
   if(width!==undefined||n!==13)throw Error('PNG IHDR');
   width=data.readUInt32BE(0);height=data.readUInt32BE(4);channels=data[9]===6?4:data[9]===2?3:0;
   if(!width||!height||width*height>maxPixels||data[8]!==8||!channels||data[10]||data[11]||data[12])throw Error('Only RGB/RGBA8 non-interlaced PNG');
  }else if(name==='IDAT'){if(!width)throw Error('PNG missing header');parts.push(data);}
  else if(name==='IEND'){if(n!==0||pos!==buf.length)throw Error('PNG invalid end');ended=true;break;}
  else if(['gAMA','sRGB','iCCP','cHRM','cICP','tRNS'].includes(name))colorChunks.push(name);
  else if((name.charCodeAt(0)&32)===0)throw Error('Unsupported critical PNG chunk '+name);
 }
 if(!ended||!parts.length)throw Error('PNG incomplete');
 const stride=width*channels,expected=height*(stride+1),raw=zlib.inflateSync(Buffer.concat(parts),{maxOutputLength:expected});
 if(raw.length!==expected)throw Error('PNG scanline length');
 const pixels=Buffer.alloc(height*stride);
 for(let y=0;y<height;y++){
  const filter=raw[y*(stride+1)];if(filter>4)throw Error('Invalid PNG filter');
  for(let x=0;x<stride;x++){
   const k=y*stride+x,a=x>=channels?pixels[k-channels]:0,b=y?pixels[k-stride]:0,c=y&&x>=channels?pixels[k-stride-channels]:0;
   const predict=filter===1?a:filter===2?b:filter===3?Math.floor((a+b)/2):filter===4?paeth(a,b,c):0;
   pixels[k]=(raw[y*(stride+1)+x+1]+predict)&255;
  }
 }
 return {width,height,channels,pixels,colorChunks};
}
export function writeRgbPng(width,height,pixels){
 if(!Number.isInteger(width)||!Number.isInteger(height)||width<1||height<1||width*height>maxPixels||pixels.length!==width*height*3)throw Error('RGB image dimensions');
 const header=Buffer.alloc(13);header.writeUInt32BE(width);header.writeUInt32BE(height,4);header[8]=8;header[9]=2;
 const stride=width*3,raw=Buffer.alloc(height*(stride+1));
 for(let y=0;y<height;y++){raw[y*(stride+1)]=1;for(let x=0;x<stride;x++){const k=y*stride+x;raw[y*(stride+1)+x+1]=(pixels[k]-(x>=3?pixels[k-3]:0))&255;}}
 return Buffer.concat([signature,chunk('IHDR',header),chunk('IDAT',zlib.deflateSync(raw,{level:9})),chunk('IEND',Buffer.alloc(0))]);
}
function packedToOrm(buf,floorMatte){
 const image=readPng(buf);
 if(image.channels!==4||image.colorChunks.length)throw Error('Expected raw linear RGBA Unity packed mask without gamma/alpha transforms');
 const out=Buffer.alloc(image.width*image.height*3);
 // Authored source: R metal, G AO, B unused, A smoothness. Alpha is data.
 for(let i=0,j=0;i<image.pixels.length;i+=4,j+=3){out[j]=image.pixels[i+1];const raw=255-image.pixels[i+3];out[j+1]=floorMatte?140+Math.round(115*raw/255):raw;out[j+2]=image.pixels[i];}
 return writeRgbPng(image.width,image.height,out);
}
export function unityPackedToOrm(buf){return packedToOrm(buf,false);}
// Only the arena floor uses a deliberate matte treatment. AO and metallic remain exact.
export function unityPackedToFloorOrm(buf){return packedToOrm(buf,true);}
