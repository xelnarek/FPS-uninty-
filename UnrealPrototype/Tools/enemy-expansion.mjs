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
