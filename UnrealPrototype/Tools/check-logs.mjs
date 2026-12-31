// Read-only log triage. No editor, UBT, cache creation or QA evidence writes.
import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';

const rules = [
  ['memory', /out of (?:video )?memory|ran out of memory|GPU crashed|DXGI_ERROR_DEVICE_(?:HUNG|REMOVED)/i],
  ['shader', /failed to compile (?:global )?(?:material|shader)|missing usage flag .*default material will be used|shader compilation failures? (?:are fatal|encountered)|shadercompileworker (?:crashed|failed)|(?:LogShader\w*|LogMaterial|LogD3D12RHI):\s*(?:Error|Fatal):|\.us[fh]\b.*\berror\b/i],
  ['import', /Log(?:Python|Interchange\w*|AssetTools|StaticMesh|EditorAssetSubsystem):\s*(?:Error|Fatal):|failed to import\b|traceback \(most recent call last\)|(?:failed to load|can.t find file).*\/Game\/Ember\//i],
  ['build', /\b(?:fatal )?error (?:C|CS|LNK|MSB|UBT)\d+\b|\berror:\s+.*(?:SDK|toolchain|UnrealHeaderTool)|Result:\s*Failed|##PlatformValidate:\s+Win64\s+INVALID/i],
  ['engine', /Fatal error:|Assertion failed:|Ensure condition failed:|Log\w+:\s*(?:Error|Fatal):|EMBER (?:NATIVE SMOKE FAIL|BENCH INVALID|.*IMPORT REQUIRED)/i]
];

export function inspect(contents) {
  const findings = [], startupDiagnostics = [];
  // The installed UE5.9 editor's startup self-test emits exactly this generic
  // LogAutomationTest message before engine initialization in real successful
  // Python import logs. Keep it visible, but do not classify it as a failed
  // Ember import unless it falls outside this narrowly verified context.
  const importLaunch = /-ExecutePythonScript=[^\r\n]*import_ember\.py/i.test(contents);
  let progress, beforeEngineInit = true, selfTestSeen = false;
  for (const [index, line] of contents.split(/\r?\n/).entries()) {
    if (/LogEngine: Initializing Engine\.\.\./.test(line)) beforeEngineInit=false;
    if (beforeEngineInit && /UE::UnifiedErrorTest::Empty/.test(line)) selfTestSeen=true;
    const knownStartup = importLaunch && beforeEngineInit && selfTestSeen &&
      startupDiagnostics.length < 16 && /LogAutomationTest: Error: Condition failed\s*$/.test(line);
    if (knownStartup) startupDiagnostics.push({line:index+1,message:line.trim().slice(0,600)});
    const rule = knownStartup?null:rules.find(([, pattern]) => pattern.test(line));
    if (rule) findings.push({line:index+1, category:rule[0], message:line.trim().slice(0,600)});
    if (/EMBER (UE IMPORT|MATERIAL READY|NATIVE SMOKE|BENCH RESULT)|LogShaderCompilers:|Result: Succeeded/i.test(line)) {
      progress = line.trim().slice(0,300);
    }
  }
  return {findings, progress, startupDiagnostics};
}

function scan(file) {
  const bytes = fs.readFileSync(file);
  const {findings, progress, startupDiagnostics} = inspect(bytes.toString(bytes[0]===255 && bytes[1]===254?'utf16le':'utf8'));
  console.log(file, findings.length, 'error signals');
  if(startupDiagnostics.length)console.log('Known pre-initialization editor self-test diagnostics:',startupDiagnostics.length);
  for (const item of findings.slice(0,10)) console.log(item.category, item.line, item.message);
  if (progress) console.log('Last marker:', progress);
  return findings.length > 0;
}

if (process.argv[1] && path.resolve(process.argv[1])===fileURLToPath(import.meta.url)) {
  let files = process.argv.slice(2);
  if (!files.length) {
    const root = fileURLToPath(new URL('../Saved/',import.meta.url));
    for (const sub of ['Logs','EmberQA']) {
      const dir = path.join(root,sub);
      if (!fs.existsSync(dir)) {console.warn('Missing',dir); continue;}
      for (const entry of fs.readdirSync(dir,{withFileTypes:true})) {
        if (entry.isFile() && /\.log$/i.test(entry.name)) files.push(path.join(dir,entry.name));
        if (sub==='EmberQA' && entry.isDirectory()) {
          const run = path.join(dir,entry.name);
          for (const name of fs.readdirSync(run)) if (/\.log$/i.test(name)) files.push(path.join(run,name));
        }
      }
    }
    if (process.env.LOCALAPPDATA) files.push(path.join(process.env.LOCALAPPDATA,'UnrealBuildTool','Log.txt'));
  }
  if (!files.length) {console.error('No logs available');process.exitCode=2;}
  for (const file of files) {
    try { if (scan(file)) process.exitCode ||= 1; }
    catch (e) {console.error(e.message);process.exitCode=2;}
  }
}
