import { extractPage, openPdf } from './pdf';
import { writeDxf } from './dxf';
import { LIMITS, type Drawing, type Entity, type Point, type Options } from './model';
import * as mupdf from 'mupdf';
import { PdfDiagnostics } from './diagnostics';

export const offlineOptions: Options = { format: 'dwg', unit: 'ft', denominator: 1, raster: 'auto', threshold: 230 };
export function offsetEntity(entity: Entity, x: number, y: number, page: number): Entity {
  const move = (point: Point): Point => [point[0] + x, point[1] + y];
  const style = { ...entity.style, layer: `PAGE_${String(page + 1).padStart(3, '0')}_${entity.style.layer}` };
  switch (entity.type) {
    case 'polyline': case 'spline': return { ...entity, style, points: entity.points.map(move) };
    case 'arc': case 'circle': return { ...entity, style, center: move(entity.center) };
    case 'text': return { ...entity, style, origin: move(entity.origin) };
  }
}
export function convertDocument(bytes: Uint8Array, progress: (stage: string, fraction: number) => void) {
  const diagnostics = new PdfDiagnostics();
  // MuPDF's default stderr output makes even warnings look like console errors
  // in WebView. Capture diagnostics through its typed callbacks instead.
  // Only thrown exceptions fail conversion; recovered parser errors are also
  // retained for review, and successful output still requires DWG validation.
  mupdf.setLog({ warning: message => diagnostics.add('warning', message), error: message => diagnostics.add('error', message) });
  let doc: ReturnType<typeof openPdf> | undefined;
  try {
    doc = openPdf(bytes);
    let height = 0;
    const pages = doc.countPages();
    for (let i = 0; i < pages; i++) {
      diagnostics.page = i + 1;
      const page = doc.loadPage(i);
      try { const b = page.getBounds(); height = Math.max(height, b[3] - b[1]); } finally { page.destroy(); }
    }
    const drawing: Drawing = { width: 0, height, entities: [], warnings: [], raster: false };
    const warnings = new Set<string>(['Coordinates preserve PDF paper dimensions in feet. The original survey/model scale is not inferred.']);
    if (pages > 1) warnings.add(`${pages} pages are arranged left to right on separate page layers, at their original proportions.`);
    const pageCounts: number[] = [];
    for (let i = 0; i < pages; i++) {
      diagnostics.page = i + 1;
      progress(`Extracting page ${i + 1} of ${pages}`, i / pages);
      const page = extractPage(doc, i, offlineOptions, true);
      if (!page.entities.length) warnings.add(`Page ${i + 1}: no editable geometry; the page is blank or uses unsupported elements. Its page spacing is retained.`);
      if (drawing.entities.length + page.entities.length > LIMITS.entities) throw Error('The document exceeds 250,000 editable entities. Use a smaller PDF for this device.');
      const x = drawing.width, y = height - page.height;
      for (const entity of page.entities) drawing.entities.push(offsetEntity(entity, x, y, i));
      drawing.width += page.width + (i + 1 < pages ? 36 : 0);
      drawing.raster ||= page.raster; pageCounts.push(page.entities.length);
      for (const warning of page.warnings) warnings.add(`Page ${i + 1}: ${warning}`);
    }
    drawing.warnings = [...warnings];
    if (!drawing.entities.length) throw Error('No editable geometry was found. The document may be blank or use unsupported elements.');
    progress('Preparing editable CAD geometry', 1);
    const dxf = writeDxf(drawing, offlineOptions);
    if (dxf.length > 256 * 1024 * 1024) throw Error('The extracted geometry exceeds the mobile memory limit. Use a smaller PDF.');
    return { bytes: dxf, pages, entities: drawing.entities.length, warnings: [...drawing.warnings, ...diagnostics.messages()], raster: drawing.raster, pageCounts };
  } finally {
    try { doc?.destroy(); } finally { mupdf.setLog(null); }
  }
}
