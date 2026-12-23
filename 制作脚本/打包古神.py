# 绿幕古神 → 古神/名字.pet（抠好的循环动画，格式和 说的道理.pet 一样）+ 古神/名字.mp3（它自己那句「大家好啊，我是……」）
# python 打包古神.py          全部重做
# python 打包古神.py 哈比虾    只做名字里带这几个字的
# 加新古神：在 LIST 里加一行，再到 道理的反应.txt 的 [古神] 里加一行
import os, sys, glob, struct, subprocess, io
import numpy as np
from PIL import Image
from scipy import ndimage
from concurrent.futures import ThreadPoolExecutor
HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); ROOT = os.path.dirname(HERE); OUT = os.path.join(HERE, '古神')
FF = os.environ.get('FFMPEG') or os.path.join(ROOT, '音MAD PV 制作器', 'bin', 'ffmpeg.exe'); FPS = 24; BOX = 340   # FFMPEG：不在 otto-toolbox 里时用环境变量指定 ffmpeg
# 名字 | 视频号 | 画面从几秒 到几秒 | 裁剪框 左 上 右 下（占画面的比例）| 语音从几秒 到几秒（没有就写 - -）
# 用户点名删过的，别再加回来：触手 说的道瑞 仿身泪滴 蛋神 屎蛋 说德道理 拉塔恩 雕伥 查的道理 达尔文事变 干的真棒 斐济悲 斯潘棍 特效水果
LIST = '''
哈比虾     BV11M411f7QX 0 4    .13 .10 .88 .87   .5 5.4
b三狼      BV1pC4y1P7CT 0 4    .19 .05 .73 .985  .5 4.9
欧西龟     BV19H4y1q7QE 0 3    .20 .13 .82 .86   .05 4.0
哈利鹿     BV1vN411T7C3 0 4    .31 0 .69 1       .55 5.0
草斯鲵     BV1RW4y167EB .2 1.4 .19 .19 .84 .715  .1 3.85
Puff脯蝠   BV1iT4y1a72w 24.2 30 .30 .28 .77 .74  - -
奥利安狒   BV1hc411Q7m7 0 4.8  .29 .03 .68 .91   .5 4.9
萨猕       BV1hc411Q7m7 5.4 9.6 .30 .02 .72 .92  5.5 9.65
阿黑路猩   BV1hc411Q7m7 10.4 14.6 .30 .06 .71 .85 10.5 14.1
哈姆触手古神 BV1YF411p7xg 0 6    .05 .04 .91 .93   - -
单细胞生物 BV1Sf4y1f7TT .2 1.4 .34 .05 .62 .812  .1 2.65
古神虫     BV1q24y1r7bA 0 1.9  .10 .12 .92 .85   2.3 4.45
虫∽刺      BV1ZY411F7oP 0 3.8  0 .25 1 .85       .85 4.1
猪bee      BV1YB4y1s752 3.65 3.90 .28 .14 .72 .84 .3 4.0
Bee        BV1dT411E76u 0 4.3  .20 .04 .75 .91   .05 4.5
益虫观察   BV1BF411X7s5 0 6.8  .04 .04 .88 .74   .5 3.45
克苏鲁之眼 BV1xz4y1J7Zx 0 5.6  .22 .14 .77 .87   .5 4.65
说的道理海豹 BV1qB4y167PT 0 5    .12 .12 .93 .875  .5 4.2
鱼大嘴     BV1ZFJi6mEP5 0 9    .12 .02 .87 .76   0 4.55
蚊子       BV14a411W7M5 .2 4.6 .20 .28 .72 .84   .2 3.4
电蚊拍     BV1Z3411w7oo .2 4   .25 0 .76 1       .45 3.4
鸥         BV12A4y1R7Q9 4.4 8.9 .12 .08 .85 .95  .2 3.7
蜒         BV1UB4y1S7sp .2 1.4 .15 .04 .81 .84   .1 3.5
说的道梨   BV1Le4y187pj 3.4 4.8 .29 .01 .70 .98  0 3.35
说的道莉   BV1DB4y1W7TF 0 5    .21 .10 .79 .87   .5 3.95
说的老理   BV1m94y197TD 0 4.8  .17 .10 .88 .90   .6 3.55
说的夜鹭   BV1vhZ7YZEdG 5.4 8.9 .05 0 .95 .85    .25 3.6
东雪蠊     BV1RYwYejELA 0 4    .32 0 .68 .875    .05 2.65
喵的道理   BV15N4y1V7R4 0 6    .14 .10 .76 .79   .5 3.95
说的基米   BV1MX55z5Em7 .2 5 .30 .12 .72 .82   .5 4.0
猿神       BV1rz4y1H7GB 0 4.2  .24 .07 .77 .93   .5 4.35
小花花     BV1DV4y1n7o1 0 4.8  .27 .06 .72 1     .1 2.5
说的道鸡   BV1dhSoYQEbk 0 5    .25 .40 .72 1     .5 3.0
炫狗       BV1oMmaYCEFU 0 5    .10 .12 .86 .90   0 1.9
宝宝哈姆   BV1cG4y1v7m5 0 1.8  .29 .09 .71 .82   .55 4.35
棍之花     BV1pf4y1o7ka 1 4     .22 0 .75 .97      .55 4.4
白次男的道理 BV1ie4y1X7bo 8 13   .28 .13 .72 .92   .35 3.6
说的老鲤   BV1Xa411W7wj 3 5.2   .24 0 .90 1        .5 2.9
鼠的道理   BV1Nw4m1S7rA 0 6     .01 .04 .95 .78    .6 2.45
龟龟       BV1kB4y1v7xw 2.3 4.6 .09 0 .79 .98      .75 3.15
哈基米     BV1fp4y1L76Q 0 4.7   .33 .14 .68 .74    .5 2.55
尊尼获架   BV1Z24y1R7m7 0 4.2   .15 .26 .83 .71    .2 2.35
说的道歉   BV1QH4y1M7dp 0 1.7   .28 .18 .70 .83    .55 2.9
恐惧之魂   BV1bNfqY3EvZ .6 3.2  .32 .30 .65 .83    .45 2.95
鸡掰骷髅王 BV1bNfqY3EvZ 5.8 9.8 .31 .05 .71 .78    .45 2.95
残暴的兽蝇 BV1PY2RBGEsE 15 22   .212 .05 .74 1      .5 3.5
坍缩的道理 BV1G94y1e7uQ 3 8.5   .21 .04 .82 1      .05 2.85
Qu         BV1gT421e7yL 0 1.7   .345 .04 .68 .78   .1 2.1
刚破壳的初生 BV1pG4y1e7sk 0 4.8 .26 .17 .76 .81    .6 3.45
槟榔       BV1c642137GF 0 4.6   .06 .05 .965 .95   .2 3.4
兮夜侍者   BV188411V7nu 2.2 3.7 .15 .19 .69 1      .15 1.4
佛的手     BV1J6Kse5Erd 4.2 7.5 .27 .10 .74 .80    .4 1.75
蒸汽机器人 BV1Lt4y1b7V8 0 8     .24 .20 .86 .80    1.5 4.4
洋葱头     BV1Y1DdY7E6g 0 6.5   .03 .06 .96 .89    1 2.85
洋芋       BV1Su4y1H7Jp 0 4     .03 .23 .97 .75    .1 2.1
鹅         BV1z34y1L75w 0 9.5   .20 .02 .74 .98    .5 2.25
奶龙       BV11GW5eeEgR 0 3.5   .36 .02 .80 .865   .1 1.9
温达       BV1pa1KYLEXj 0 8     .33 .01 .88 1      .65 2.3
说的真理   BV1afvKenEcX 0 8     .13 .15 .73 .84    .4 3.3
说的倒立   BV1hK421y781 0 4.5   .13 .08 .855 .83    .7 4.0
曼波道理   BV15b421e7ef 0 6.5   .18 0 .83 .90      .7 4.4
泰坦号     BV1iM4y1E7zC 0 2.7   .17 .24 .92 .69    .25 2.9
黑暗之魂   BV1MN41187HE 0 8     .005 .09 .52 .91   .6 3.4
说的道锂电池 BV1PG4y1B7wg 0 4.9 .25 .24 .75 .74    .15 3.55
哇袄碎冰冰 BV1Q8411G76p 0 4.6   .42 .01 .56 .99    .1 2.9
粥         BV1mk4y1p7cw 0 4.6   .15 .01 .995 .99   .05 2.95
鸡蛋       BV1Rz421m7ic 0 6    .40 .24 .61 .75    .55 3.8
弥勒佛     BV1eAHNzGE3C 0 5    0 .17 .995 .79   .5 4.15
哇袄鹅窝   BV122xWzbEgJ 0 1.6  .29 .04 .92 .93   .45 5.7
栗子       BV1XS4y1x7rn 0 3    .27 .17 .74 .80   0 1.6
猫的道理   BV1HMAWeiEWu 0 4    .10 .15 .90 .79   .45 3.8
冰棍       BV1cB4y1W7k5 0 4    .38 .29 .60 .91   .5 2.4
电击棍     BV1gT411V7eD 0 4    .24 .28 .93 .75   .65 2.35
蜂鸣器     BV1eUpje9EQD 0 4    .38 .21 .64 .77   .55 3.45
泰坦尼克号 BV1eg411Y7gs 0 1.6  .173 .16 .80 .92   .5 3.7
七巧板     BV1We411B7ci 0 1.6  .312 .149 .690 .828   .15 2.15
花棉袄哇袄 BV1ht4y1s7Ro 0 2    .28 .04 .76 .92   .5 3.5
加速度     BV1FR4y1d7y4 0 3    .24 .08 .70 .835  .5 1.75
窕氮       BV1E34y1A7AR 1 4    .34 .08 .63 .91   2 4.9
并集       BV12G4y1z7GM 0 3    .33 .118 .76 .792  .05 2.2
武器说的道理 BV1Tt4y1L7Lu 0 3  .273 .056 .684 .787   .5 5.5
棍的二叉树 BV1hD4y1j79S 0 4    .10 .09 .83 .80   .5 4.4
哇袄伦冲击枪 BV1DB1zYJE8n 0 6  .14 .16 .90 .84   1.65 5
BIG的手    BV1mr4y1379t 0 3    .36 .17 .63 .80   .5 2.25
不列颠尼克号 BV1a44y1f7kx 0 2.5 .18 .15 .82 .93  .5 3.6
原子氮     BV1bTZuBQEWL 2 2.3  .25 .10 .82 .855   0 2.87
尊尼货架   BV1jY411T7C2 0 3    .21 .01 .79 1     .55 3.22
瓦卡的道理 BV1nd4y1D7a7 3.6 5  .24 0 .88 1       .25 3.75
哈姆GB     BV1Vg411P7ci 7 12   .38 .28 .62 .76   - -
紫栗子头   BV18ZF6exEH1 0 4.5  .19 .01 .81 1     - -
冰块       BV1PZ4y1q79G 2 2.3  .31 .22 .65 .78   .2 2.5
哈墓       BV1Le4y1R77t 0 3    .28 0 .71 1       .2 2
黏黏球     BV1rD421N7zG 0 4    .25 .36 .79 .68   .6 2.42
流浪猫     BV1qu4y1J7CB 0 4    0 0 1 1           .3 2.62
草莓       BV14F411c7w1 0 4    .26 .03 .68 1     .3 2.42
边牧       BV1Nz4y1H7BR 2 5    .30 .03 .70 .96   .3 2.62
蜂窝       BV1FDcue9EEV 0 4    .29 0 .72 .83     .4 3.77
大炫蜂     BV1ke411Z7oL 0 5    .22 0 .75 .95     .5 3.87
奶茶       BV1ud4y1Z7u9 0 3    .41 .14 .68 .90   .5 2.12
易拉罐     BV1Bb411Z7Hp 0 5    .38 .06 .67 .95   .5 3.77
猪屁登     BV1mEvse8ECf 0 4    .10 .21 .95 .71   .65 2.73
鼠标       BV1h24y1y7tA 0 5    .16 .24 .84 .74   .2 4.3
穆罗梅茨   BV1MB4y1k7Wz 0 5    .02 .26 .98 .74   .6 3.97
唢呐电棍   BV1eQ4y1Y7mB 0 3.6  .20 .25 .56 .81   .7 3.6
道莉卡     BV1ND4y1C7r1 0 3.5  .30 .05 .72 .98   .45 2.7
说的牢理   BV16XgveDEFp 7 9.8  .18 .20 .78 1     .1 3.2
双费       BV1HA411R7nd 0 4.5  .20 .18 1 1      .2 2.1
初音瑞来   BV1Supde9ErL 19.2 22.5 .22 .05 .72 1  .7 3.25
战损的首里 BV1re4y1o7Le 3 6    .03 .20 .86 1     .6 3.5
镁塔顿   BV15U4y1q761 0 3.4    .24 .04 .74 .99   .5 3.4
米浴     BV1fY4y1g7BC 14 16.8 .28 .28 .70 .66   .55 2.4
小土豆   BV1LQ4y157r4 0 4.2  .28 .06 .70 .93   - -
飞舞     BV1WD4y11782 19.6 23.4 .13 0 .90 1     .6 3.2
好汗     BV1pB4y1i7aj 0 3.8  .36 .10 .66 .88   .3 2.2
憋锤     BV12Y411c7WT 0 4.8  .34 .03 .64 1     .5 2.9
开大啊   BV1vXpEefEYP 0 4.8  .24 .13 .70 .90   .5 2.75
鸡爸爸   BV1gS4y1w7au .2 1.4 .40 .15 .85 .80  0 2.15
快手     BV1JpBSBNEw8 0 2.2 .28 .10 .72 .87  0 2.3
说的好砾 BV1ZG411s7gC 2.2 6.2 .28 .03 .78 1  .7 4.65
奥加     BV1h34y1L7Dg 0 4.5 .22 .05 .76 .975  .8 3.65
抛物线   BV1se411j76G 2.2 3.2 .29 .08 .75 .71  .85 4
震波     BV1fY4y1V7Aq 0 5 .07 0 .93 .99  .85 3.1
佛珠战神 BV1hB4y1X7DQ .6 3.4 .20 0 .68 .99  .7 3.9
水母     BV1F3UHYdEET 1 4.2 .36 .07 .66 .78  1.1 5
惊天     BV1154y1o7yJ 0 2.4 .24 .08 .86 .98  0 2.95
黑暗     BV1C34y1V7hX 1.3 3.1 .13 0 .87 .93  .7 3.15
异格德拉米 BV1Yd4y1y74i 2.2 3.9 .20 .18 .83 1  .55 4.3
午餐流派 BV12jWbzqE9z 0 3.9 .18 .03 .82 1  0 4.35
'''
WHOLE = ['七巧板', '武器说的道理']   # 自己身上就有绿的，不抠，整块留下
DARK = ['水母']   # 黑底的：按亮度抠，再把身子里面的洞填上
ROUND = ['武器说的道理']   # 整块里只留裁剪框内切的圆
SPECK = '流浪猫 弥勒佛 鼠的道理 残暴的兽蝇 洋葱头 曼波道理 兮夜侍者 蒸汽机器人 飞舞 午餐流派'.split()
def run(*a, **k): return subprocess.run([FF, '-v', 'error', '-y', *a], check=True, capture_output=True, **k).stdout

def soft(d, lo, hi): return np.clip((d - lo) / (hi - lo), 0, 1)

def pack(row):
    name, bv, v0, v1, x0, y0, x1, y1, a0, a1 = row; a0 = a0 if a0 == '-' else str(float(a0)); v0, v1, x0, y0, x1, y1 = map(float, (v0, v1, x0, y0, x1, y1))
    src = glob.glob(os.path.join(HERE, '绿幕古神', '**', '*%s*.mp4' % bv), recursive=True)[0]
    head = Image.open(io.BytesIO(run('-ss', str(v0), '-i', src, '-frames:v', '1', '-f', 'image2pipe', '-c:v', 'png', '-'))).convert('RGB'); W, H = head.size
    cx, cy, cw, ch = int(x0 * W), int(y0 * H), int((x1 - x0) * W), int((y1 - y0) * H); k = min(1, BOX * 2 / max(cw, ch)); w, h = int(cw * k) & ~1, int(ch * k) & ~1
    raw = run('-ss', str(v0), '-t', str(v1 - v0), '-i', src, '-an', '-vf', 'crop=%d:%d:%d:%d,scale=%d:%d:flags=area,fps=%d' % (cw, ch, cx, cy, w, h, FPS), '-pix_fmt', 'rgb24', '-f', 'rawvideo', '-')
    f = np.frombuffer(raw, np.uint8).reshape(-1, h, w, 3)
    # 绿幕颜色 = 裁剪框里最常见的绿
    q = f[0].reshape(-1, 3); g = np.zeros((1, 3)) if name in DARK else q[(q[:, 1] > 120) & (q[:, 1] > q[:, 0].astype(int) + 50) & (q[:, 1] > q[:, 2].astype(int) + 50)]; key = np.median(g, 0)
    # 站标：左上右上角
    X = (cx + np.arange(w) / k) / W; Y = (cy + np.arange(h) / k) / H; logo = (Y[:, None] < .115) & ((X[None] < .2) | (X[None] > (.62 if W < H * 1.2 else .7)))
    same = [np.abs(f[i, ::4, ::4].astype(int) - f[i - 1, ::4, ::4]).mean() for i in range(1, len(f))]
    if len(f) < 12 or max(same) < .6: f = f[len(f) // 2:len(f) // 2 + 1]   # 静止图留一帧
    else:   # 找首尾最像的一段接循环
        s = f[:, ::6, ::6].astype(np.int16).reshape(len(f), -1); n = len(f)
        _, i, j = min((np.abs(s[i] - s[j]).mean(), i, j) for i in range(0, max(1, n // 4)) for j in range(max(i + 8, n * 6 // 10), n)); f = f[i:j]
    yy = lambda p: (p * (.299, .587, .114)).sum(-1); ch2 = lambda p: np.stack([(p[..., 2] - yy(p)) * .564, (p[..., 0] - yy(p)) * .713], -1)
    kc = ch2(key.astype(float)); ims = []; box = [w, h, 0, 0]
    for p in f:
        p = p.astype(np.float32); d = np.sqrt(((ch2(p) - kc) ** 2).sum(-1)); a = np.maximum(soft(p.max(-1), 14, 46), ndimage.binary_erosion(ndimage.binary_fill_holes(p.max(-1) > 40), iterations=2)) if name in DARK else soft(d, 34, 62) if name not in WHOLE else np.ones(d.shape, np.float32); a[logo & (name not in ROUND)] = 0
        if name in ROUND: a = a * soft(1 - np.hypot((np.arange(w)[None] + .5) / w * 2 - 1, (np.arange(h)[:, None] + .5) / h * 2 - 1), .005, .03)
        if name == '鸥': lb, k0 = ndimage.label(a > .3); z = np.bincount(lb.ravel()); z[0] = 0; a = a * ndimage.binary_dilation(lb == z.argmax(), iterations=3)   # 只留鸟，丢掉飘着的残块
        if name in SPECK: lb, k0 = ndimage.label(a > .3); z = np.bincount(lb.ravel()); z[0] = 0; a = a * ndimage.binary_dilation(np.isin(lb, np.where(z > z.max() * .03)[0]), iterations=3)   # 去掉零碎的水印
        lim = np.maximum(p[..., 0], p[..., 2]); over = np.maximum(0, p[..., 1] - lim * 1.04 - 4)   # 只压掉边上透出来的绿
        p = p.copy(); p[..., 1] -= over * np.where(a < .98, 1, .85) * (name not in WHOLE + DARK)
        c = np.dstack([p * a[..., None], a * 255]).clip(0, 255).astype(np.uint8); m = a > .3
        r, t = np.where(m.sum(1) > 1)[0], np.where(m.sum(0) > 1)[0]; box = [min(box[0], t[0]), min(box[1], r[0]), max(box[2], t[-1] + 1), max(box[3], r[-1] + 1)]; ims.append(c)
    bw, bh = box[2] - box[0], box[3] - box[1]; s = min(1, BOX / max(bw, bh)); w2, h2 = max(2, int(bw * s)), max(2, int(bh * s)); frames = []
    for c in ims:
        c = Image.fromarray(c[box[1]:box[3], box[0]:box[2]], 'RGBA'); r, g, b, a = [x.resize((w2, h2), Image.LANCZOS) for x in c.split()]
        o = Image.new('RGB', (w2 * 2, h2)); o.paste(Image.merge('RGB', (r, g, b)), (0, 0)); o.paste(Image.merge('RGB', (a, a, a)), (w2, 0)); e = io.BytesIO(); o.save(e, 'JPEG', quality=90, subsampling=0); frames.append(e.getvalue())
    with open(os.path.join(OUT, name + '.pet'), 'wb') as o:
        o.write(b'SDDL' + struct.pack('<5i', w2, h2, FPS, len(frames), len(frames)))
        for i, e in enumerate(frames): o.write(struct.pack('<2i', i, len(e)) + e)
    sec = 0
    if a0 != '-':
        x = np.frombuffer(run('-ss', a0, '-t', str(float(a1) - float(a0)), '-i', src, '-vn', '-ac', '1', '-ar', '44100', '-f', 's16le', '-'), np.int16) / 32768; sec = len(x) / 44100
        r = np.sqrt((x[:len(x) // 4410 * 4410].reshape(-1, 4410) ** 2).mean(1)); r = r[r > r.max() / 10]; gain = -15 - 20 * np.log10(np.sqrt((r ** 2).mean()))
        run('-ss', a0, '-t', '%.3f' % sec, '-i', src, '-vn', '-ac', '1', '-ar', '44100', '-af', 'volume=%.2fdB,alimiter=limit=0.89:level=0,afade=t=out:st=%.3f:d=0.05' % (gain, sec - .05), '-map_metadata', '-1', '-b:a', '128k', os.path.join(OUT, name + '.mp3'))
    return '%s %dx%d %d 帧 %.2f MB 声音 %.1f 秒 绿 %s' % (name, w2, h2, len(frames), os.path.getsize(os.path.join(OUT, name + '.pet')) / 1e6, sec, key.astype(int).tolist())

def guard(row):
    try: return pack(row)
    except Exception as e: return '失败 %s %r' % (row[0], e)

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); rows = [l.split() for l in LIST.strip().splitlines()]
    if len(sys.argv) > 1: rows = [r for r in rows if any(a == r[0] or len(a) > 1 and a in r[0] for a in sys.argv[1:])]
    with ThreadPoolExecutor(5) as ex:
        for l in ex.map(guard, rows): print(l, flush=True)
    subprocess.run([sys.executable, os.path.join(HERE, '制作脚本', '压图.py')] + [r[0] for r in rows], check=True)   # 轻量模式用的小图
