# Cookie☆ 来串门的那几位 → 古神/名字.pet + 名字.mp3。素材在 绿幕古神/曲奇 和 绿幕古神/nyn，蓝幕绿幕都行
# 用法：python 打包曲奇.py [名字…]，抠像用的是 打包掌柜.py 里那一套
import os, sys, subprocess, importlib
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); m = importlib.import_module('打包掌柜')
# 名字 | 画面视频 起 止 裁剪框 循环 | 声音视频 起 止（没有写 - 0 0）
GUEST = '''
喝茶灵梦 RU_ 0 4 .1 0 .9 1 1 BV1As411U7V5 78.1 81.3
逃跑魔理沙 逃げるUDK 0 1.6 .1 0 .95 1 1 BV1As411U7V5 131.6 135.8
正拳爱丽丝 正拳突きALC 0 4 0 0 1 1 1 BV1As411U7V5 287.8 289.8
劈叉爱丽丝 BV1Ks411Q7dV 2 8 .2 0 .8 1 1 BV1As411U7V5 254.8 257.8
冒泡萃香 裸踊り 0 2 .1 0 .9 1 1 sfx-shuwa 0 4
开车萃香 ドアハチロク 0 2 0 0 1 1 1 sfx-86 0 4
跑步铃仙 BV1db411a766 310.2 313.4 .3 0 .85 .8 1 - 0 0
冒牌铃仙 BV1db411a766 1137.5 1141 .3 0 .85 .8 1 - 0 0
小麦粉 BV11x411G74H .8 4.8 .1 0 .9 1 1 BV11x411G74H .8 4.8
牛乳 BV1ms411W72b 1.5 3.6 .1 0 .9 1 1 - 0 0
大妖精 BV12x41147fP 1 6 .1 0 .9 1 1 - 0 0
露米娅 RMA_ 0 1 0 0 1 1 1 - 0 0
炸毛灵梦 サケノミ 0 4 0 0 1 1 1 BV1As411U7V5 379.4 386.6
'''
# 行头：从 GB/BB 里裁下来的帽子、耳朵、假发，还有直接坐头上的。名字 | 出处 | 秒 | 裁剪框 | 要哪一块（h w 是 0–1 的位置，r g b 是颜色）
HAT = '''
灵梦的蝴蝶结|サケノミ|3|0 0 1 1|(r>150)&(g<95)&(b<95)&(h<.34)
魔理沙的帽子|BV1ps411H71B|70|.1 0 .9 1|(h<.30)&(w>.2)&(w<.86)&~((r-b>38)&(r>120))
老鼠耳朵|BV1xANUzVE9J|15|.3 0 .72 1|(h<.22)&((w<.33)|(w>.67))&((r<80)|(r-b>22))
铃仙兔耳|BV1db411a766|959|.25 0 .86 .8|(h<.235)&((w>.12)&(w<.42)|(w>.68)&(w<.97))&(b<r+14)
萃香的角|裸踊り|1|0 0 1 1|(h>.05)&(h<.30)&((w<.22)|(w>.66))&((r-b<75)|(b>r))
牛乳水手帽|BV1ms411W72b|3|.1 0 .9 1|(h<.21)&((r>150)|(h<.17-.10*(w>.5)*0))&(h<.235-.16*w)
小麦粉头巾|BV11x411G74H|2|.1 0 .9 1|(h<.62)&(r<70)&(b>40)|(h<.62)&(r+g+b<90)
大妖精假发|BV12x41147fP|3|.2 0 .7 .45|(h<.78)&((g>r+25)&(g>b+25)|(r>190)&(g>150)&(b<120)|(r+g+b<120)&(h<.3))
爱丽丝假发|BV1Ks411Q7dV|5|.2 0 .8 1|(h<.36)&((r-b>110)|(r-g>60)&(h<.2)|(r+g+b<120)&(h<.1))
露米娅假发|BV19k4y1z7aV|13|0 0 1 1|h<2
翡翠蛋|BV1db411a766|581|.4 0 .87 .8|h<2
铃仙的钟|BV1db411a766|149|.2 0 .87 .8|h<2
'''
SIT = {'⑨番茶罐': 'tea9.png 1', '琪露诺': 'cirnoRun.png 1', '小萃香': 'suikaChibi.png 7', '阿空': 'guideUtsuho.png 1', '曲奇鸡': 'cookieChickenRun.png 8', '八六': '@开车萃香', '掌柜坐头上': '$坐着', '掌柜蛋': '$圆蛋', 'ないです牌': '$贴没有', '头笨笨牌': '$贴笨笨'}
def hats(only):
    np, Image = m.np, m.Image; to = os.path.join(m.HERE, '掌柜', '行头'); os.makedirs(to, exist_ok=True)
    def put(n, c):   # c：没乘过透明度的 RGBA
        ys, xs = np.where(c[..., 3] > 60); c = Image.fromarray(c[ys.min():ys.max() + 1, xs.min():xs.max() + 1], 'RGBA'); k = min(1, 190 / c.width, 190 / c.height); c.resize((max(1, int(c.width * k)), max(1, int(c.height * k))), Image.LANCZOS).save(os.path.join(to, n + '.png'), optimize=True); print(n, c.size, flush=True)
    def flat(p): a = p[..., 3:].astype(float) / 255; q = p.copy(); q[..., :3] = np.where(a > .02, p[..., :3] / np.maximum(a, .02), 0).clip(0, 255); return q
    m.BOX = 300
    for row in HAT.strip().split('\n'):
        n, k, t, c, rule = row.split('|', 4)
        if only and n not in only: continue
        p = flat(m.key(m.grab(k, float(t), float(t) + .1, tuple(map(float, c.split())), big=1.6)[:1], .004)[0]); ys, xs = np.where(p[..., 3] > 70); p = p[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
        h = np.linspace(0, 1, p.shape[0])[:, None]; w = np.linspace(0, 1, p.shape[1])[None]; r, g, b = [p[..., i].astype(int) for i in range(3)]; ok = np.broadcast_to(eval(rule), p.shape[:2]) & (p[..., 3] > 40)
        if rule != 'h<2':
            ok = m.ndimage.binary_closing(ok, iterations=2) & (p[..., 3] > 40); lb, z = m.ndimage.label(ok); size = np.bincount(lb.ravel()); size[0] = 0; ok = np.isin(lb, np.where(size > size.max() * (.9 if n == '魔理沙的帽子' else .12))[0]); ok = m.ndimage.binary_fill_holes(ok) if n not in ('小麦粉头巾', '大妖精假发', '爱丽丝假发') else ok
        a = m.ndimage.gaussian_filter(ok.astype(float), .7); p[..., 3] = np.minimum(p[..., 3], (a * 255).clip(0, 255)).astype(np.uint8); put(n, p)
    for n, v in SIT.items():
        if only and n not in only: continue
        if v[0] in '@$':
            f = os.path.join(m.HERE, '古神' if v[0] == '@' else '掌柜', v[1:] + '.pet'); q = open(f, 'rb').read(); w, h = m.struct.unpack('<2i', q[4:12]); l = m.struct.unpack('<i', q[28:32])[0]; j = np.array(Image.open(m.io.BytesIO(q[32:32 + l])).convert('RGB')); put(n, flat(np.dstack([j[:, :w], j[:, w:].mean(-1).astype(np.uint8)])))
        else: f, k = v.split(); j = np.array(Image.open(m.src(f)).convert('RGBA')) if False else np.array(Image.open(os.path.join(m.HERE, '绿幕古神', '曲奇', f)).convert('RGBA')); rows = {'suikaChibi.png': 1, 'cookieChickenRun.png': 3}.get(f, 1); put(n, j[:j.shape[0] // rows, :j.shape[1] // int(k)])
if __name__ == '__main__':
    if sys.argv[1:2] == ['行头']: hats(sys.argv[2:]); sys.exit()
    m.OUT = os.path.join(m.HERE, '古神'); m.BOX = 270; m.FPS = 12; rows = [r.split() for r in GUEST.strip().split('\n')]
    if len(sys.argv) > 1: rows = [r for r in rows if r[0] in sys.argv[1:]]
    for r in rows:
        n, bv, a, b, *c = r[:8]; c = list(map(float, c)); f = m.grab(bv, float(a), float(b), c, fps=m.FPS)
        if r[8] == '1' and len(f) > 12:
            s = f[:, ::6, ::6].astype(m.np.int16).reshape(len(f), -1); k = len(f); _, i, j = min((m.np.abs(s[i] - s[j]).mean(), i, j) for i in range(0, max(1, k // 4)) for j in range(max(i + 8, k // 2), k)); f = f[i:j]
        m.save(n, m.key(f), m.FPS)
        if r[9] != '-': m.voice(' '.join([n] + r[9:]))
    subprocess.run([sys.executable, '-X', 'utf8', os.path.join(m.HERE, '制作脚本', '压图.py')] + [r[0] for r in rows], check=True)
