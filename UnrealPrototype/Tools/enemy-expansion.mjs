// Selective imports from user repository fc0b777. No terrain/relic/workflow dependencies.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import assert from 'node:assert/strict';
import {readPng} from './png-orm.mjs';
export const expansionRoot='UnrealPrototype/SourceAssets/Expansion/';
export const expansionMeshes=[
 {name:'SM_CinderGolem',file:'CinderGolem.bytes',vertices:5328,sourceTriangles:6744,degenerateRemoved:55,triangles:6689,sha256:'81d10f3a630f82ed24d73bf4d07fae19fca93d5b77a8c5c515fecd706b4ad0d3'},
 {name:'SM_AshWisp',file:'AshWisp.bytes',vertices:4320,sourceTriangles:5440,degenerateRemoved:91,triangles:5349,sha256:'7537ae848c9662e16d99ba42ec1de8ea1620c292be7141d696c9d28fcc08382d'}
];
export const expansionTextures=[
 {role:'base',file:'ExpansionEnemy_Albedo.png',sha256:'a7eabd539f298ac17639778c52c633f927c186fa50a46d5a5b2f866ea9d6c5a8',encoding:'sRGB RGBA8'},
 {role:'normal',file:'ExpansionEnemy_Normal.png',sha256:'0bc2645afb25841734744d2b3488cee56baa7e39dcd08eb6661a51c0b65dee18',encoding:'linear RGBA8 tangent normal'},
 {role:'orm',file:'ExpansionEnemy_Packed.png',sha256:'e8bf841fab29b242a4d4767cd8d5f247f0cf8bc4bd195d67ede82432ea4abc84',encoding:'linear RGBA8, R metal G AO B unused A smoothness'}
];
const digest=b=>crypto.createHash('sha256').update(b).digest('hex');
export function verifyEnemySources(source){
 const provenance=JSON.parse(fs.readFileSync(source(expansionRoot+'provenance.json'),'utf8'));
 assert.equal(provenance.sourceCommit,'fc0b777f22c12611cda8200588981209df9890f4');
 assert.equal(provenance.generatorBlob,'c33e389945b1fdbbe3005b42e2077a15f68da218');
 assert.deepEqual(provenance.meshes,expansionMeshes);assert.deepEqual(provenance.textures,expansionTextures);
 for(const item of expansionMeshes){
  const b=fs.readFileSync(source(expansionRoot+item.file));
  assert.equal(digest(b),item.sha256);assert.equal(b.subarray(0,4).toString('ascii'),'RCW1');
  assert.equal(b.readUInt32LE(4),item.vertices);assert.equal(b.readUInt32LE(8),item.sourceTriangles*3);
  assert.equal(b.length,12+item.vertices*32+item.sourceTriangles*6);
 }
 for(const item of expansionTextures){
  const b=fs.readFileSync(source(expansionRoot+item.file));assert.equal(digest(b),item.sha256);
  const png=readPng(b);assert.deepEqual([png.width,png.height,png.channels],[1024,1024,4]);
  assert.equal(png.colorChunks.length,0);
 }
 console.log('EMBER ENEMY EXPANSION SOURCE PASS: two pinned RCW1 blobs, three pinned RGBA8 maps');
}

// Original coherent Gothic redesign; original fc0 baseline preserved and separately validated.
export const gothicThrallsRoot='UnrealPrototype/SourceAssets/ExpansionDetail/';
export const gothicThrallsMeshes=[{"name":"SM_CinderGolem","file":"CinderGolem.bytes","vertices":6366,"sourceTriangles":9316,"degenerateRemoved":0,"triangles":9316,"closed_edges":13974,"components":55,"sourceBounds":[[-0.9100000262260437,0.9100000262260437],[-0.019999980926513672,3.4700803756713867],[-1.769415259361267,1.769415259361267]],"sha256":"5d8652a3326a73374023c91eaa184e97592dd2f77e2d795cf3e217bb2acfbd67"},{"name":"SM_AshWisp","file":"AshWisp.bytes","vertices":9056,"sourceTriangles":14034,"degenerateRemoved":0,"triangles":14034,"closed_edges":21051,"components":58,"sourceBounds":[[-0.6839120984077454,0.6839120984077454],[-0.6193094849586487,2.8550000190734863],[-1.0499999523162842,1.0500000715255737]],"sha256":"c3638d12e8b03b35851769f8d0f455337e4b94ba640ab686364bac54dfeee04c"}];
export const gothicThrallsTextures=[{"role":"base","file":"ThrallAlbedo.jpg","width":2048,"height":2048,"sha256":"b2d51bb8bb1012c9a80786672d2a5811cb01a8cce300af70eac389dcbf116fa5","encoding":"sRGB JPEG"},{"role":"normal","file":"ThrallNormal.png","width":1024,"height":1024,"sha256":"7dd556e128261d10b365a442f2c0048f01bc1691d0f2c74e27499777d8cd0e6a","encoding":"linear RGB8 tangent normal"},{"role":"orm","file":"ThrallPacked.png","width":1024,"height":1024,"sha256":"9d3f7d4d4fdf9f463d12c7b0e225de0b96e52945e94090cc34e7a83a52714a8f","encoding":"linear RGBA8, R metal G AO B unused A smoothness"}];

export function verifyGothicThralls(source){
 const proof=JSON.parse(fs.readFileSync(source(gothicThrallsRoot+'provenance.json'),'utf8'));
 assert.equal(proof.schema,'ember.original-gothic-thralls.v1');
 assert.equal(proof.baselineCommit,'4c67502f0e80ac629880942ca358ab7e48d61b3d');
 assert.equal(proof.rejectedCodexReference,'3a1cb190851ec95498962bfe11d7b2e7cb8e77e5');
 assert.deepEqual(proof.meshes,gothicThrallsMeshes);assert.deepEqual(proof.textures,gothicThrallsTextures);
 for(const item of gothicThrallsMeshes){
  const b=fs.readFileSync(source(gothicThrallsRoot+item.file));
  assert.equal(digest(b),item.sha256);assert.equal(b.subarray(0,4).toString('ascii'),'RCW1');
  assert.equal(b.readUInt32LE(4),item.vertices);assert.equal(b.readUInt32LE(8),item.sourceTriangles*3);
  assert.equal(b.length,12+item.vertices*32+item.sourceTriangles*6);
  const old=fs.readFileSync(source(expansionRoot+item.file));
  function bounds(bytes){const count=bytes.readUInt32LE(4),lo=[Infinity,Infinity,Infinity],hi=[-Infinity,-Infinity,-Infinity];for(let i=0;i<count;i++)for(let k=0;k<3;k++){const x=bytes.readFloatLE(12+i*32+k*4);lo[k]=Math.min(lo[k],x);hi[k]=Math.max(hi[k],x);}return lo.map((x,k)=>[x,hi[k]]);}
  assert.deepEqual(bounds(b),item.sourceBounds);assert.deepEqual(bounds(b),bounds(old));
 }
 for(const item of gothicThrallsTextures){
  const b=fs.readFileSync(source(gothicThrallsRoot+item.file));assert.equal(digest(b),item.sha256);
  if(item.role==='base'){assert.equal(b[0],255);assert.equal(b[1],216);}
  else{const png=readPng(b);assert.deepEqual([png.width,png.height,png.channels],[item.width,item.height,item.role==='normal'?3:4]);assert.equal(png.colorChunks.length,0);}
 }
 console.log('EMBER GOTHIC THRALLS SOURCE PASS: exact original envelopes and original PBR maps');
}
