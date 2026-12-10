# The wiki's source

These pages are the source of `crossvoice/CrossVoiceClipper`'s GitHub wiki (D206): the user's guide, every page in English and
Spanish, with `_Sidebar.md` and the screenshots in `images/`. Links between pages use wiki page names, so they work in the wiki, not
in this folder.

- **Screenshots** are real screens rendered off-screen by `tools/ui-render` with its demo project and a neutral temporary folder, so
  no path of my PC shows, reduced to 1280 px.
- **Animations:** each section page and the home pages open with a short GIF of the same real screens in sequence, one caption
  per step in the page's language (`images/demo-*.gif`, 960 px).
- **Publishing:** the wiki is its own repository, `CrossVoiceClipper.wiki.git`. Copy every file here except this README into a
  clone of it, commit as Mateo, run `tools/publish/scan_history.py` over that clone with the private patterns, and push only when it
  finds nothing. A publication is a push of its own.
- **Keeping it current:** the pages name no version and link to the latest release; a release that changes what a page describes
  updates that page in the same slice.
