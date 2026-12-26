import { describe, it, expect } from 'vitest';
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { convertDocument, offsetEntity } from '../src/document';
import * as mupdf from 'mupdf';
import { createClipNestingPdf } from './fixtures/clip-nesting.mjs';
mkdirSync('artifacts', { recursive: true });
describe('BhuSurvey offline document adapter', () => {
  it('converts recoverable marked-content/clip nesting and retains the actual MuPDF warning', () => {
    const result = convertDocument(createClipNestingPdf(), () => {});
    expect(result.entities).toBe(2);
    expect(result.pageCounts).toEqual([2]);
    expect(result.warnings.some(x => x.includes('invalid marked content sequence / clip nesting'))).toBe(true);
    writeFileSync('artifacts/offline-clip-nesting.dxf', result.bytes);
    writeFileSync('artifacts/offline-clip-nesting.json', JSON.stringify({ ...result, bytes: undefined }, null, 2));
    const clean = convertDocument(readFileSync('samples/sample_plan.pdf'), () => {});
    expect(clean.warnings.some(x => x.includes('invalid marked content sequence'))).toBe(false);
  });
  it('keeps blank page spacing, reports it, and rejects an entirely blank PDF', () => {
    const pdf = new mupdf.PDFDocument();
    try {
      pdf.insertPage(-1, pdf.addPage([0, 0, 300, 200], 0, pdf.newDictionary(), ''));
      let buffer = pdf.saveToBuffer();
      try { expect(() => convertDocument(buffer.asUint8Array(), () => {})).toThrow('No editable geometry'); }
      finally { buffer.destroy(); }
      pdf.insertPage(-1, pdf.addPage([0, 0, 300, 200], 0, pdf.newDictionary(), '10 10 m 200 100 l S'));
      buffer = pdf.saveToBuffer();
      try {
        const result = convertDocument(buffer.asUint8Array(), () => {});
        expect(result.pages).toBe(2); expect(result.pageCounts).toEqual([0, 1]);
        expect(result.warnings.some(x => x.startsWith('Page 1: no editable geometry'))).toBe(true);
        expect(new TextDecoder().decode(result.bytes)).toContain('PAGE_002_');
      } finally { buffer.destroy(); }
    } finally { pdf.destroy(); }
  });
  for (const [name, file, scanned, pages] of [
    ['plan', 'sample_plan.pdf', false, 2],
    ['scan', 'sample_scan.pdf', true, 1],
    ['multipage', 'geometry-fixture.pdf', false, 2],
  ] as const) {
    it(`converts the actual ${name} PDF to a complete drawing in feet`, () => {
      const stages: number[] = [];
      const result = convertDocument(readFileSync('samples/' + file), (_, fraction) => stages.push(fraction));
      expect(result.pages).toBe(pages); expect(result.raster).toBe(scanned);
      expect(result.entities).toBeGreaterThan(0);
      expect(result.pageCounts.reduce((a, b) => a + b, 0)).toBe(result.entities);
      const dxf = new TextDecoder().decode(result.bytes);
      expect(dxf).toContain('9\n$INSUNITS\n70\n2\n');
      expect(dxf).toContain('PAGE_001_');
      if (pages > 1) expect(dxf).toContain('PAGE_002_');
      expect(stages.at(-1)).toBe(1);
      writeFileSync(`artifacts/offline-${name}.dxf`, result.bytes);
      writeFileSync(`artifacts/offline-${name}.json`, JSON.stringify({ ...result, bytes: undefined }, null, 2));
    }, 60000);
  }
  it('offsets page geometry without scaling or changing curve radii', () => {
    const e = offsetEntity({type:'circle',center:[12,24],radius:18,style:{layer:'geometry',color:0,width:1}}, 100, 200, 1);
    expect(e.type === 'circle' && e.center).toEqual([112,224]);
    expect(e.type === 'circle' && e.radius).toBe(18);
    expect(e.style.layer).toBe('PAGE_002_geometry');
  });
});
