# CrossVoice Clipper visual system

Drawn in slice SD and settled on 2026-11-18 (D56). S0 implements it
as Clipper's own WPF resources (D51).

The executable reference is [clipper.css](clipper.css), which every SD mockup uses.
This document explains it: tokens, typography, components, states, and where each value
comes from.

## 1. Provenance

The reference is CrossVoice Overlay's **latest published version** (D53): installer
0.15.01, CrossVoice commit `f1c07205`. Overlay's older mockups are not a reference.

| Overlay source at `f1c07205` | What Clipper takes |
| --- | --- |
| `src/CrossVoice.Desktop/Studio/Resources/Brand.xaml` | Window, surface, text, state and border colors |
| `src/CrossVoice.Desktop/Studio/Resources/Typography.xaml` | Font family and type scale |
| `src/CrossVoice.Desktop/Studio/Resources/Controls.xaml` | Button, field, tab and panel geometry |
| `src/CrossVoice.Desktop/Studio/Resources/Reporting.xaml` | The blue palette that replaces Overlay's pink accent |
| `src/CrossVoice.Overlay/Fonts/` | Noto Sans Regular, SemiBold and Bold, under the SIL Open Font License |

The fonts are copied into [../assets/fonts](../assets/fonts) with their license
(`NotoSans-OFL.txt`). Clipper copies values and conventions only. It takes no code
dependency on Overlay (D51).

## 2. Color tokens

### 2.1 Taken from Overlay unchanged

| Token | Value | Overlay key | Use |
| --- | --- | --- | --- |
| `--window` | `#0A0A08` | `Studio.Window` | Window background |
| `--surface` | `#141416` | `Studio.Surface` | Sidebar, panels, fields |
| `--raised` | `#202024` | `Studio.Raised` | Panels inside panels, progress tracks |
| `--text` | `#F4F1EB` | `Studio.Text` | Primary text |
| `--secondary` | `#B6B4BD` | `Studio.Secondary` | Supporting text, field borders |
| `--muted` | `#95939D` | `Studio.Muted` | Hints, disabled text |
| `--active` | `#69DA9B` | `Studio.Active` | Success, done, verified |
| `--error` | `#FF7772` | `Studio.Error` | Errors, destructive actions |
| `--warning` | `#E7BF70` | `Studio.Warning` | Needs attention: pending review, missing samples |
| `--star` | `#F2C14E` | `Studio.Star` | Reserved; not used in SD |
| `--border` | `#3C3B40` | `Studio.Border` | Panel and control borders |
| `--on-accent` | `#0A0A08` | `Studio.OnAccent` | Text on filled accent buttons |

### 2.2 The blue accent (D39)

Overlay's pink accent (`Studio.Accent` `#F94E94`) becomes blue. Overlay's pink-tinted
selection (`Studio.Selected` `#2C2028`) and its neutral focus (`Studio.Focus`) change
with it. Every blue comes from Overlay's existing reporting palette, so both products
stay in one family:

| Token | Value | Overlay origin | Use |
| --- | --- | --- | --- |
| `--accent` | `#58A6FF` | `Reporting.xaml` accent | Primary buttons, active tab line, selected outline, progress |
| `--accent-strong` | `#3694FF` | `Reporting.xaml` | Reserved for pressed states |
| `--focus` | `#91C5FF` | `Reporting.xaml` | Keyboard focus ring |
| `--selected` | `#173654` | `Report.Selected` | Selected row, item, navigation entry |
| `--hover` | `#263240` | `Reporting.xaml` | Hover background |
| `--selected-soft` | `#101C2A` | New, between `--selected` and `--surface` | Large selected areas |

The hero panel gradient (`#0E2238` → `#101318`) and the project cover gradients are new.
They give projects the same cover role that Profiles have in Overlay.

## 3. Typography

Noto Sans, as in Overlay, with Overlay's type scale:

| Role | Size | Weight |
| --- | --- | --- |
| Page title | 40 px | Bold |
| Card title | 23 px | SemiBold |
| Section | 20 px | SemiBold |
| Body | 14 px | Regular |
| Small and labels | 12 px | Regular; SemiBold uppercase for eyebrows |

Eyebrows (`GESTIÓN GLOBAL`, `TU BIBLIOTECA`) sit above page titles, as in Overlay's
Studio pages.

## 4. Layout and window chrome

- Custom window chrome with a 34 px caption, an explicit «Salir de CrossVoice Clipper»
  action, and minimize, maximize and close, as in Overlay.
- A 180 px sidebar with the brand mark, global navigation, «Informes» at the bottom and
  a short tagline.
- A 32 px footer with a rotating «Consejo:» tip in the center and the current context
  on the right, as Overlay's tips footer.
- Content padding 26 px top, 32 px right, 18 px bottom, 38 px left.
- Mockups are drawn at 1600 × 900 logical pixels.

## 5. Components

| Component | Geometry and behavior |
| --- | --- |
| Button | Radius 7, padding 9–10 × 15, minimum height 40. Default: surface with a border. Primary: filled accent with dark text. Compact: height 32. Danger: error text. |
| Field and select | Radius 7, minimum height 40, `--secondary` border; placeholders use `--muted` and `--border`. |
| Panel | `--surface`, radius 8, padding 18; `tight` padding 12; `raised` uses `--raised`; `hero` uses the blue gradient. |
| Tabs | 14 px labels; the active tab gets a 3 px accent line underneath, as in Overlay; optional count badge. |
| Navigation entry | Radius 7; the selected entry uses `--selected` with an accent border. |
| Chip | Radius 6, 12 px; the selected chip uses an accent border and `--selected`. |
| Status pill | Radius 15, 12 px, colored text and border: `ok`, `warn`, `err`, `info`. |
| Table | 12 px secondary headers, 13 px cells; the selected row gets `--selected` and a 2 px accent bar on the left. |
| Progress bar | 6 px, `--raised` track, accent fill; green fill when complete. |
| Toggle and slider | Toggle on in `--active`; slider fill in accent with a light thumb. |
| Waveform | Dark blue panel; selected range in accent with draggable handles; context outside the range in grey-blue. |
| Project cover | Square with initials over a gradient, 96, 64 or 40 px, as Overlay's Profile covers; or the project's image, whole over `#0B1016`, with the same rounded corners (D254). |
| Modal | Radius 10 on a dark scrim, used for multi-step dialogs. |

## 6. States and language

| State | Color | Example |
| --- | --- | --- |
| Done or safe | `--active` | «✓ Preparada», «✓ Verificado» |
| Needs the user | `--warning` | «● 59 por revisar», «● Faltan muestras» |
| Running | `--accent` | «● Extrayendo 2 de 3», «● Descargando 46 %» |
| Failed | `--error` | Errors and destructive actions |

Lessons from the prototype assessment that the visual system applies:

- plain-language states, with technical detail behind a collapsed «Detalles técnicos»;
- every project and page says what to do next («Siguiente paso»);
- numbers shown on different screens agree with each other;
- one color per meaning across all screens.

## 7. Components added in S0 (D58)

The S0 mockups needed components the SD screens did not. Their CSS reference is
[s0.css](../s0-foundation-20261118/s0.css), next to the S0 mockups. Their WPF version is
in `src/CrossVoiceClipper.Desktop/Theme/Controls.xaml`.

| Component | Geometry and behavior |
| --- | --- |
| Banner | `--surface` panel, radius 8; the error variant uses `#1C1213` with an `#6B3434` border and an alert icon; title 15 SemiBold, text 13 secondary, compact actions below. For a condition that blocks the page (16 A). |
| Context menu | `--raised`, radius 8, padding 6, items 9 × 10 with icon, label and an optional key hint; hover `--hover`; a danger item in `--error`; separators in `--border`. |
| Field states | Focus: `--focus` border. Invalid: `--error` border, with the message below the field in `--error`. Read-only: `--raised` background. Placeholder text follows the field's padding. |
| Radio card | Bordered option, radius 8, with a ring and a title and description; the chosen card gets an accent border and `--selected-soft` (15 C). |
| Secondary window | `--window` background, radius 8, a 34 px caption with title and close, body padding 22 (14 A, 16 A). |
| Modal card | `--surface`, radius 10, padding 26–28, with a shadow over the darkened main window (13 A, 15 C). |
| Danger button, filled | `#3A1C1D` fill, `#8A4040` border, `--error` SemiBold text, for a confirmation that removes something. |
| Chips as filters | The SD chip used as a single-choice filter (16 A). |
| Disabled tab and navigation entry | Grey text (`#5E5D64` tabs, `#6E6D75` navigation) with a «coming in a future version» tooltip (17 B). |
| Technical text | Consolas or Cascadia Mono 12 on `#0D0F12`, in diagnostics only. |
| Empty state | A 64 px rounded icon tile on `--selected-soft` with an accent border, a 24–28 px title and a secondary sentence. |
| Language choice | Flag (22 × 16, Overlay's images) and native name, in the selected value and in the list (D59). |
| Loading screen | 300 × 340, radius 12, a radial background from `#15202E` at the top to `#0A0B0E`, border `#58A6FF` at 16 %. It runs Overlay's «shuffling layers» with `#EEF3FA` glass outlines and a live layer from `#7DB9FF` through `#58A6FF` to `#3694FF`, drawing Clipper's logo bars in `#0A0A08`. Phrases are 14 SemiBold in `#F2F6FC` (screen 18 B, D59). |

## 8. Open in later slices

- Color themes: they follow Overlay's, since I have no theme preference (D39).
  SD draws only the dark appearance shown by the published Studio.
- English copy: the mockups are in Spanish; S0 adds catalogs for Spanish and English
  (D10).
- Exact WPF implementation, focus visuals and animations: S0.
