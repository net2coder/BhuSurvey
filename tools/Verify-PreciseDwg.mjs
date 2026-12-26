import fs from 'node:fs';
import assert from 'node:assert/strict';
import path from 'node:path';

// LibreDWG JSON rounds numeric output. Compare its independent decoding against
// source DXF at 1e-12 drawing feet, separately from exact managed DWG read-back.
const reports=[];
const output=process.env.BHUSURVEY_TEST_ARTIFACTS??'artifacts';
for(const name of ['plan','scan','multipage']) {
  const lines=fs.readFileSync(`tests/Fixtures/OfflineConversion/offline-precise-${name}.dxf`,'utf8').trimEnd().split(/\r?\n/);
  const pairs=[]; for(let i=0;i<lines.length;i+=2) pairs.push([Number(lines[i]),lines[i+1]]);
  const source=[]; let entities=false,record;
  for(let i=0;i<pairs.length;i++) {
    const [code,value]=pairs[i];
    if(code===0&&value==='SECTION') entities=pairs[i+1]?.[1]==='ENTITIES';
    if(!entities) continue;
    if(code===0) {
      if(record) source.push(record);
      record=value==='SECTION'||value==='ENDSEC'?undefined:[];
      if(value==='ENDSEC') entities=false;
    }
    record?.push([code,value]);
  }
  const decoded=JSON.parse(fs.readFileSync(path.join(output,`perf-accuracy-${name}-libredwg.json`),'utf8'));
  assert.equal(decoded.HEADER.INSUNITS,2);
  const actual=new Map(decoded.OBJECTS.filter(o=>o.entity&&o.entmode===2&&!['BLOCK','ENDBLK','SEQEND'].includes(o.entity)).map(o=>[o.handle[2],o]));
  assert.equal(actual.size,source.length);
  let compared=0,maxError=0;
  const number=(a,b)=> {
    assert.ok(Number.isFinite(a)&&Number.isFinite(b));
    const error=Math.abs(a-b); maxError=Math.max(maxError,error); compared++;
    assert.ok(error<=1e-12,`${name}: ${a} != ${b}`);
  };
  for(const entry of source) {
    const get=(code,fallback=0)=>Number(entry.find(p=>p[0]===code)?.[1]??fallback);
    const string=code=>entry.find(p=>p[0]===code)?.[1]??'';
    const object=actual.get(parseInt(string(5),16)); assert.ok(object); assert.equal(object.entity,string(0));
    const point=(code,p)=> { number(get(code),p[0]); number(get(code+10),p[1]); number(get(code+20),p[2]??0); };
    switch(object.entity) {
      case 'LINE': point(10,object.start); point(11,object.end); break;
      case 'LWPOLYLINE': {
        const x=entry.filter(p=>p[0]===10).map(p=>Number(p[1])),y=entry.filter(p=>p[0]===20).map(p=>Number(p[1]));
        assert.equal(x.length,object.points.length); assert.equal(Boolean(get(70)&1),Boolean(object.flag&512));
        for(let i=0;i<x.length;i++) { number(x[i],object.points[i][0]); number(y[i],object.points[i][1]); }
        break;
      }
      case 'SPLINE': {
        assert.equal(get(71),object.degree);
        const x=entry.filter(p=>p[0]===10).map(p=>Number(p[1])),y=entry.filter(p=>p[0]===20).map(p=>Number(p[1])),z=entry.filter(p=>p[0]===30).map(p=>Number(p[1]));
        assert.equal(x.length,object.ctrl_pts.length);
        for(let i=0;i<x.length;i++) { number(x[i],object.ctrl_pts[i].x); number(y[i],object.ctrl_pts[i].y); number(z[i],object.ctrl_pts[i].z); }
        assert.deepEqual(entry.filter(p=>p[0]===40).map(p=>Number(p[1])),object.knots);
        break;
      }
      case 'TEXT': {
        point(10,object.ins_pt); number(get(40),object.height);
        assert.equal(string(1).replace(/\\U\+([0-9a-f]{4})/gi,(_,v)=>String.fromCharCode(parseInt(v,16))),object.text_value);
        break;
      }
      default: throw Error('Unverified fixture entity: '+object.entity);
    }
  }
  reports.push({name,reader:decoded.created_by,entities:source.length,coordinatesCompared:compared,maxAbsoluteErrorFeet:maxError,toleranceFeet:1e-12});
}
fs.writeFileSync(path.join(output,'perf-accuracy-independent-verification.json'),JSON.stringify(reports,null,2));
console.log(JSON.stringify(reports,null,2));
