import { createServer } from 'vite';
import { readFileSync, writeFileSync } from 'node:fs';
import { performance } from 'node:perf_hooks';
import os from 'node:os';

// Source-only benchmark. Optional --compare uses the audit's preserved source;
// never builds, packages, or installs an Android application.
const server=await createServer({configFile:false,server:{middlewareMode:true},appType:'custom'});
try {
  const versions=process.argv.includes('--compare')
    ? [['before','/artifacts/performance-before/document.ts'],['after','/src/document.ts']]
    : [['current','/src/document.ts']];
  const results=[];
  for(const [version,path] of versions) {
    const {convertDocument}=await server.ssrLoadModule(path);
    for(const name of ['sample_plan.pdf','sample_scan.pdf','geometry-fixture.pdf']) {
      const bytes=readFileSync('samples/'+name),times=[];
      let output;
      for(let i=0;i<6;i++) {
        const start=performance.now(); output=convertDocument(bytes,()=>{});
        if(i) times.push(performance.now()-start);
      }
      times.sort((a,b)=>a-b);
      results.push({version,name,medianMs:times[2],maxMs:times[4],entities:output.entities,dxfBytes:output.bytes.length});
    }
  }
  const report={environment:`${os.type()} ${os.release()}; ${process.version}; MuPDF WASM, five timed conversions after one warm-up`,results};
  writeFileSync('../artifacts/perf-accuracy-pdf-benchmark.json',JSON.stringify(report,null,2));
  console.log(JSON.stringify(report,null,2));
} finally { await server.close(); }
