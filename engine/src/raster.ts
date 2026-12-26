// Mobile raster branch of ConvertCAD's render -> threshold -> trace pipeline.
// Uses skeleton tracing in place of desktop OpenCV Hough transforms.
import { LIMITS, type Entity, type Point } from "./model";
export function traceRaster(
  pixels: Uint8Array,
  w: number,
  h: number,
  components: number,
  pageWidth: number,
  pageHeight: number,
  threshold = 230,
): Entity[] {
  if (w * h > LIMITS.rasterPixels + 10000)
    throw Error("Raster exceeds the mobile memory limit.");
  const mask = new Uint8Array(w * h),
    integral = new Float64Array((w + 1) * (h + 1));
  for (let y = 0; y < h; y++) {
    let sum = 0;
    for (let x = 0; x < w; x++) {
      const k = (y * w + x) * components;
      const gray =
        components >= 3
          ? 0.2126 * pixels[k] + 0.7152 * pixels[k + 1] + 0.0722 * pixels[k + 2]
          : pixels[k];
      sum += gray;
      integral[(y + 1) * (w + 1) + x + 1] = integral[y * (w + 1) + x + 1] + sum;
    }
  }
  for (let y = 1; y < h - 1; y++)
    for (let x = 1; x < w - 1; x++) {
      const x0 = Math.max(0, x - 17),
        x1 = Math.min(w, x + 18),
        y0 = Math.max(0, y - 17),
        y1 = Math.min(h, y + 18);
      const mean =
        (integral[y1 * (w + 1) + x1] -
          integral[y0 * (w + 1) + x1] -
          integral[y1 * (w + 1) + x0] +
          integral[y0 * (w + 1) + x0]) /
        ((x1 - x0) * (y1 - y0));
      const k = (y * w + x) * components,
        gray =
          components >= 3
            ? 0.2126 * pixels[k] +
              0.7152 * pixels[k + 1] +
              0.0722 * pixels[k + 2]
            : pixels[k];
      mask[y * w + x] = +(gray < Math.min(threshold, mean - 11));
    }
  const offsets = [-w, -w + 1, 1, w + 1, w, w - 1, -1, -w - 1];
  const deletions: number[] = [];
  const n = new Uint8Array(8);
  let converged = false;
  for (let iter = 0; iter < 80; iter++) {
    let changed = 0;
    for (let pass = 0; pass < 2; pass++) {
      deletions.length = 0;
      for (let y = 1; y < h - 1; y++)
        for (let x = 1; x < w - 1; x++) {
          const i = y * w + x;
          if (!mask[i]) continue;
          let count = 0;
          for (let j = 0; j < 8; j++) { n[j] = mask[i + offsets[j]]; count += n[j]; }
          if (count < 2 || count > 6) continue;
          let transitions = 0;
          for (let j = 0; j < 8; j++)
            if (!n[j] && n[(j + 1) % 8]) transitions++;
          if (transitions !== 1) continue;
          if (
            pass === 0
              ? n[0] * n[2] * n[4] === 0 && n[2] * n[4] * n[6] === 0
              : n[0] * n[2] * n[6] === 0 && n[0] * n[4] * n[6] === 0
          )
            deletions.push(i);
        }
      for (const i of deletions) mask[i] = 0;
      changed += deletions.length;
    }
    if (!changed) { converged = true; break; }
  }
  if (!converged) throw Error("Scan thinning did not converge. Use a clearer or smaller scan; no incomplete trace was exported.");
  const degree = new Uint8Array(w * h),
    edges = new Uint8Array(w * h);
  // Cache connectivity as bit masks. No per-pixel neighbor arrays are allocated.
  // Diagonal shortcuts remain excluded when an orthogonal neighbor exists.
  const connections = new Uint8Array(w * h);
  for (let i = w + 1; i < mask.length - w - 1; i++) {
    if (!mask[i]) continue;
    for (let j = 0; j < 8; j++) {
      if (mask[i + offsets[j]] && (j % 2 === 0 ||
          (!mask[i + offsets[(j + 7) % 8]] && !mask[i + offsets[(j + 1) % 8]]))) {
        connections[i] |= 1 << j;
        degree[i]++;
      }
    }
  }
  const result: Entity[] = [];
  const toPoint = (i: number): Point => [
    (((i % w) + 0.5) * pageWidth) / w,
    ((Math.floor(i / w) + 0.5) * pageHeight) / h,
  ];
  const walk = (start: number, next: number, dir: number) => {
    const vertices = [start];
    let cur = next, previousDirection = dir;
    edges[start] |= 1 << dir;
    edges[next] |= 1 << ((dir + 4) % 8);
    for (let steps = 0; steps < w * h; steps++) {
      if (cur === start || degree[cur] !== 2) { vertices.push(cur); break; }
      const available = connections[cur] & ~edges[cur];
      if (!available) { vertices.push(cur); break; }
      let direction = 0;
      while (!(available & (1 << direction))) direction++;
      // Only omit intermediate pixel centers on the very same straight run.
      // Every change in direction and every open endpoint is preserved.
      if (direction !== previousDirection) vertices.push(cur);
      const following = cur + offsets[direction];
      edges[cur] |= 1 << direction;
      edges[following] |= 1 << ((direction + 4) % 8);
      cur = following;
      previousDirection = direction;
    }
    const closed = vertices.at(-1) === start;
    if (closed) vertices.pop();
    if (vertices.length >= 2)
      result.push({
        type: "polyline",
        points: vertices.map(toPoint),
        closed,
        style: { layer: "TRACE_GEOMETRY", color: 0, width: 0 },
      });
    if (result.length > LIMITS.entities)
      throw Error("The scan is too dense. Increase contrast or select a smaller drawing.");
  };
  for (let pass = 0; pass < 2; pass++)
    for (let i = w + 1; i < mask.length - w - 1; i++)
      if (mask[i] && (pass === 1 || degree[i] !== 2))
        for (let j = 0; j < 8; j++)
          if ((connections[i] & (1 << j)) && !(edges[i] & (1 << j)))
            walk(i, i + offsets[j], j);
  return result;
}
