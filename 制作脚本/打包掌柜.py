# 小卖部掌柜（NYN 姐贵）的动画、店面、语音，从 绿幕古神/nyn 里的 GB/BB 视频做成 掌柜 文件夹。
# 用法：python 打包掌柜.py [画|贴|话] [名字…]，要 numpy、pillow、scipy；FFMPEG 用环境变量指定
import os, sys, glob, io, struct, subprocess
import numpy as np
from PIL import Image
from scipy import ndimage
HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); SRC = os.path.join(HERE, '绿幕古神', 'nyn'); OUT = os.path.join(HERE, '掌柜'); FF = os.environ.get('FFMPEG', 'ffmpeg'); FPS = 12; BOX = 260
# 名字 BV号 起 止 裁剪 x0 y0 x1 y1 循环(1 找首尾接得上的一段，0 整段放一遍)
ANIM = '''
待机 BV1xANUzVE9J 14.2 19.0 .3 0 .72 1 1
坐着 BV1bx411476N 4.4 9.9 .28 0 .75 1 1
招呼 BV1xANUzVE9J 20.1 23.4 .3 0 .72 1 1
蹦跶 BV1xANUzVE9J 24.2 30.4 .25 0 .75 1 1
跳舞 BV1Mv4y1U7bC 3.3 9.5 .25 0 .75 1 1
怪舞 BV1Qa4y1y7Pm 2.4 9.6 .22 .06 .78 1 1
转圈 BV1Qx41137ac 1.2 8.4 .25 0 .75 1 1
踢腿 BV1Qx41137ac 15.2 17.6 .25 0 .8 1 1
蛋舞 BV19N411Y7ej 3.5 10.3 .25 0 .8 1 1
推磨 BV1jt411R7oU .7 5.6 .25 0 .8 1 1
笑弯 BV1yx41177Rj .1 3.4 .2 0 .8 1 0
奶酪 BV1NV4dedEVr 2.05 7.4 0 0 1 1 0
熬夜 BV1bx411476N 18.4 22.4 .365 0 .69 .93 1
'''
# 表情贴：一张不动的
PASTE = '''
贴欢迎 3.5
贴犯困 8
贴没有 12.5
贴有的 17
贴没办法 21.4
贴呜呜 25.8
贴对不起 30.2
贴喜欢 34.6
贴笨笨 43.4
'''
# 名字 BV号 起 止。话写在 掌柜台词.txt 里
VOICE = '''
欢迎光临 BV1As411U7V5 261.25 263.1
是欢迎 BV1As411U7V5 276.15 277.5
没有 BV1As411U7V5 279.9 281.1
没有2 BV1As411U7V5 284.1 285.3
没 BV1As411U7V5 286.9 287.84
没办法 BV1As411U7V5 290.2 293.15
卖光了 BV1As411U7V5 293.05 295.6
板巧 BV1As411U7V5 306.95 309.7
多谢惠顾 BV1As411U7V5 312.9 314.6
没干劲 BV1S741147Yt 25.05 27.6
头笨笨 BV1S741147Yt 30.7 33.7
墨镜有 BV1GW411s7YL 42.3 44.5
这个怎么样 BV1GW411s7YL 44.5 47.6
那小麦粉 BV1GW411s7YL 47.6 49.3
买香肠 BV1GW411s7YL 49.3 51.6
真时髦 BV1GW411s7YL 51.6 53.9
都这么说 BV1GW411s7YL 63.5 66.0
不行 BV1GW411s7YL 67.7 69.7
吃拉面 BV1GW411s7YL 69.7 73.0
巧克力雪糕 BV1GW411s7YL 73.0 75.5
别闹 BV1GW411s7YL 75.5 78.0
没流行 BV1GW411s7YL 80.6 82.8
搞不懂 BV1GW411s7YL 82.8 85.4
新来的 BV1GW411s7YL 88.1 90.3
好谢谢 BV1GW411s7YL 92.5 94.3
哈诶 BV1GW411s7YL 94.3 95.9
咬舌头 BV1GW411s7YL 101.5 104.2
这样啊 BV1GW411s7YL 104.2 106.5
边吃边说 BV1GW411s7YL 120.1 125.0
干不下去 BV1GW411s7YL 125.1 127.0
呜呜 BV1GW411s7YL 127.0 128.9
可爱吧 BV1GW411s7YL 128.9 131.0
冷 BV1GW411s7YL 131.0 132.5
没人来 BV1GW411s7YL 135.6 137.3
我普通 BV1GW411s7YL 137.3 139.6
别干了 BV1GW411s7YL 139.6 142.0
惯犯 BV1GW411s7YL 150.9 153.5
吃饭呢 BV1GW411s7YL 153.5 155.6
等一下 BV1GW411s7YL 162.6 164.0
萝卜 BV1GW411s7YL 164.0 166.0
报警 BV1GW411s7YL 166.0 168.0
笨也会 BV1GW411s7YL 173.6 177.4
去二次元 BV1GW411s7YL 177.4 179.8
炒冷饭 BV1GW411s7YL 179.8 182.5
'''
def run(*a): return subprocess.run([FF, '-v', 'error', '-y', *a], check=True, capture_output=True).stdout
def src(bv): return glob.glob(os.path.join(glob.escape(SRC), '*%s*.mp4' % bv))[0]
def soft(d, lo, hi): return np.clip((d - lo) / (hi - lo), 0, 1)
yy = lambda p: (p * (.299, .587, .114)).sum(-1); chroma = lambda p: np.stack([(p[..., 2] - yy(p)) * .564, (p[..., 0] - yy(p)) * .713], -1)
def grab(bv, a, b, c, fps=FPS, big=1.35):
    f = src(bv); W, H = Image.open(io.BytesIO(run('-ss', str(a), '-i', f, '-frames:v', '1', '-f', 'image2pipe', '-c:v', 'png', '-'))).size; x, y, w, h = int(c[0] * W), int(c[1] * H), int((c[2] - c[0]) * W), int((c[3] - c[1]) * H); k = min(1, BOX * big / max(w, h)); w2, h2 = int(w * k) & ~1, int(h * k) & ~1
    return np.frombuffer(run('-ss', str(a), '-t', str(b - a), '-i', f, '-an', '-vf', 'crop=%d:%d:%d:%d,scale=%d:%d:flags=area,fps=%d' % (w, h, x, y, w2, h2, fps), '-pix_fmt', 'rgb24', '-f', 'rawvideo', '-'), np.uint8).reshape(-1, h2, w2, 3)
def key(f, tidy=.02):   # 底色 = 边上一圈最常见的颜色，蓝幕绿幕都行
    e = np.concatenate([f[0][:6].reshape(-1, 3), f[0][:, -6:].reshape(-1, 3)]); k = np.median(e, 0).astype(float); ch = int(k.argmax()); kc = chroma(k); out = []
    for p in f:
        p = p.astype(np.float32); a = soft(np.sqrt(((chroma(p) - kc) ** 2).sum(-1)), 34, 66); lb, n = ndimage.label(a > .3)
        if n: z = np.bincount(lb.ravel()); z[0] = 0; a = a * ndimage.binary_dilation(np.isin(lb, np.where(z > z.max() * tidy)[0]), iterations=3)
        o = [i for i in range(3) if i != ch]; lim = np.maximum(p[..., o[0]], p[..., o[1]]); p[..., ch] -= np.maximum(0, p[..., ch] - lim * 1.05 - 5) * np.where(a < .98, 1, .5); out.append(np.dstack([p * a[..., None], a * 255]).clip(0, 255).astype(np.uint8))
    return out
def save(name, ims, fps):
    box = [9999, 9999, 0, 0]
    for c in ims:
        m = c[..., 3] > 70; r, t = np.where(m.sum(1) > 1)[0], np.where(m.sum(0) > 1)[0]
        if len(r) and len(t): box = [min(box[0], t[0]), min(box[1], r[0]), max(box[2], t[-1] + 1), max(box[3], r[-1] + 1)]
    bw, bh = box[2] - box[0], box[3] - box[1]; s = min(1, BOX / bh, BOX * 1.3 / bw); w, h = max(2, int(bw * s)), max(2, int(bh * s)); fr = []
    for c in ims:
        r, g, b, a = [x.resize((w, h), Image.LANCZOS) for x in Image.fromarray(c[box[1]:box[3], box[0]:box[2]], 'RGBA').split()]; o = Image.new('RGB', (w * 2, h)); o.paste(Image.merge('RGB', (r, g, b)), (0, 0)); o.paste(Image.merge('RGB', (a, a, a)), (w, 0)); e = io.BytesIO(); o.save(e, 'JPEG', quality=80, subsampling=0); fr.append(e.getvalue())
    os.makedirs(OUT, exist_ok=True)
    with open(os.path.join(OUT, name + '.pet'), 'wb') as o:
        o.write(b'SDDL' + struct.pack('<5i', w, h, fps, len(fr), len(fr)))
        for i, e in enumerate(fr): o.write(struct.pack('<2i', i, len(e)) + e)
    print(name, '%dx%d' % (w, h), len(fr), '帧', sum(map(len, fr)) // 1024, 'KB', flush=True)
def anim(row):
    n, bv, *v = row.split(); a, b, *c = map(float, v); f = grab(bv, a, b, c[:4])
    if c[4] and len(f) > 12:
        s = f[:, ::6, ::6].astype(np.int16).reshape(len(f), -1); m = len(f); _, i, j = min((np.abs(s[i] - s[j]).mean(), i, j) for i in range(0, max(1, m // 4)) for j in range(max(i + 8, m * 5 // 10), m)); f = f[i:j]
    save(n, key(f), FPS)
def paste(row): n, t = row.split(); save(n, key(grab('BV1Kx411L7Xe', float(t), float(t) + .2, (.15, 0, .85, 1), big=3)[:1], .004), 1)
def shop():
    W = 960; Image.open(io.BytesIO(run('-ss', '16.3', '-i', src('BV1fZ4y1V7LU'), '-frames:v', '1', '-vf', 'scale=%d:-2' % W, '-f', 'image2pipe', '-c:v', 'png', '-'))).convert('RGB').save(os.path.join(OUT, '店面.jpg'), quality=90)
def voice(row):
    n, bv, a, b = row.split(); a, b = float(a), float(b); SR = 44100; clean = 'highpass=f=130,afftdn=nr=%d:nf=-38:tn=1' % (14 if bv == 'BV1As411U7V5' else 10)
    x = np.frombuffer(run('-ss', str(a), '-t', str(b - a), '-i', src(bv), '-vn', '-ac', '1', '-ar', str(SR), '-af', clean, '-f', 's16le', '-'), np.int16) / 32768; h = SR // 100; r = np.sqrt((x[:len(x) // h * h].reshape(-1, h) ** 2).mean(1)); r = np.convolve(r, np.ones(3) / 3, 'same'); on = np.where(r > max(r.max() * .06, np.percentile(r, 10) * 2.2))[0]
    i, j = max(0, on[0] - 5) * h, min(len(r), on[-1] + 12) * h; x = x[i:j]; q = np.sqrt((x[:len(x) // h * h].reshape(-1, h) ** 2).mean(1)); q = q[q > q.max() / 8]; g = 10 ** ((-17 - 20 * np.log10(np.sqrt((q ** 2).mean()))) / 20); x = np.tanh(x * g * 1.05) * .92; e = SR // 50; x[:e // 2] *= np.linspace(0, 1, e // 2); x[-e * 2:] *= np.linspace(1, 0, e * 2)
    subprocess.run([FF, '-v', 'error', '-y', '-f', 's16le', '-ar', str(SR), '-ac', '1', '-i', '-', '-map_metadata', '-1', '-b:a', '112k', os.path.join(OUT, n + '.mp3')], input=(x * 32767).astype('<i2').tobytes(), check=True); print(n, '%.2f–%.2f' % (a + i / SR, a + j / SR), '%.2f 秒' % (len(x) / SR), flush=True)
def goods():   # 四样材料和掌柜头像：自己画的，跟店里那套画风一样粗黑边
    from PIL import ImageDraw
    K = 4; ink = (34, 26, 22, 255); wide = 5 * K
    def new(): m = Image.new('RGBA', (120 * K, 120 * K)); return m, ImageDraw.Draw(m)
    def poly(g, c, *p): p = [(x * K, y * K) for x, y in p]; g.polygon(p, c); g.line(p + p[:2], ink, wide, 'curve')
    def put(m, n): m.resize((120, 120), Image.LANCZOS).save(os.path.join(OUT, n + '.png'))
    m, g = new(); t = np.linspace(0, 2 * np.pi, 80); poly(g, (250, 236, 214, 255), *[(60 + 37 * np.sin(a) * (1 + .14 * np.cos(a)), 62 - 48 * np.cos(a)) for a in t]); g.ellipse([42 * K, 30 * K, 58 * K, 52 * K], (255, 250, 240, 255)); put(m, '鸡蛋')
    m, g = new(); poly(g, (48, 104, 214, 255), (28, 44), (92, 44), (92, 112), (28, 112)); poly(g, (74, 134, 236, 255), (28, 44), (40, 20), (80, 20), (92, 44)); poly(g, (238, 244, 252, 255), (40, 8), (80, 8), (80, 20), (40, 20)); poly(g, (250, 250, 250, 255), (28, 62), (92, 62), (92, 92), (28, 92)); g.arc([48 * K, 66 * K, 72 * K, 88 * K], 0, 360, (48, 104, 214, 255), 4 * K); put(m, '牛奶')
    m, g = new(); poly(g, (244, 206, 84, 255), (26, 26), (94, 26), (100, 110), (20, 110)); poly(g, (226, 178, 56, 255), (30, 10), (90, 10), (94, 26), (26, 26)); poly(g, (252, 246, 230, 255), (36, 46), (84, 46), (84, 90), (36, 90))
    for k in range(3): g.line([(60 * K, 84 * K), ((48 + k * 12) * K, 54 * K)], (196, 140, 40, 255), 4 * K); g.ellipse([(43 + k * 12) * K, 50 * K, (53 + k * 12) * K, 62 * K], (214, 160, 50, 255))
    put(m, '小麦粉')
    m, g = new(); poly(g, (92, 52, 30, 255), (22, 12), (98, 12), (98, 74), (22, 74))
    for x in range(3):
        for y in range(2): g.rectangle([(28 + x * 23) * K, (18 + y * 27) * K, (46 + x * 23) * K, (39 + y * 27) * K], (122, 74, 44, 255), (62, 34, 20, 255), 2 * K)
    poly(g, (206, 40, 46, 255), (18, 58), (34, 66), (50, 56), (66, 66), (84, 56), (102, 64), (102, 112), (18, 112)); g.rectangle([34 * K, 80 * K, 86 * K, 98 * K], (250, 214, 90, 255)); put(m, '板巧克力')
    b = open(os.path.join(OUT, '招呼.pet'), 'rb').read(); w, h = struct.unpack('<2i', b[4:12]); n = struct.unpack('<i', b[28:32])[0]; j = np.array(Image.open(io.BytesIO(b[32:32 + n])).convert('RGB')); c = np.dstack([j[:, :w], j[:, w:].mean(-1)]).astype(np.uint8); a = c[..., 3:].astype(float) / 255; c[..., :3] = np.where(a > .02, (c[..., :3] / np.maximum(a, .02)).clip(0, 255), 0); Image.fromarray(c[:int(h * .56)], 'RGBA').save(os.path.join(OUT, '掌柜.png'))
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); what = sys.argv[1] if len(sys.argv) > 1 else '全'; rest = sys.argv[2:]
    rows = lambda t: [r for r in t.strip().split('\n') if not rest or r.split()[0] in rest]
    if what in '全画':
        for r in rows(ANIM): anim(r)
        if not rest: shop()
    if what in '全画' and not rest: goods()
    if what in '全贴': [paste(r) for r in rows(PASTE)]
    if what in '全话': [voice(r) for r in rows(VOICE)]
