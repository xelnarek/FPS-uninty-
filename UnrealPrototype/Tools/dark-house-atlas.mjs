// Sixteen swatches used by the Blender generator. Keep UV interiors away from seams.
import fs from 'node:fs';
import {writeRgbPng} from './png-orm.mjs';
const colors=['23222c','334467','93a6b8','e9ac45','461327','b01e32','68381f','bc723a','fce5b5','0b090f','24deca','ffb331','ecac8e','240f38','502460','9a3550'];
const width=1024,height=128;
const albedo=Buffer.alloc(width*height*3),normal=Buffer.alloc(albedo.length);
for(let y=0;y<height;y++)for(let x=0;x<width;x++){
 const tile=Math.floor(x*16/width);
 const i=(y*width+x)*3;
 const grain=Math.sin(x*.71+y*13)*Math.cos(x*7-y*.28);
 const thread=Math.sin(y*1.52+x*.07);
 const metal=tile>=1&&tile<=3;
 const gain=1+.04*grain+(metal?.06*thread:.027*Math.cos(x*1.13-y*.3));
 for(let k=0;k<3;k++)albedo[i+k]=Math.min(255,Math.round(parseInt(colors[tile].slice(2*k,2*k+2),16)*gain));
 normal[i]=128+grain*5;normal[i+1]=128+thread*(metal?3:6);normal[i+2]=255;
}
for(const [name,data] of [['Albedo',albedo],['Normal',normal]]){
 fs.writeFileSync(new URL('../SourceAssets/DarkHouse/'+name+'.png',import.meta.url),writeRgbPng(width,height,data));
}
