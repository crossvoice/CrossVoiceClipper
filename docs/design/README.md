# Design

Visual design for CrossVoice Clipper (D52, D53). Every slice with interface work first
proposes PNG mockups and gets them approved, then implements them.

| Folder | Content | State |
| --- | --- | --- |
| [visual-system](visual-system/VISUAL-SYSTEM.md) | Colors, typography, components and states, with [clipper.css](visual-system/clipper.css) as the executable reference | Accepted (D56) |
| [sd-visual-direction-20261118](sd-visual-direction-20261118/README.md) | Mockups of the main screens with alternatives | Accepted (D55, D56) |
| [s0-foundation-20261118](s0-foundation-20261118/README.md) | Slice S0 screens: first start, empty projects, create, rename and delete, settings, errors and diagnostics | Chosen (D58) |
| [s1-models-20261118](s1-models-20261118/README.md) | Slice S1 screens: the Models page, the first-start model download and its problems | Chosen (D65) |
| [s2-categories-20261118](s2-categories-20261118/README.md) | Slice S2 screens: categories and templates, project creation with a template, project categories and audio, template update, settings | Chosen (D69); template update removed by D83 |
| [s3-sources-20261118](s3-sources-20261118/README.md) | Slice S3 screens: the Sources tab, adding a source, and a file's preview, range and language | Chosen (D80) |
| [s4-voices-20261119](s4-voices-20261119/README.md) | Slice S4 screens: the Voices tab, the single-voice question, preparation in Sources and the graphics card choice | Chosen (D87) |
| [s5-extraction-20261119](s5-extraction-20261119/README.md) | Slice S5 screens: extraction and the read-only Library | Chosen (D105) |
| [s7-library-editing-20261119](s7-library-editing-20261119/README.md) | Slice S7 screens: the Library with the clip editor, trimming, splitting and joining, the editor's states, extracting again | Chosen (D111, D112) |
| [s8-exports-20261120](s8-exports-20261120/README.md) | Slice S8 screens: exporting a project, the export profiles, what can happen while exporting, names, catalog and the Overlay page | Chosen (D120) |
| [s9-robustness-20261207](s9-robustness-20261207/README.md) | Slice S9 screens: choosing the audio track, what can happen with tracks, notices and corrected messages | Chosen (D131) |
| [s10-reports-20261207](s10-reports-20261207/README.md) | Slice S10 screens: where a report starts, the report form, the new-version notice, what can happen when sending | Chosen (D138) |
| [l2-web-20261208](l2-web-20261208/README.md) | Slice L2 screens the web client adds: the folder browser served by the Host, «already open in the other client», reconnecting, and what can happen with them | Chosen (D147) |
| [assets](assets/fonts) | Noto Sans fonts copied from Overlay, with their license | — |

Conventions:

- one folder per mockup set: `<topic>-<date>/`, with `build.py`, `render.ps1`,
  `html/`, `png/` and a README that records the alternatives and my choice;
- mockups are HTML rendered to PNG with headless Edge;
- the visual reference is CrossVoice Overlay's latest published version, never its
  older mockups.
