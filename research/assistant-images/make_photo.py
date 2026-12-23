"""Makes a capture look like a phone's photo of the screen: a slight angle, a little blur and noise, uneven light, a dark edge around the monitor.

python make_photo.py <capture.png> <photo.png> [seed]"""
import random, sys
from PIL import Image, ImageFilter, ImageEnhance

src, out = sys.argv[1], sys.argv[2]
rnd = random.Random(int(sys.argv[3]) if len(sys.argv) > 3 else 1)
im = Image.open(src).convert("RGB")
w, h = im.size
# The screen inside a dark frame, seen from a little to one side and below.
canvas = Image.new("RGB", (w, h), (12, 12, 14))
screen = im.resize((int(w * 0.86), int(h * 0.86)), Image.LANCZOS)
sw, sh = screen.size
d = lambda: rnd.uniform(-0.035, 0.035)
quad = [(-sw * d(), -sh * abs(d())), (-sw * abs(d()), sh * (1 + abs(d()))), (sw * (1 + abs(d())), sh * (1 + d())), (sw * (1 + d()), -sh * abs(d()))]
screen = screen.transform((sw, sh), Image.QUAD, [c for p in quad for c in p], Image.BICUBIC)
screen = screen.rotate(rnd.uniform(-2.5, 2.5), Image.BICUBIC, expand=False, fillcolor=(12, 12, 14))
canvas.paste(screen, ((w - sw) // 2, (h - sh) // 2))
# Light that falls off to one side, blur and sensor noise.
light = Image.linear_gradient("L").rotate(rnd.choice([90, -90, 0, 180])).resize((w, h))
canvas = Image.composite(canvas, ImageEnhance.Brightness(canvas).enhance(0.72), light)
canvas = canvas.filter(ImageFilter.GaussianBlur(1.3))
noise = Image.effect_noise((w, h), 18).convert("RGB")
canvas = Image.blend(canvas, noise, 0.06)
canvas = ImageEnhance.Contrast(canvas).enhance(0.92)
canvas.save(out)
print(out)
