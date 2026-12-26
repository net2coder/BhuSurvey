import { DxfWriter, point3d, Units, LWPolylineFlags } from "@tarikjabiri/dxf";
import { computeScale, transform, mod } from "./geometry";
import { UNITS, type Drawing, type Options } from "./model";
export function normalizeDxf(content: string): string {
  // LibreDWG 0.13.4 reserves handles 1 (BLOCK_CONTROL) and 1F (model
  // space) during import. Remap the writer's handles consistently so its
  // generated entities cannot collide with those two bootstrap objects.
  const lines = content.trimEnd().split(/\r?\n/),
    records: { code: number; value: string }[] = [];
  for (let i = 0; i < lines.length - 1; i += 2)
    records.push({ code: Number(lines[i]), value: lines[i + 1] });
  let model = "",
    control = "";
  const defined = new Set<string>();
  for (let i = 0; i < records.length; i++) {
    const r = records[i];
    if (
      (r.code === 5 || r.code === 105) &&
      records[i - 1]?.value !== "$HANDSEED"
    )
      defined.add(r.value.toUpperCase());
    if (r.code !== 0) continue;
    let name = "",
      handle = "";
    for (let j = i + 1; j < records.length && records[j].code !== 0; j++) {
      if (records[j].code === 2) name = records[j].value;
      if (records[j].code === 5) handle = records[j].value;
    }
    if (r.value === "TABLE" && name === "BLOCK_RECORD") control = handle;
    if (r.value === "BLOCK_RECORD" && name === "*Model_Space") model = handle;
  }
  const map = (v: string) =>
    v === model
      ? "1F"
      : v === control
        ? "1"
        : v === "0"
          ? "0"
          : (parseInt(v, 16) + 256).toString(16).toUpperCase();
  for (const r of records) {
    if (r.code === 5 || r.code === 105) r.value = map(r.value);
    else if (
      (r.code >= 320 && r.code <= 369) ||
      (r.code >= 390 && r.code <= 399) ||
      r.code === 480 ||
      r.code === 481
    )
      r.value = defined.has(r.value.toUpperCase()) ? map(r.value) : "0";
  }
  // The LibreDWG text reader requires a newline after the final EOF value.
  return records.map((r) => `${r.code}\n${r.value}`).join("\n") + "\n";
}
export function writeDxf(drawing: Drawing, options: Options): Uint8Array<ArrayBuffer> {
  const dxf = new DxfWriter(),
    s = computeScale(options.unit, options.denominator, options.calibrated);
  // Sparse DXF headers can omit defaults, but LibreDWG serializes missing
  // values as zero. DWG readers reject DIMTXT <= 0, including on the table
  // record even when this drawing contains no dimension entities.
  const dimDefaults = { DIMSCALE: 1, DIMTXT: 2.5, DIMLFAC: 1, DIMTFAC: 1 };
  for (const [name, value] of Object.entries(dimDefaults))
    dxf.setVariable(`$${name}`, { 40: value });
  Object.assign(dxf.document.dimStyleStandard, dimDefaults);
  dxf.setUnits(UNITS[options.unit].code as Units);
  dxf.setVariable("$MEASUREMENT", {
    70: options.unit === "ft" || options.unit === "in" ? 0 : 1,
  });
  const pt = (p: [number, number]) => {
    const [x, y] = transform(p, drawing.height, s);
    return point3d(x, y, 0);
  };
  const names = new Set(drawing.entities.map((e) => e.style.layer));
  for (const name of names) dxf.addLayer(name, 7, "CONTINUOUS");
  const lineTypes = new Map<string, string>();
  for (const e of drawing.entities) {
    if (!e.style.dashes?.length) continue;
    const key = e.style.dashes.join(",");
    if (lineTypes.has(key)) continue;
    const name = `PDF_DASH_${lineTypes.size + 1}`;
    let pattern = e.style.dashes;
    if (pattern.length % 2) pattern = [...pattern, ...pattern];
    if (!pattern.some((n) => n > 0)) continue;
    dxf.addLType(
      name,
      "PDF dash pattern",
      pattern.map((n, i) => n * s * (i % 2 ? -1 : 1)),
    );
    lineTypes.set(key, name);
  }
  const aci = (color: number) => {
    const r = (color >> 16) & 255,
      g = (color >> 8) & 255,
      b = color & 255;
    if (Math.max(r, g, b) < 40 || Math.min(r, g, b) > 235) return 7;
    const palette = [
      [255, 0, 0],
      [255, 255, 0],
      [0, 255, 0],
      [0, 255, 255],
      [0, 0, 255],
      [255, 0, 255],
      [255, 255, 255],
      [128, 128, 128],
    ];
    let best = Infinity,
      index = 7;
    palette.forEach((c, i) => {
      const d = (r - c[0]) ** 2 + (g - c[1]) ** 2 + (b - c[2]) ** 2;
      if (d < best) {
        best = d;
        index = i + 1;
      }
    });
    return index;
  };
  for (const e of drawing.entities) {
    const o = {
      layerName: e.style.layer,
      colorNumber: aci(e.style.color),
      lineType: e.style.dashes?.length
        ? lineTypes.get(e.style.dashes.join(","))
        : undefined,
    };
    if (e.type === "polyline") {
      if (e.points.length === 2 && !e.closed)
        dxf.addLine(pt(e.points[0]), pt(e.points[1]), o);
      else
        dxf.addLWPolyline(
          e.points.map((p) => ({ point: pt(p) })),
          {
            ...o,
            flags: e.closed ? LWPolylineFlags.Closed : LWPolylineFlags.None,
          },
        );
    } else if (e.type === "circle")
      dxf.addCircle(pt(e.center), e.radius * s, o);
    else if (e.type === "arc")
      dxf.addArc(pt(e.center), e.radius * s, mod(-e.end), mod(-e.start), o);
    else if (e.type === "spline")
      dxf.addSpline(
        {
          controlPoints: e.points.map(pt),
          degreeCurve: 3,
          knots: [0, 0, 0, 0, 1, 1, 1, 1],
        },
        o,
      );
    else if (e.type === "text")
      dxf.addText(
        pt(e.origin),
        e.height * s,
        e.text.replace(/[\r\n\0]/g, " "),
        { ...o, rotation: -e.angle },
      );
  }
  // R2000 DXF matches the native writer's target. Unicode is escaped per DXF
  // so non-Latin text survives the older codepage-based interchange format.
  const content = dxf
    .stringify()
    .replace(/AC1021|AC1024|AC1027|AC1032/g, "AC1015")
    .replace(
      /[^\x00-\x7f]/g,
      (c) =>
        "\\U+" + c.charCodeAt(0).toString(16).toUpperCase().padStart(4, "0"),
    );
  return new TextEncoder().encode(normalizeDxf(content));
}
