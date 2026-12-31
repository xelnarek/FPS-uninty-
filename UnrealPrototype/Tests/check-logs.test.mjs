import assert from 'node:assert/strict';
import test from 'node:test';
import {inspect} from '../Tools/check-logs.mjs';

test('normal SM6 activity is not a failure or proof of completion',()=>{
  const text='LogShaderCompilers: Display: 312 shaders left to compile for PCD3D_SM6';
  assert.deepEqual(inspect(text),{findings:[],progress:text,startupDiagnostics:[]});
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
const startup = 'LogInit: Command Line: -ExecutePythonScript="D:/test/Content/Python/import_ember.py"\nLogTemp: UE::UnifiedErrorTest::Empty\n';
const known = 'LogAutomationTest: Error: Condition failed\n';
const init = 'LogEngine: Initializing Engine...\n';
assert.equal(inspect(startup+known.repeat(16)+init).findings.length,0);
assert.equal(inspect(startup+known.repeat(16)+init).startupDiagnostics.length,16);
assert.equal(inspect(startup+known.repeat(17)+init).findings.length,1);
assert.equal(inspect(startup+init+known).findings.length,1);
assert.equal(inspect(known+init).findings.length,1);
assert.equal(inspect(startup+'LogAutomationTest: Error: Actual failure\n'+init).findings.length,1);
assert.equal(inspect(startup+'LogPython: Error: failed asset\n'+init).findings.length,1);
console.log('EMBER LOG STARTUP SCOPE PASS');
test('native material fallback is an error, even with a later READY marker',()=>{
  const result=inspect('LogMaterial: Warning: Material /Game/Ember/M missing usage flag Nanite! Default Material will be used in game.\nEMBER ABYSS ART READY');
  assert.equal(result.findings.length,1); assert.equal(result.findings[0].category,'shader');
});
