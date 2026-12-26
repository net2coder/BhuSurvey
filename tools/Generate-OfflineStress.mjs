// Synthetic repeat-page fixture for cancellation/memory testing, never app data.
import * as mupdf from '../engine/node_modules/mupdf/dist/mupdf.js';
import { readFileSync, writeFileSync } from 'node:fs';
const source = new mupdf.PDFDocument(readFileSync(new URL('../engine/samples/sample_scan.pdf', import.meta.url)));
const output = new mupdf.PDFDocument();
try {
  for (let i = 0; i < 100; i++) output.graftPage(-1, source, 0);
  const bytes = output.saveToBuffer('compress');
  try { writeFileSync(new URL('../artifacts/offline-stress.pdf', import.meta.url), bytes.asUint8Array()); }
  finally { bytes.destroy(); }
} finally { output.destroy(); source.destroy(); }
