import * as mupdf from 'mupdf';

// Real PDF content closes a clipping scope before its marked-content layer.
// MuPDF repairs the nesting, warns, and still extracts these two valid lines.
export function createClipNestingPdf() {
  const pdf = new mupdf.PDFDocument();
  try {
    pdf.insertPage(-1, pdf.addPage([0, 0, 300, 200], 0, pdf.newDictionary(), `
q
0 0 300 200 re W n
/Layer << /Title (Survey lines) >> BDC
10 10 m 200 100 l S
Q
q
0 0 300 200 re W n
10 180 m 200 180 l S
Q
EMC
`));
    const buffer = pdf.saveToBuffer();
    try { return new Uint8Array(buffer.asUint8Array()); }
    finally { buffer.destroy(); }
  } finally { pdf.destroy(); }
}
