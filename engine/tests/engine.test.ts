import { describe, it, expect } from "vitest";
import * as mupdf from "mupdf";
import { readFileSync, writeFileSync, mkdirSync } from "node:fs";
import {
  computeScale,
  calibrate,
  curveEntity,
  parsePages,
  transform,
} from "../src/geometry";
import { extractPage, openPdf, renderPage } from "../src/pdf";
import { traceRaster } from "../src/raster";
import { writeDxf } from "../src/dxf";
import type { Options, Point } from "../src/model";
const options: Options = {
  format: "dxf",
  unit: "mm",
  denominator: 1,
  raster: "auto",
  threshold: 230,
};
const style = { color: 0, width: 1, layer: "PDF_GEOMETRY" };
mkdirSync("artifacts", { recursive: true });
describe("coordinate and geometry adaptation", () => {
  it("preserves real-world units and calibration precedence", () => {
    expect(computeScale("mm", 100)).toBeCloseTo(35.27777778);
    expect(computeScale("in", 1)).toBeCloseTo(1 / 72);
    expect(computeScale("ft", 1)).toBeCloseTo(1 / 864);
    expect(computeScale("cm", 1)).toBeCloseTo(25.4 / 720);
    expect(computeScale("m", 1)).toBeCloseTo(25.4 / 72000);
    expect(computeScale("mm", 100, 2.5)).toBe(2.5);
    expect(transform([20, 30], 100, 2)).toEqual([40, 140]);
    expect(calibrate([0, 0], [3, 4], 100)).toBe(20);
    expect(() => calibrate([0, 0], [0, 0], 100)).toThrow();
  });
  it("retains a circular-looking cubic without replacing it with a fitted arc", () => {
    const arc = curveEntity(
      [
        [1, 0],
        [1, 0.55228475],
        [0.55228475, 1],
        [0, 1],
      ],
      style,
    );
    expect(arc.type).toBe("spline");
    if (arc.type === "spline") expect(arc.points).toEqual([[1,0],[1,0.55228475],[0.55228475,1],[0,1]]);
    expect(
      curveEntity(
        [
          [0, 0],
          [0, 50],
          [80, 0],
          [100, 100],
        ],
        style,
      ).type,
    ).toBe("spline");
  });
  it("validates and de-duplicates page ranges", () => {
    expect(parsePages("1, 3-5, 4", 5)).toEqual([0, 2, 3, 4]);
    expect(() => parsePages("0", 3)).toThrow();
    expect(() => parsePages("1-4", 3)).toThrow();
    expect(() => parsePages("2-1", 3)).toThrow();
  });
});
describe("real PDF pipeline", () => {
  it("closes mixed line-and-curve paths at the original subpath start", () => {
    const doc = new mupdf.PDFDocument();
    try {
      doc.insertPage(
        -1,
        doc.addPage(
          [0, 0, 100, 100],
          0,
          doc.newDictionary(),
          "0 0 0 RG 10 10 m 50 10 l 50 30 70 50 90 50 c 90 90 l h S",
        ),
      );
      const result = extractPage(doc, 0, options);
      const closing = result.entities.find(
        (e) => e.type === "polyline" && e.points.length === 3,
      );
      expect(closing?.type).toBe("polyline");
      if (closing?.type === "polyline") {
        expect(closing.closed).toBe(false);
        expect(closing.points).toEqual([
          [90, 50],
          [90, 10],
          [10, 90],
        ]);
      }
    } finally {
      doc.destroy();
    }
  });
  it("extracts vector and rotated page geometry without rasterization", () => {
    const doc = openPdf(readFileSync("samples/geometry-fixture.pdf"));
    try {
      const a = extractPage(doc, 0, options),
        b = extractPage(doc, 1, options);
      expect(a.width).toBe(300);
      expect(a.height).toBe(200);
      expect(b.width).toBe(200);
      expect(b.height).toBe(300);
      expect(
        a.entities.some(
          (e) => e.type === "text" && e.text.includes("TEST 200 mm"),
        ),
      ).toBe(true);
      expect(a.entities.some((e) => e.type === "spline")).toBe(true);
      expect(a.entities.length).toBe(b.entities.length);
      const dxf = new TextDecoder().decode(writeDxf(a, options));
      expect(dxf).toContain("AC1015");
      expect(dxf).toContain("TEST 200 mm");
      expect(dxf).toContain("LWPOLYLINE");
      // Required for strict binary DWG readers after LibreDWG import: both
      // the header and the STANDARD dimension-style record need this value.
      expect(dxf).toContain("9\n$DIMTXT\n40\n2.5\n");
      expect(dxf).toContain("140\n2.5\n");
      mkdirSync("artifacts", { recursive: true });
      writeFileSync("artifacts/geometry-fixture.dxf", dxf);
      expect(renderPage(doc, 0).length).toBeGreaterThan(500);
    } finally {
      doc.destroy();
    }
  });
  it("converts the upstream vector sample into actual CAD entities", () => {
    const doc = openPdf(readFileSync("samples/sample_plan.pdf"));
    try {
      const result = extractPage(doc, 0, options);
      expect(result.entities.length).toBeGreaterThan(20);
      expect(result.raster).toBe(false);
      writeFileSync("artifacts/sample-plan.dxf", writeDxf(result, options));
      writeFileSync(
        "artifacts/sample-plan-entities.json",
        JSON.stringify(result, null, 2),
      );
    } finally {
      doc.destroy();
    }
  });
  it("produces unique DWG-safe handles and a terminated DXF stream", () => {
    const doc = openPdf(readFileSync("samples/sample_plan.pdf"));
    try {
      const text = new TextDecoder().decode(
        writeDxf(extractPage(doc, 0, options), options),
      );
      expect(text.endsWith("0\nEOF\n")).toBe(true);
      const lines = text.trimEnd().split("\n");
      const pairs = Array.from({ length: lines.length / 2 }, (_, i) => ({
        code: Number(lines[i * 2]),
        value: lines[i * 2 + 1],
      }));
      const handles = pairs
        .filter(
          (r, i) =>
            (r.code === 5 || r.code === 105) &&
            pairs[i - 1]?.value !== "$HANDSEED",
        )
        .map((r) => r.value);
      expect(new Set(handles).size).toBe(handles.length);
      const defined = new Set(["0", ...handles]);
      expect(handles).toContain("1");
      expect(handles).toContain("1F");
      for (const pair of pairs) {
        if (pair.code >= 320 && pair.code <= 369)
          expect(
            defined.has(pair.value),
            `Unresolved reference ${pair.value}`,
          ).toBe(true);
      }
    } finally {
      doc.destroy();
    }
  });
  it("traces the upstream scanned sample to real polylines", () => {
    const doc = openPdf(readFileSync("samples/sample_scan.pdf"));
    try {
      const result = extractPage(doc, 0, options);
      expect(result.raster).toBe(true);
      expect(result.entities.length).toBeGreaterThan(10);
      expect(
        result.entities.every((e) => e.style.layer === "TRACE_GEOMETRY"),
      ).toBe(true);
      writeFileSync("artifacts/sample-scan.dxf", writeDxf(result, options));
    } finally {
      doc.destroy();
    }
  }, 60000);
  it("rejects malformed PDFs", () => {
    expect(() => openPdf(new TextEncoder().encode("not a pdf"))).toThrow();
  });
  it("traces a known line with correct proportions", () => {
    const w = 160,
      h = 80,
      data = new Uint8Array(w * h).fill(255);
    for (let y = 39; y <= 41; y++)
      for (let x = 20; x <= 140; x++) data[y * w + x] = 0;
    const traced = traceRaster(data, w, h, 1, 160, 80);
    expect(traced.length).toBeGreaterThan(0);
    const line = traced.find(
      (e) => e.type === "polyline" && e.points.length >= 2,
    );
    expect(line).toBeDefined();
    if (line?.type === "polyline")
      expect(
        Math.abs(line.points.at(-1)![0] - line.points[0][0]),
      ).toBeGreaterThan(110);
  });
  it("retains faint scan strokes while suppressing a uniform background", () => {
    const w = 160,
      h = 80,
      pixels = new Uint8Array(w * h).fill(245);
    expect(traceRaster(pixels, w, h, 1, w, h)).toHaveLength(0);
    for (let y = 39; y <= 41; y++)
      for (let x = 20; x <= 140; x++) pixels[y * w + x] = 210;
    const traced = traceRaster(pixels, w, h, 1, w, h);
    expect(
      traced.some(
        (e) =>
          e.type === "polyline" &&
          Math.abs(e.points.at(-1)![0] - e.points[0][0]) > 110,
      ),
    ).toBe(true);
    expect(traceRaster(pixels, w, h, 1, w, h, 170)).toHaveLength(0);
  });
});
