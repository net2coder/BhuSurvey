export type Point = [number, number];
export type Unit = "mm" | "cm" | "m" | "ft" | "in";
export const UNITS: Record<Unit, { label: string; mm: number; code: number }> =
  {
    mm: { label: "Millimeters", mm: 1, code: 4 },
    cm: { label: "Centimeters", mm: 10, code: 5 },
    m: { label: "Meters", mm: 1000, code: 6 },
    ft: { label: "Feet", mm: 304.8, code: 2 },
    in: { label: "Inches", mm: 25.4, code: 1 },
  };
export interface Style {
  color: number;
  width: number;
  layer: string;
  dashed?: boolean;
  dashes?: number[];
}
export type Entity = (
  | { type: "polyline"; points: Point[]; closed: boolean }
  | { type: "spline"; points: Point[] }
  | { type: "arc"; center: Point; radius: number; start: number; end: number }
  | { type: "circle"; center: Point; radius: number }
  | { type: "text"; text: string; origin: Point; height: number; angle: number }
) & { style: Style };
export interface Drawing {
  width: number;
  height: number;
  entities: Entity[];
  warnings: string[];
  raster: boolean;
}
export interface Options {
  format: "dwg" | "dxf";
  unit: Unit;
  denominator: number;
  calibrated?: number;
  raster: "auto" | "always" | "never";
  threshold: number;
}
export const LIMITS = {
  fileBytes: 80 * 1024 * 1024,
  pages: 1000,
  entities: 250_000,
  rasterPixels: 3_000_000,
};
