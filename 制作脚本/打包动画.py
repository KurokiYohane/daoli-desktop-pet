# 说的道理绿幕视频 → 说的道理.pet：抠绿幕、裁掉水印、去掉重复帧。
# 每帧一张 JPEG，左半是预乘颜色，右半是透明度。
import os, subprocess, struct, tempfile, glob, sys
import numpy as np
HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); ROOT = os.path.dirname(HERE)
FF = os.environ.get('FFMPEG') or os.path.join(ROOT, '音MAD PV 制作器', 'bin', 'ffmpeg.exe')   # 不在 otto-toolbox 里时，用环境变量 FFMPEG 指定
SRC = os.path.join(ROOT, '视频素材', '1321861288-1-192.mp4')
def ff(*a, **k): return subprocess.run([FF, '-v', 'error', '-y', *a], check=True, **k)
raw = ff('-i', SRC, '-an', '-vf', 'crop=584:720:358:0', '-pix_fmt', 'rgb24', '-f', 'rawvideo', '-', capture_output=True).stdout
a = np.frombuffer(raw, np.uint8).reshape(-1, 720, 584, 3); n = len(a)
box = [584, 720, 0, 0]; s = a[:, ::4, ::4].astype(np.int16)
for f in a[::3]:
    f = f.astype(np.int16); g = f[..., 1] - np.maximum(f[..., 0], f[..., 2]) < 110
    y = np.where(g.sum(1) > 3)[0]; x = np.where(g.sum(0) > 3)[0]
    box = [min(box[0], x[0]), min(box[1], y[0]), max(box[2], x[-1]), max(box[3], y[-1])]
x0, y0 = max(0, box[0] - 4) & ~1, max(0, box[1] - 8) & ~1; w, h = min(584, box[2] + 6) - x0 & ~1, min(720, box[3] + 3) - y0 & ~1
keep = [0] + [i for i in range(1, n) if np.abs(s[i] - s[i - 1]).mean() > .3]
# 原视频最后几秒是一张静止图：剪掉。再在开头 1 秒和结尾 1.5 秒里找最像的两帧接循环，看不出跳
gaps = [i for i, j in zip(keep, keep[1:] + [n]) if j - i > 9]
end = gaps[0] if gaps else n
flat = s.reshape(n, -1)
cut, first, last = min((np.abs(flat[j] - flat[i]).mean(), i, j) for i in range(30) for j in range(end - 45, end))
keep = [i for i in keep if first < i < last]; keep = [first] + keep; total = last - first
with tempfile.TemporaryDirectory() as t:
    ff('-i', SRC, '-an', '-filter_complex',
       'crop=%d:%d:%d:%d,chromakey=0x08FC26:0.13:0.06,despill=type=green:mix=0.5:expand=0,format=gbrap,premultiply=inplace=1,split[a][b];'
       '[a]format=gbrp[c];[b]alphaextract,format=gray,format=gbrp[m];[c][m]hstack,format=yuvj444p' % (w, h, 358 + x0, y0),
       '-c:v', 'mjpeg', '-q:v', '3', os.path.join(t, '%05d.jpg'))
    js = sorted(glob.glob(os.path.join(t, '*.jpg'))); assert len(js) == n, (len(js), n)
    with open(os.path.join(HERE, '说的道理.pet'), 'wb') as o:
        o.write(b'SDDL' + struct.pack('<5i', w, h, 30, total, len(keep)))
        for i in keep:
            d = open(js[i], 'rb').read(); o.write(struct.pack('<2i', i - first, len(d)) + d)
print('尺寸', w, h, '裁剪', x0, y0, '原片帧', n, '静止从', end, '循环', first, last, '接口差', round(float(cut), 2), '不同的帧', len(keep), 'MB', round(os.path.getsize(os.path.join(HERE, '说的道理.pet')) / 1e6, 1))
subprocess.run([sys.executable, os.path.join(HERE, '制作脚本', '压图.py'), '说的道理.pet'], check=True)   # 平时和轻量模式用的小图
