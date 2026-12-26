// Adapted from ConvertCAD core/geometry.py, units.py and dxf_writer.py.
// Copyright (c) 2026 abdelhaouari. AGPL-3.0-only. See docs/ENGINE.md.
import { UNITS, type Entity, type Point, type Style, type Unit } from "./model";
export const distance = (a: Point, b: Point) =>
  Math.hypot(a[0] - b[0], a[1] - b[1]);
export const mod = (n: number) => ((n % 360) + 360) % 360;
export function computeScale(
  unit: Unit,
  denominator: number,
  calibrated?: number,
) {
  if (!Number.isFinite(denominator) || denominator <= 0 || denominator > 1e9)
    throw Error(
      "Enter a scale greater than zero and no larger than 1:1,000,000,000.",
    );
  if (
    calibrated !== undefined &&
    (!Number.isFinite(calibrated) || calibrated <= 0)
  )
    throw Error("Calibration distance must be greater than zero.");
  return calibrated ?? ((25.4 / 72) * denominator) / UNITS[unit].mm;
}
export function calibrate(a: Point, b: Point, known: number) {
  const d = distance(a, b);
  if (d < 0.5 || !Number.isFinite(known) || known <= 0)
    throw Error(
      "Choose two distinct points and enter a positive reference distance.",
    );
  return known / d;
}
export function transform(p: Point, h: number, scale: number): Point {
  return [p[0] * scale, (h - p[1]) * scale];
}
// PDF paths encode polynomial cubic Beziers, not analytic circles. Retain all
// four controls as a clamped degree-3 CAD spline; fitting an arc changes geometry.
export function curveEntity(points: Point[], style: Style): Entity {
  return { type: "spline", points, style };
}
export function parsePages(value: string, total: number): number[] {
  if (!value.trim()) throw Error("Select at least one page.");
  const out = new Set<number>();
  for (const token of value.split(",")) {
    const match = token.trim().match(/^(\d+)(?:\s*-\s*(\d+))?$/);
    if (!match) throw Error("Use page numbers or ranges, for example 1, 3-5.");
    const a = Number(match[1]),
      b = Number(match[2] ?? a);
    if (a < 1 || b > total || a > b)
      throw Error(`Page numbers must be between 1 and ${total}.`);
    for (let i = a; i <= b; i++) out.add(i - 1);
  }
  return [...out].sort((a, b) => a - b);
}
