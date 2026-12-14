"""Recolours an AI-generated statue texture as dark bronze and derives a normal map from it.
Usage: make_bronze_textures.py in_basecolor.png out_dir
Keeps the generator's fine detail (face, clothing folds, writing) but removes its blotchy camouflage colours."""
import sys, numpy as np, cv2
src, out = sys.argv[1], sys.argv[2]
im = cv2.imread(src); g = cv2.cvtColor(im, cv2.COLOR_BGR2GRAY).astype(np.float32) / 255
low = cv2.GaussianBlur(g, (0, 0), 40)
flat = np.clip(0.42 + (g - low) * 2.2 + (low - low.mean()) * 0.35, 0, 1)
stops = [(0.0, (8, 12, 20)), (0.35, (20, 32, 55)), (0.6, (36, 62, 98)), (0.85, (66, 105, 150)), (1.0, (100, 145, 185))]   # BGR dark bronze -> gold
x = np.array([s[0] for s in stops]); col = np.zeros(g.shape + (3,), np.float32)
for c in range(3): col[..., c] = np.interp(flat, x, [s[1][c] for s in stops])
cv2.imwrite(out + '/bronze_basecolor.png', col.astype(np.uint8))
h = cv2.GaussianBlur(g, (0, 0), 1.2)
dx = cv2.Sobel(h, cv2.CV_32F, 1, 0, ksize=3); dy = cv2.Sobel(h, cv2.CV_32F, 0, 1, ksize=3)
n = np.dstack([-dx * 2.0, -dy * 2.0, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
cv2.imwrite(out + '/bronze_normal.png', ((n * 0.5 + 0.5) * 255).astype(np.uint8)[..., ::-1])
