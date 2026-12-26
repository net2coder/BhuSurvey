import { expect, it } from 'vitest';
import * as mupdf from 'mupdf';
import { extractPage } from '../src/pdf';
import { traceRaster } from '../src/raster';
import { writeDxf } from '../src/dxf';
import type { Options } from '../src/model';

const options: Options = { format:'dwg', unit:'ft', denominator:1, raster:'auto', threshold:230 };
function extract(content: string) {
  const doc=new mupdf.PDFDocument();
  try {
    doc.insertPage(-1,doc.addPage([0,0,100,100],0,doc.newDictionary(),content));
    return extractPage(doc,0,options);
  } finally { doc.destroy(); }
}
it('keeps separate nearby strokes and preserves their source order',()=> {
  const result=extract('10 10 m 30 10 l S 10 10.0001 m 30 10.0001 l S 10 10 m 30 10 l S');
  expect(result.entities).toHaveLength(3);
  const points=result.entities.map(e=>e.type==='polyline'?e.points:[]);
  expect(points[0]).toEqual(points[2]);
  expect(points[1][0][1]).not.toBe(points[0][0][1]);
});
it('preserves a short explicit closing segment after a cubic',()=> {
  const result=extract('10 10 m 20 10 20 20 10 10.0001 c h S');
  expect(result.entities.map(e=>e.type)).toEqual(['spline','polyline']);
  const end=result.entities[1];
  expect(end.type==='polyline' && end.points[0][1]).not.toBe(90);
  expect(end.type==='polyline' && end.points[1]).toEqual([10,90]);
});
it('exports original cubic control points as a clamped CAD spline',()=> {
  const result=extract('1 0 m 1 .55228475 .55228475 1 0 1 c S');
  expect(result.entities).toHaveLength(1);
  const e=result.entities[0]; expect(e.type).toBe('spline');
  if(e.type!=='spline') throw Error('Missing source cubic');
  expect(e.points[0]).toEqual([1,100]); expect(e.points[3]).toEqual([0,99]);
  const dxf=new TextDecoder().decode(writeDxf(result,options));
  expect(dxf).toContain('0\nSPLINE\n'); expect(dxf).not.toContain('0\nARC\n'); expect(dxf).not.toContain('0\nCIRCLE\n');
});
it('keeps two-pixel strokes instead of filtering short features',()=> {
  const pixels=new Uint8Array(20*20).fill(255); pixels[5*20+5]=pixels[5*20+6]=0;
  const result=traceRaster(pixels,20,20,1,20,20);
  expect(result).toHaveLength(1);
  expect(result[0]).toMatchObject({type:'polyline',points:[[5.5,5.5],[6.5,5.5]],closed:false});
});
it('keeps a one-pixel bend in an open trace without smoothing it away',()=> {
  const pixels=new Uint8Array(20*20).fill(255);
  for(let x=3;x<=8;x++) pixels[5*20+x]=0;
  for(let x=9;x<=15;x++) pixels[6*20+x]=0;
  const result=traceRaster(pixels,20,20,1,20,20);
  expect(result).toHaveLength(1);
  expect(result[0]).toMatchObject({type:'polyline',points:[[3.5,5.5],[8.5,5.5],[9.5,6.5],[15.5,6.5]],closed:false});
});
