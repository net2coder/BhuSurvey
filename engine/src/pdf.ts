import * as mupdf from "mupdf";
import { curveEntity } from "./geometry";
import { traceRaster } from "./raster";
import {
  LIMITS,
  type Drawing,
  type Entity,
  type Options,
  type Point,
  type Style,
} from "./model";

export function openPdf(bytes: Uint8Array, password = "") {
  if (bytes.byteLength > LIMITS.fileBytes)
    throw Error(
      "This PDF exceeds the 80 MB mobile limit. Split it into smaller documents first.",
    );
  const doc = mupdf.Document.openDocument(bytes, "application/pdf");
  if (doc.needsPassword() && !doc.authenticatePassword(password)) {
    doc.destroy();
    throw Error("PASSWORD_REQUIRED");
  }
  if (!doc.countPages() || doc.countPages() > LIMITS.pages) {
    doc.destroy();
    throw Error("The document must contain between 1 and 1,000 pages.");
  }
  return doc;
}
export function renderPage(doc: mupdf.Document, index: number, maxSide = 1500) {
  const page = doc.loadPage(index);
  try {
    const b = page.getBounds(),
      s = Math.min(3, maxSide / Math.max(b[2] - b[0], b[3] - b[1]));
    const pix = page.toPixmap(
      mupdf.Matrix.scale(s, s),
      mupdf.ColorSpace.DeviceRGB,
      false,
    );
    try {
      return new Uint8Array(pix.asPNG());
    } finally {
      pix.destroy();
    }
  } finally {
    page.destroy();
  }
}
const rgb = (color: number[]) => {
  const c =
    color.length === 1
      ? [color[0], color[0], color[0]]
      : color.length === 4
        ? color.slice(0, 3).map((v) => (1 - v) * (1 - color[3]))
        : color;
  return c
    .slice(0, 3)
    .reduce(
      (a, v) => (a << 8) | Math.round(Math.max(0, Math.min(1, v)) * 255),
      0,
    );
};
export function extractPage(
  doc: mupdf.Document,
  index: number,
  options: Options,
  allowEmpty = false,
): Drawing {
  const page = doc.loadPage(index);
  const entities: Entity[] = [],
    warnings = new Set<string>();
  try {
    const box = page.getBounds(),
      width = box[2] - box[0],
      height = box[3] - box[1];
    if (!Number.isFinite(width * height) || width <= 0 || height <= 0)
      throw Error("The PDF page has invalid dimensions.");
    let images = 0,
      layer = "PDF_GEOMETRY";
    const layers: string[] = [];
    const point = (x: number, y: number, m: mupdf.Matrix): Point => [
      x * m[0] + y * m[2] + m[4] - box[0],
      x * m[1] + y * m[3] + m[5] - box[1],
    ];
    const push = (e: Entity) => {
      if (entities.length >= LIMITS.entities)
        throw Error(
          "This page exceeds 250,000 entities. Split or simplify the PDF before converting.",
        );
      entities.push(e);
    };
    const pathToEntities = (
      path: mupdf.Path,
      m: mupdf.Matrix,
      style: Style,
    ) => {
      let pts: Point[] = [],
        last: Point = [0, 0],
        start: Point = [0, 0];
      const flush = (closed = false) => {
        if (pts.length > 1)
          push({ type: "polyline", points: pts, closed, style });
        pts = [];
      };
      path.walk({
        moveTo(x, y) {
          flush();
          last = start = point(x, y, m);
          pts = [last];
        },
        lineTo(x, y) {
          last = point(x, y, m);
          pts.push(last);
        },
        curveTo(x1, y1, x2, y2, x3, y3) {
          flush();
          const end = point(x3, y3, m);
          push(
            curveEntity([last, point(x1, y1, m), point(x2, y2, m), end], style),
          );
          last = end;
          pts = [last];
        },
        closePath() {
          if (pts.length > 1) {
            if (pts[0][0] === start[0] && pts[0][1] === start[1]) {
              if (pts.at(-1)![0] === start[0] && pts.at(-1)![1] === start[1]) pts.pop();
              flush(true);
            } else {
              // A curve flushed the earlier portion of this subpath. Close
              // to the PDF's original start, not to the curve's endpoint.
              if (pts.at(-1)![0] !== start[0] || pts.at(-1)![1] !== start[1]) pts.push(start);
              flush(false);
            }
          } else if (last[0] !== start[0] || last[1] !== start[1])
            push({
              type: "polyline",
              points: [last, start],
              closed: false,
              style,
            });
          last = start;
          pts = [start];
        },
      });
      flush();
    };
    const device = new mupdf.Device({
      strokePath(path, stroke, m, _cs, color, alpha) {
        if (alpha < 0.01) return;
        const scale = Math.sqrt(Math.abs(m[0] * m[3] - m[1] * m[2]));
        pathToEntities(path, m, {
          layer,
          color: rgb(color),
          width: stroke.getLineWidth() * scale,
          dashed: !!stroke.getDashes()?.length,
          dashes: stroke.getDashes()?.map((d) => d * scale),
        });
      },
      fillPath(path, _evenOdd, m, _cs, color, alpha) {
        if (alpha < 0.01 || color.every((v) => v > 0.98)) return;
        pathToEntities(path, m, {
          layer: "PDF_FILL_OUTLINES",
          color: rgb(color),
          width: 0,
        });
        warnings.add(
          "Solid fills are exported as editable outlines; fill appearance is not preserved.",
        );
      },
      fillImage() {
        images++;
      },
      fillImageMask() {
        images++;
      },
      fillShade() {
        warnings.add(
          "Gradient shadings are not CAD geometry and were omitted.",
        );
      },
      clipPath() {
        warnings.add(
          "PDF clipping is not reconstructed. Review geometry near crop and clip boundaries.",
        );
      },
      clipStrokePath() {
        warnings.add("Stroke clipping is not reconstructed.");
      },
      beginLayer(name) {
        layers.push(layer);
        layer =
          name.replace(/[<>/\\":;?*|=]/g, "_").slice(0, 100) || "PDF_GEOMETRY";
      },
      endLayer() {
        layer = layers.pop() || "PDF_GEOMETRY";
      },
      beginTile() {
        warnings.add(
          "Tiling patterns are not expanded; check patterned regions.",
        );
        return 0;
      },
    });
    try {
      page.run(device, mupdf.Matrix.identity);
      device.close();
    } finally {
      device.destroy();
    }
    const text = page.toStructuredText("preserve-spans");
    let direction: Point = [1, 0];
    let line: Extract<Entity, { type: "text" }> | undefined;
    const flushText = () => {
      if (line?.text.trim()) push(line);
      line = undefined;
    };
    try {
      text.walk({
        beginLine(_bbox, _wmode, dir) {
          flushText();
          direction = dir;
        },
        onChar(c, origin, _font, size, _quad, color) {
          const p: Point = [origin[0] - box[0], origin[1] - box[1]];
          if (line && Math.abs(line.height - size) > 0.05) flushText();
          if (!line)
            line = {
              type: "text",
              text: "",
              origin: p,
              height: size,
              angle: (Math.atan2(direction[1], direction[0]) * 180) / Math.PI,
              style: { layer: "PDF_TEXT", color: rgb(color), width: 0 },
            };
          line.text += c;
        },
        endLine() {
          flushText();
        },
      });
    } finally {
      text.destroy();
    }
    let raster = false;
    const vectorCount = entities.filter((e) => e.type !== "text").length;
    if (
      options.raster === "always" ||
      (options.raster === "auto" && images > 0 && vectorCount === 0)
    ) {
      const scale = Math.min(
        300 / 72,
        Math.sqrt((LIMITS.rasterPixels - 10000) / (width * height)),
      );
      const pix = page.toPixmap(
        mupdf.Matrix.scale(scale, scale),
        mupdf.ColorSpace.DeviceGray,
        false,
      );
      try {
        const traced = traceRaster(
          new Uint8Array(pix.getPixels()),
          pix.getWidth(),
          pix.getHeight(),
          pix.getNumberOfComponents(),
          width,
          height,
          options.threshold,
        );
        entities.length = 0;
        for (const entity of traced) push(entity);
        raster = true;
      } finally {
        pix.destroy();
      }
      warnings.add(
        "Scan tracing is approximate. Check reference distances and fine details. Scanned text is traced as geometry, not recognized as editable text.",
      );
      warnings.add(
        `Scan rendered at approximately ${Math.round(scale * 72)} dpi within the mobile memory budget.`,
      );
    } else if (images > 0)
      warnings.add(
        "Raster images were omitted from vector export. Mixed vector/image pages require checking against the PDF.",
      );
    if (entities.some((e) => e.type === "text"))
      warnings.add(
        "Editable text uses the CAD default font; verify character widths and symbols in your CAD application.",
      );
    if (!entities.length && !allowEmpty)
      throw Error(
        "No editable geometry was found. The page may be blank or use unsupported elements.",
      );
    return {
      width,
      height,
      entities,
      warnings: [...warnings],
      raster,
    };
  } finally {
    page.destroy();
  }
}
