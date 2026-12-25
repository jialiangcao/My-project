"""Makes the plain frames for the UI, and dulls the ability pictures from icons.py to match.
Run from the project folder: python3 docs/ui-art/frames.py"""
import glob, os
import numpy as np
from PIL import Image
SOURCE, ART = 'docs/ui-art/out/', 'Assets/_Game/Art/UI/'

def white(name, alpha):
    alpha = (np.clip(alpha, 0, 1) * 255).astype('uint8')
    Image.fromarray(np.dstack([np.full(alpha.shape, 255, 'uint8')] * 3 + [alpha])).save(ART + name + '.png')

n = 64
y, x = np.mgrid[0:n, 0:n]
edge = np.minimum(np.minimum(x, y), np.minimum(n - 1 - x, n - 1 - y))
white('Frame', (edge < 4) * 1.0)  # A thin line that stays thin when stretched.

n = 256
y, x = np.mgrid[0:n, 0:n] / (n - 1) * 2 - 1
white('EdgeShade', np.clip(np.maximum(abs(x), abs(y)) - 0.35, 0, 1) ** 2 * 1.6)  # Darkens the rim of a slot.
white('Vignette', np.clip((np.hypot(x, y) - 0.45) / 0.95, 0, 1) ** 1.4)
x, y = np.meshgrid(np.linspace(-1, 1, 512), np.linspace(-1, 1, 64))
white('Fade', np.clip((1 - abs(x)) * 1.8, 0, 1) * np.clip((1 - abs(y)) * 1.6, 0, 1))  # A soft dark band behind text.
white('White', np.ones((8, 8)))

for path in glob.glob(SOURCE + '*.png'):
    name = os.path.basename(path)
    if name in ('sheet.png', 'Skull.png'): continue
    c = np.asarray(Image.open(path).convert('RGB').resize((256, 256), Image.LANCZOS)) / 255.
    grey = (c @ [0.3, 0.59, 0.11])[..., None]
    c = grey + (c - grey) * 0.42                             # Less color,
    c = np.clip(c * 0.9, 0, 1) ** 1.2 * [1.0, 0.96, 0.89]    # a little darker and warmer.
    Image.fromarray((np.clip(c, 0, 1) * 255).astype('uint8')).save(ART + 'Icons/' + name)
