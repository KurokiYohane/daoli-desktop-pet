# 说的道理.pet 和 古神/*.pet → 压缩图/*.px：同样的动画，图更小，读出来不用解 JPEG。原文件不动
#   .中.px  高 320，正常模式、个头不大时用（只有说的道理有）
#   .轻.px  轻量模式用：尺寸不到一半，道理一张不少（每秒 20 帧），古神 12 帧
# 每帧自带 255 色色表，每行只存有东西的那一段。
# python 压图.py [名字…]。重做过 .pet 之后要再跑一次；没有压缩图时程序会用原图
import os, sys, glob, struct, io
import numpy as np
from PIL import Image
from concurrent.futures import ProcessPoolExecutor
HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); OUT = os.path.join(HERE, '压缩图')

def read(f):
    b = open(f, 'rb').read(); w, h, fps, total, n = struct.unpack('<5i', b[4:24]); p = 24; fr = []
    for _ in range(n): s, l = struct.unpack('<2i', b[p:p + 8]); fr.append((s, b[p + 8:p + 8 + l])); p += 8 + l
    return w, h, fps, total, fr

def pick(px, n):   # N×4 → 色表和每个点的编号
    if len(px) == 0: return np.zeros((0, 4), np.uint8), np.zeros(0, np.uint8)
    rgb = Image.fromarray(px[None, :, :3].copy(), 'RGB').quantize(n, Image.Quantize.MEDIANCUT, kmeans=2, dither=Image.Dither.NONE)
    i = np.asarray(rgb)[0].astype(np.int64); k = int(i.max()) + 1; c = np.maximum(np.bincount(i, minlength=k), 1)
    return np.stack([np.rint(np.bincount(i, px[:, j], k) / c) for j in range(4)], 1).astype(np.uint8), i.astype(np.uint8)

def pack(jpg, w, h, w2, h2):
    im = Image.open(io.BytesIO(jpg)).convert('RGB'); half = [np.asarray(im.crop((s * w, 0, s * w + w, h)).resize((w2, h2), Image.LANCZOS)) for s in (0, 1)]   # 两半分开缩，中缝不串色
    a = half[1][:, :, 1].astype(np.int32); a = np.where(a < 14, 0, np.where(a > 242, 255, a)); px = np.concatenate([np.minimum(half[0], a[:, :, None]), a[:, :, None]], 2).astype(np.uint8)
    solid, edge = a == 255, (a > 0) & (a < 255); idx = np.zeros((h2, w2), np.uint8); pal = np.zeros((1, 4), np.uint8)
    # 半透明的边按透明度分三段，各自配色，免得边上发脏
    for m, n in ((solid, 191), (edge & (a < 85), 20), (edge & (a >= 85) & (a < 170), 20), (edge & (a >= 170), 24)):
        p, i = pick(px[m], n); idx[m] = i.astype(np.int32) + len(pal); pal = np.concatenate([pal, p])
    pal = pal.astype(np.uint32); pal[:, :3] = np.minimum(pal[:, :3], pal[:, 3:]); out = [struct.pack('<i', len(pal)), (pal[:, 3] << 24 | pal[:, 0] << 16 | pal[:, 1] << 8 | pal[:, 2]).astype('<u4').tobytes()]
    for r in idx:
        on = np.flatnonzero(r); l, e = (on[0], on[-1] + 1) if len(on) else (0, 0); out.append(struct.pack('<2H', l, e - l) + r[l:e].tobytes())
    return b''.join(out)

def small(f, tag, k, step):
    w, h, fps, total, fr = read(f); w2, h2 = max(8, round(w * k)), max(8, round(h * k)); out = []; last = -1
    for t in range(0, total, step):
        i = max(j for j, (s, _) in enumerate(fr) if s <= t)
        if i == last: continue
        last = i; out.append((t, pack(fr[i][1], w, h, w2, h2)))
    name = os.path.splitext(os.path.basename(f))[0]; to = os.path.join(OUT, name + tag + '.px'); tmp = to + '.tmp'
    with open(tmp, 'wb') as o:
        o.write(b'SDPX' + struct.pack('<5i', w2, h2, fps, total, len(out))); p = 24 + 12 * len(out)
        for t, e in out: o.write(struct.pack('<3i', t, p, len(e))); p += len(e)
        for _, e in out: o.write(e)
    os.replace(tmp, to)
    return '%s%s %dx%d %d 帧 %d → %d KB' % (name, tag, w2, h2, len(out), os.path.getsize(f) // 1024, os.path.getsize(to) // 1024)

def run(j): return small(*j)

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); me = os.path.join(HERE, '说的道理.pet'); jobs = []
    for f in [me] + sorted(glob.glob(os.path.join(HERE, '古神', '*.pet'))):
        if len(sys.argv) > 1 and not any(a in os.path.basename(f) for a in sys.argv[1:]): continue
        w, h = struct.unpack('<2i', open(f, 'rb').read(12)[4:])
        if f == me: jobs += [(f, '.中', 320 / h, 1), (f, '.轻', 210 / h, 1)]
        else: jobs.append((f, '.轻', 160 / max(w, h), 2))
    with ProcessPoolExecutor(2) as ex:
        for l in ex.map(run, jobs): print(l, flush=True)
