import assert from 'node:assert/strict';
import test from 'node:test';
import {inspect} from '../Tools/check-logs.mjs';

test('normal SM6 activity is not a failure or proof of completion',()=>{
  const text='LogShaderCompilers: Display: 312 shaders left to compile for PCD3D_SM6';
  assert.deepEqual(inspect(text),{findings:[],progress:text});
});
test('a later success marker cannot hide failed material, importer, UBT or memory errors',()=>{
  const result=inspect([
    'LogMaterial: Warning: Failed to compile Material /Game/Ember/M for platform PCD3D_SM6, Default Material will be used in game.',
    'LogPython: Error: RuntimeError: Stale generated import',
    'EmberArena.cpp(518): error C3535: cannot deduce type',
    'Out of video memory trying to allocate a rendering resource',
    'LogTemp: Display: EMBER UE IMPORT READY'
  ].join('\r\n'));
  assert.deepEqual(result.findings.map(x=>[x.line,x.category]),[[1,'shader'],[2,'import'],[3,'build'],[4,'memory']]);
});
