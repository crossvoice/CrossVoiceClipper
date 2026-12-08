# Linux archive fixtures (L1)

`ffmpeg-fixture.tar.xz` has the layout of BtbN's static FFmpeg build for Linux (`<top>/bin/ffmpeg`, `ffprobe`, `ffplay`,
`doc/`, `LICENSE.txt`) with a line of text in place of each program. It checks that Clipper reads an xz archive and takes
only FFmpeg's two programs and its license. Made with Python's `tarfile` (GNU format, xz).
