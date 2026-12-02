# NEXORA Design System & Direction (`DESIGN.md`)

> Reading this as: Enterprise desktop POS & business operations platform for global cashiers, store managers, and kitchen teams, in an architectural slate-and-ivory ledger style, dial ENERGY 1 / RHYTHM 2 / MOTION 1.

## Three Dials (Part 3 Liveliness)

- **ENERGY 1 (Calm)**: Transaction terminals and accounting ledgers require zero visual fatigue across 8-hour cashier shifts. Clarity, contrast, and predictable focus take priority over flashy hero treatments.
- **RHYTHM 2 (Balanced)**: Each operational workspace adopts the layout its primary decision requires (3-zone fast-checkout split on POS, dense ledger table + analytical chart on Finance, kanban ticket rail on Kitchen Display, card-grid layout on Floor Tables) rather than repeating a single dashboard shell everywhere.
- **MOTION 1 (Functional Hover & State Only)**: Subtle 120ms hover/focus transitions and zero looping/pulsing animations. Disabled automatically when `KurangiAnimasi` (Reduced Motion) is active.

## Core Color System (WCAG 2.2 AA Verified)

- **Deep Slate (`#172B3A`)**: Primary brand anchor, navigation rail, high-authority typography on light surfaces (`13.22:1` on Soft Ivory, `14.55:1` on White).
- **Muted Teal (`#527C78`)**: Primary action fill with White `#FFFFFF` text (`4.65:1` PASS). For text-on-light accents, use **Deep Muted Teal (`#3B625E`)** (`6.17:1` on `#F5F4F0` PASS) and in Dark Theme use **Soft Sage Teal (`#86B5B0`)** (`7.46:1` on `#111E28` PASS).
- **Warm Sand (`#D8B98A`)**: Single deliberate accent for active business context badge, active shift indicator, and primary ledger highlights (`7.78:1` when Deep Slate `#172B3A` text sits on Warm Sand).
- **Soft Ivory (`#F5F4F0`)**: Warm neutral workspace canvas that cuts glare compared to stark `#FFFFFF`.
- **Pure White (`#FFFFFF`)**: Elevated primary surfaces (checkout ticket, modal dialogs, active form cards) separated from `#F5F4F0` via hairline `#D8D5CC` borders rather than heavy shadows.
- **Dark Theme Canvas (`#111E28`) & Elevated Surface (`#172B3A`)**: Used during night shifts or low-light hospitality venues (`15.39:1` primary text `#F5F4F0` on `#111E28`).
- **Status Colors (Restrained, Always Paired With Text & Icon)**:
  - Sukses: `#1F6E4A` (light) / `#6FD1A3` (dark)
  - Peringatan: `#9A5B13` (light) / `#E8B878` (dark)
  - Bahaya / Void / Fraud Alert: `#9E2A2B` (light) / `#F08A8B` (dark)

## Typography & Numerals

- **Primary UI Font**: `Inter` / `Segoe UI` (clean geometric legibility across Windows/Linux/macOS desktop DPI). Chosen for dense tabular forms and multi-currency POS prices rather than monospace-as-aesthetic.
- **Monospace Receipts & Codes**: `Consolas` / `Cascadia Mono` / `JetBrains Mono` strictly reserved for SKU/Barcode codes, ESC/POS thermal receipt previews, and serial numbers where fixed-width character alignment is functional.
- **Scale**: Adjustable `SkalaFont` (`0.90`, `1.00`, `1.15`, `1.30`) binding directly to typography resources to support Large Text accessibility mode.

## Iconography Purpose (R-04)

- **Lucide Icons (`LucideAvalonia`)**: Chosen deliberately for uniform `1.75px` geometric stroke clarity across dense 24px navigation rails and 16px action buttons, preventing mixed-weight visual clutter. Every icon is strictly paired with an accessible text label or tooltip and `AutomationProperties.Name`, never used as decorative fluff (`Sparkle`, `Robot`, `Rocket` are excluded).

## Elevation, Radius & Identity Motif

- **Border Radius (R-11)**: `4px` for tabular inputs/chips, `8px` for action buttons and product tiles, `12px` for workspace containers and dialogs. No uniform pill-shaping across unrelated controls.
- **Shadows (R-12)**: Flat surface separation via `1px` borders (`#D8D5CC` light / `#273F52` dark). Elevation shadows appear only on modal overlays and active dropdown popups.
- **Identity Motif**: A `3px` Warm Sand (`#D8B98A`) structural marker on active navigation destinations and active cart tabs, tying the architectural slate ledger look across every module.
