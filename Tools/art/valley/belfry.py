# The artist's belfry with the bell and the dark taken out of its arch, so the real bell hangs behind it (LuminarSceneBuilder.Bell.cs has the same outline). python3 belfry.py <his belfry.png> <out.png>
import sys, numpy as np
from PIL import Image, ImageDraw
LEFT = [(326, 290), (303, 306), (288, 318), (274, 330), (264, 342), (256, 354), (238, 390), (226, 426), (216, 462), (215, 486), (215, 712)]; RIGHT = [(326, 290), (346, 306), (364, 318), (377, 330), (387, 342), (394, 354), (413, 390), (425, 426), (436, 462), (437, 486), (437, 712)]
im = np.array(Image.open(sys.argv[1]).convert('RGBA')); m = Image.new('L', (im.shape[1] * 4, im.shape[0] * 4)); ImageDraw.Draw(m).polygon([(x * 4, y * 4) for x, y in LEFT + RIGHT[::-1]], fill=255); m = np.array(m.resize((im.shape[1], im.shape[0]), Image.LANCZOS)) / 255.
im[..., 3] = (im[..., 3] * (1 - m)).astype(np.uint8); im[m > .5, :3] = (196, 178, 142); Image.fromarray(im).save(sys.argv[2])
# and his bell's own bronze, unrolled: its left half and its right, row by row, for the real one to wear (bellskin.jpg, if a third name is given)
if len(sys.argv) > 3:
    from scipy.ndimage import map_coordinates as mc
    src = np.array(Image.open(sys.argv[1]).convert('RGB')).astype(float); R = [(402, 30), (415, 52), (430, 60), (470, 66), (510, 70), (545, 78), (560, 90), (572, 97), (590, 97)]; ys, rs = np.array(R, float).T; v, u = np.meshgrid(np.linspace(0, 1, 256), np.linspace(-.58, .58, 512), indexing='ij'); y = 412 + v * (582 - 412); half = np.interp(y, ys, rs); x = 325 + np.sin(u * np.pi / 2) * half
    out = np.stack([mc(src[..., i], [y, x], order=1) for i in range(3)], 2); Image.fromarray(out.clip(0, 255).astype(np.uint8)).save(sys.argv[3], quality=92)
