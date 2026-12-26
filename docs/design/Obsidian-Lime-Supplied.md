---
name: "BhuSurvey Obsidian & Lime — Dark"
description: "Crisp, high-contrast obsidian dark mode for cadastral surveying and mobile DWG inspection, pairing neutral charcoal surfaces with electric lime primary actions, subtle hairline borders, and an AutoCAD-grade dark drafting sheet."
---

## Overview

BhuSurvey Dark is a sharp, low-glare obsidian dark theme built for land surveyors and civil engineers inspecting `.dwg` village maps (`Barahi.dwg`, `Bhilwahi.dwg`, `Madpa.dwg`) at night or in shaded field conditions. Instead of tinted green-black surfaces, it uses clean neutral charcoal-obsidian layers (`#0B0D0E` / `#131618` / `#1B1F22`) with crisp `1px` `#2A3035` hairlines, pure `#F2F5F3` typography, and vibrant Electric Lime (`#8AE85C`) primary actions.

## Colors

The palette pairs neutral obsidian surfaces with crisp Electric Lime (`#8AE85C`) and Forest Emerald (`#14533B`) accents:
- **Primary (`#8AE85C`):** Electric lime-mint for primary CTAs, active dock pills, and key interactive highlights, paired with `#0B2E1F` ink.
- **Primary Container (`#14533B`):** Rich emerald container for secondary brand accents and selected states, paired with `#F2F5F3` text.
- **Obsidian Surfaces (`#0B0D0E` / `#131618` / `#1B1F22` / `#23282C`):** Clean neutral charcoal layers separated by `1px` `outline-variant` (`#2A3035`) hairlines.
- **CAD Sheet (`#0A0C0E`):** AutoCAD-style deep charcoal drafting canvas with crisp `#E6ECE8` linework and `#F87171` cadastral borders.

```yaml
colors:
  primary: "#8AE85C"
  on-primary: "#0B2E1F"
  primary-container: "#131618"
  on-primary-container: "#F2F5F3"
  accent-lime: "#8AE85C"
  on-accent-lime: "#0B2E1F"
  secondary: "#14533B"
  on-secondary: "#F2F5F3"
  secondary-container: "#1E2428"
  on-secondary-container: "#C8D1CC"
  tertiary: "#60A5FA"
  on-tertiary: "#091E3A"
  surface: "#0B0D0E"
  surface-container-lowest: "#07090A"
  surface-container-low: "#131618"
  surface-container: "#171B1E"
  surface-container-high: "#1E2327"
  surface-container-highest: "#272D32"
  on-surface: "#F2F5F3"
  on-surface-variant: "#A3ADB2"
  outline: "#7D878C"
  outline-variant: "#2A3035"
  error: "#F87171"
  on-error: "#3B0A0A"
  error-container: "#3B1518"
  on-error-container: "#FECACA"
  success: "#4ADE80"
  on-success: "#052E16"
  success-container: "#112E1F"
  on-success-container: "#86EFAC"
  cad-parchment: "#0A0C0E"
  on-cad-parchment: "#E6ECE8"
  cad-border: "#F87171"
```

## Typography

BhuSurvey Dark uses **Schibsted Grotesk** for headings and UI controls, **Reddit Sans** for body and metadata text, and **Spline Sans Mono** with `tabular-nums` for survey coordinates, reference scales (`×0.126263`), and area measurements (`99,997.16 kadi²`).

```yaml
typography:
  display-lg:
    fontFamily: "Schibsted Grotesk"
    fontSize: 36px
    fontWeight: 700
    lineHeight: 42px
    letterSpacing: -0.5px
  display-lg-mobile:
    fontFamily: "Schibsted Grotesk"
    fontSize: 28px
    fontWeight: 700
    lineHeight: 34px
    letterSpacing: -0.3px
  headline-lg:
    fontFamily: "Schibsted Grotesk"
    fontSize: 24px
    fontWeight: 600
    lineHeight: 30px
    letterSpacing: -0.2px
  headline-md:
    fontFamily: "Schibsted Grotesk"
    fontSize: 18px
    fontWeight: 600
    lineHeight: 24px
    letterSpacing: -0.1px
  title-md:
    fontFamily: "Schibsted Grotesk"
    fontSize: 16px
    fontWeight: 600
    lineHeight: 22px
    letterSpacing: 0px
  body-md:
    fontFamily: "Reddit Sans"
    fontSize: 14px
    fontWeight: 400
    lineHeight: 20px
    letterSpacing: 0px
  body-sm:
    fontFamily: "Reddit Sans"
    fontSize: 12px
    fontWeight: 400
    lineHeight: 16px
    letterSpacing: 0.1px
  label-lg:
    fontFamily: "Schibsted Grotesk"
    fontSize: 14px
    fontWeight: 600
    lineHeight: 20px
    letterSpacing: 0.1px
  label-sm:
    fontFamily: "Schibsted Grotesk"
    fontSize: 12px
    fontWeight: 600
    lineHeight: 16px
    letterSpacing: 0.3px
  mono-lg:
    fontFamily: "Spline Sans Mono"
    fontSize: 24px
    fontWeight: 600
    lineHeight: 28px
    letterSpacing: -0.5px
  mono-sm:
    fontFamily: "Spline Sans Mono"
    fontSize: 12px
    fontWeight: 500
    lineHeight: 16px
    letterSpacing: 0px
```

## Layout & Spacing

Mobile-first `390px` viewport with a strict `4px` base grid (`16px` page gutters, `12px`–`16px` card gaps, `44px` minimum touch targets). Sleek `#131618` obsidian headers frame the top of key screens with subtle `#2A3035` hairline dividers. On CAD canvas screens, the floating `#171B1E` pill dock sits cleanly over the `#0A0C0E` drafting sheet.

```yaml
spacing:
  xs: 4px
  sm: 8px
  md: 12px
  lg: 16px
  xl: 24px
  2xl: 32px
```

## Elevation & Depth

Crisp neutral surface stepping: elevated `surface-container` (`#171B1E`) and `surface-container-high` (`#1E2327`) cards sit over deep `surface` (`#0B0D0E`) backgrounds with `1px` `outline-variant` (`#2A3035`) hairlines and subtle dark ambient shadows (`0 8px 24px rgba(0, 0, 0, 0.45)`).

## Shapes

Identical modern mobile geometry: `12px` for inner controls, `16px` for standard cards and sheets, `24px` (`xl`) for hero cards and curved header transitions, and `9999px` (`full`) for floating pill docks, search bars, and primary CTA pills.

```yaml
rounded:
  sm: 8px
  DEFAULT: 12px
  md: 16px
  lg: 20px
  xl: 24px
  full: 9999px
```

## Motion & Micro-interaction

Smooth, responsive transitions: interactive state changes land in `100ms`, while floating dock expansion/collapse and contextual loading pills transition in `220ms` using `cubic-bezier(0.2, 0, 0, 1)` on `transform` and `opacity` only.

```yaml
motion:
  state-change:
    duration: 100ms
    delay: 0ms
    timingFunction: ease-out
  dock-toggle:
    duration: 220ms
    delay: 0ms
    timingFunction: cubic-bezier(0.2, 0, 0, 1)
```

## Voice & Content Strategy

- **Tone:** Clear, friendly, and field-ready.
- **Formatting:** Filenames keep `.dwg` extension (`Barahi.dwg`), scale factors use `×` prefix (`×0.126263`), and areas round cleanly to 2 decimal places (`99,997.16 kadi²`) with `tabular-nums`.
- **Action Labels:** Direct verb phrases (`Open Drawing`, `Finish`, `Measure`, `Fit`, `Get started`).

## Components

The Component Kit provides canonical markup for all reusable UI elements:
- `components/button.html` — Primary, icon, and with-icon buttons
- `components/card.html` — Elevated, action, and interactive cards
- `components/list.html` — Single-line, two-line, leading-icon, trailing-action, and interactive lists
- `components/loading.html` — Linear, circular, and meter loading indicators
