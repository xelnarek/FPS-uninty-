/* Original UV-aligned packed metallness/occlusion/smoothness authoring.
 * Equations follow checked-in Blender source build_enemy_armor130/142.py,
 * not inferred from sRGB albedo. PNG rows are inverted relative to UV V.
 * R=metallic, G=occlusion, B=0, A=smoothness, linear channels.
 * Run node Art/Blender/build_enemy_packed_surface.js to regenerate.
 */
const fs=require('fs'),path=require('path'),zlib=require('zlib'),crypto=require('crypto');
const root=path.resolve(__dirname,'../..'),out=path.join(root,'Assets/Resources/BlenderEnemies');
const TAU=2*Math.PI, {sin,cos,abs,pow,exp,atan2,sqrt,min,max}=Math;
const clamp=x=>max(0,min(1,x)), crest=(x,n)=>pow(max(0,x),n);
const specs=[
  ['Squid',256,0,.24,.43],['Spider',256,1,.14,.39],['Oracle',512,2,.38,.46],
  ['Veil',512,3,.54,.43],['Tide',512,4,.34,.42],['Centipede',256,5,.31,.39],
  ['Maw',256,6,.23,.42],['Knight',256,7,.50,.47],['KnightGuard',256,8,.61,.48]
];
function masks(u,v,st){
  const a=u*TAU;
  let seam,ridge,engrave,cracks,wear;
  if(st<6){
    const h=[9,6,7,5,8,5][st], tw=[.9,.7,-4.8,1.1,-3.1,.4][st], rows=[5,6,4,4,9,4][st];
    seam=crest(cos(TAU*(rows*v+.18*sin(3*a+st))),12);
    ridge=crest(cos(2*h*a+tw*v*1.7+.55*sin(5*v)),14);
    const zig=crest(cos(TAU*(rows*v+.27*abs(sin(h*a*.5+tw*v)))),25);
    const cut=crest(cos(h*a+tw*v+.54),24)*(.30+.70*pow(sin(Math.PI*v),2));
    engrave=clamp(.65*cut+.35*zig+.30*ridge);
    cracks=crest(sin(31*a+TAU*18*v+sin(5*a)*2.1),36)*crest(sin(19*a-TAU*13*v),7);
    wear=.5+.5*sin(11*a+TAU*7*v)*cos(21*a-TAU*3*v);
    if(st===3){const angle=atan2(sin(a-Math.PI*.5),cos(a-Math.PI*.5));
      const brow=crest(cos(TAU*(2.5*v-.19*abs(angle))),28)*exp(-pow(angle/.95,4))*exp(-pow((v-.63)/.32,4));
      const runes=crest(sin(34*a+TAU*16*v),32)*exp(-pow(angle/.22,4))*exp(-pow((v-.31)/.22,4));engrave=clamp(engrave+.52*brow+.35*runes);}
    if(st===4)wear=clamp(.35*wear+.65*pow(.5+.5*sin(7*a-TAU*4*v+2*sin(3*a)),3));
  } else {
    let edge,scratch;
    if(st===6){
      seam=crest(cos(TAU*(6*v+.12*cos(4*a))),15);
      scratch=crest(sin(47*a+TAU*13*v+cos(8*a)),25);
      edge=crest(cos(8*a+1.6*sin(v*TAU)+.58),19);
      engrave=crest(cos(TAU*(6*v+.32*abs(sin(4*a)))),25);
    }else if(st===7){
      seam=crest(cos(TAU*(5*v+.18*abs(sin(2*a)))),16);
      scratch=crest(sin(57*a-TAU*25*v+sin(5*a)),26);
      edge=crest(cos(10*a+4*v),28);
      engrave=crest(sin(14*a+TAU*9*v+2*sin(3*a)),20);
    }else{
      const x=2*u-1,y=2*v-1,rad=sqrt(x*x+y*y),theta=atan2(y,x);
      seam=crest(cos(TAU*4.8*rad),18);
      scratch=crest(sin(28*theta+TAU*11*rad),24);
      edge=crest(cos(10*theta),22);
      engrave=crest(cos(24*theta+TAU*3.5*rad),22)*exp(-pow((rad-.72)/.28,4));
    }
    engrave=clamp(.65*edge+.36*engrave+.29*scratch);ridge=edge;
    cracks=crest(sin(41*a+TAU*15*v)*cos(31*a-TAU*14*v),8);
    wear=.5+.5*sin(11*a-TAU*3*v);
  }
  return {seam,ridge,engrave,cracks,wear};
}
function crc32(buf){let c=0xffffffff;for(const b of buf){c^=b;for(let i=0;i<8;i++)c=(c>>>1)^((c&1)?0xedb88320:0);}return (c^0xffffffff)>>>0;}
function chunk(type,data){const key=Buffer.from(type),b=Buffer.alloc(12+data.length);b.writeUInt32BE(data.length);key.copy(b,4);data.copy(b,8);b.writeUInt32BE(crc32(Buffer.concat([key,data])),8+data.length);return b;}
function png(size,raw){const h=Buffer.alloc(13);h.writeUInt32BE(size,0);h.writeUInt32BE(size,4);h[8]=8;h[9]=6;return Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),chunk('IHDR',h),chunk('IDAT',zlib.deflateSync(raw,{level:9})),chunk('IEND',Buffer.alloc(0))]);}
const report=[];
for(const [name,n,st,metal,gloss] of specs){
  const raw=Buffer.alloc(n*(n*4+1)),lo=[255,255,255,255],hi=[0,0,0,0],sum=[0,0,0,0];
  for(let y=0;y<n;y++)for(let x=0;x<n;x++){
    const {seam,ridge,engrave,cracks,wear}=masks(x/n,(n-1-y)/n,st);
    const organic=st===0||st===1||st===5||st===6;
    const wornMetal=metal*(1-.32*wear)-.31*seam-.20*cracks;
    // Raised inlays are polished; deep joints and oxidized pits are matte.
    const m=clamp(wornMetal+(organic?.62:.47)*engrave+.05*ridge);
    const ao=clamp(.96-.43*seam-.26*cracks-.09*ridge);
    const smooth=clamp(gloss+.31*engrave+.07*ridge-.23*seam-.12*wear-.13*cracks);
    const rgba=[m,ao,0,smooth].map(k=>Math.round(k*255)),offset=y*(n*4+1)+1+x*4;
    for(let i=0;i<4;i++){raw[offset+i]=rgba[i];lo[i]=min(lo[i],rgba[i]);hi[i]=max(hi[i],rgba[i]);sum[i]+=rgba[i];}
  }
  const bytes=png(n,raw),file=name+'Packed.png';fs.writeFileSync(path.join(out,file),bytes);
  const old=fs.readFileSync(path.join(out,name+'Plating.jpg.meta'),'utf8');
  const guid=crypto.createHash('sha256').update('ember-pbr-surface-v157:'+name).digest('hex').slice(0,32);
  fs.writeFileSync(path.join(out,file+'.meta'),old.replace(/guid: [0-9a-f]{32}/,'guid: '+guid).replace('sRGBTexture: 1','sRGBTexture: 0').replaceAll(/maxTextureSize: (512|1024)/g,'maxTextureSize: '+n).replace(/alphaUsage: \d/,'alphaUsage: 1').replace(/alphaIsTransparency: \d/,'alphaIsTransparency: 0'));
  if(lo[0]>=hi[0]||lo[1]>=hi[1]||lo[3]>=hi[3]||lo[1]<40||hi[3]>245)throw Error('flat or invalid atlas '+name);
  report.push({name,dimensions:[n,n],channelMin:lo,channelMax:hi,channelMean:sum.map(s=>+(s/n/n).toFixed(2)),bytes:bytes.length,sha256:crypto.createHash('sha256').update(bytes).digest('hex')});
}
fs.writeFileSync(path.join(__dirname,'enemy_packed_surface_report.json'),JSON.stringify(report,null,2)+'\n');
console.log('EMBER PACKED TEXTURES PASS',report.length,'nine UV-aligned RGBA maps,',report.reduce((a,b)=>a+b.bytes,0),'PNG bytes');
