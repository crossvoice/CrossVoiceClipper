# The wiki's source

These pages are the source of `crossvoice/CrossVoiceClipper`'s GitHub wiki (D206): the user's guide, every page in English and
Spanish, with `_Sidebar.md` and the screenshots in `images/`. Links between pages use wiki page names, so they work in the wiki, not
in this folder.

- **Screenshots and animations** come from the web client's real screens, taken by its checks with a large window and a neutral
  folder, so no path of my PC shows (in `src/CrossVoiceClipper.Web`: `CLIPPER_SHOT_SIZE=1920x1200`, `CLIPPER_FIXTURE_ROOT=C:\CrossVoice-demo`,
  `CLIPPER_EVIDENCE=<folder>`, `npx playwright test`). `tools/wiki/Build-WikiImages.ps1 -Screens <folder>\screens` then writes the
  images (1280 px, cut where a screen would show a folder of the PC) and the animations (`images/demo-*.gif`, 960 px, one screen per
  step with «n/N» and the step in the page's language), as `tools/wiki/wiki-images.json` lists them. Every image is looked at
  before publishing: a path, a user name or a file of my own never shows. The first step of the first start has no screenshot,
  since it offers the library inside the PC's own Documents folder.
- **Publishing:** the wiki is its own repository, `CrossVoiceClipper.wiki.git`. Copy every file here except this README into a
  clone of it, commit as Mateo, run `tools/publish/scan_history.py` over that clone with the private patterns, and push only when it
  finds nothing. A publication is a push of its own.
- **Keeping it current:** the pages name no version and link to the latest release. The assistant answers from them, so any change in
  what Clipper does or shows updates its pages in both languages in the same change (D264). The screenshots and the public wiki follow
  each release (D207).
