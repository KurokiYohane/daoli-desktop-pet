# 轮椅冲.pet（长按时进度条上往前冲的轮椅电棍）、跳脸.png（闹铃）、中奖.wav（中奖音效）
# 铜钱韭菜盒子.png + 铜钱韭菜盒子光.png（同样大小，光晕单独一张，程序里让它一亮一暗）
# 想换：跳脸.png 和 中奖.wav 可以直接用同名文件替换
import os, io, struct, wave
import numpy as np, cv2
from PIL import Image
HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); ROOT = os.path.dirname(HERE)

def chair():
    src = os.path.join(ROOT, '视频素材', '免扣素材（GB BB 透明格式）', '【BB GB】轮椅bb二则.mp4')
    c = cv2.VideoCapture(src); fr = []
    while True:
        ok, im = c.read()
        if not ok: break
        im = im[:, :, ::-1]
        if not (im[5, 5, 2] > 200 and im[5, 5, 1] < 60): break   # 蓝幕那段放完了
        fr.append(im)
    out = []; box = [9999, 9999, 0, 0]
    for im in fr:
        p = im.astype(np.float32); over = p[..., 2] - np.maximum(p[..., 0], p[..., 1]); a = 1 - np.clip((over - 40) / 110, 0, 1)
        p[..., 2] -= np.maximum(0, over - 6); d = np.dstack([p * a[..., None], a * 255]).clip(0, 255).astype(np.uint8); m = a > .4
        r, t = np.where(m.sum(1) > 3)[0], np.where(m.sum(0) > 3)[0]; box = [min(box[0], t[0]), min(box[1], r[0]), max(box[2], t[-1] + 1), max(box[3], r[-1] + 1)]; out.append(d)
    x0, y0, x1, y1 = box; h = 200; w = round((x1 - x0) * h / (y1 - y0)); same = [np.abs(out[i][::6, ::6].astype(int) - out[i - 1][::6, ::6]).mean() for i in range(1, len(out))]
    print('轮椅', len(out), '帧', (x1 - x0, y1 - y0), '→', (w, h), '动得', round(max(same), 2)); out = out[::2]
    with open(os.path.join(HERE, '轮椅冲.pet'), 'wb') as o:
        o.write(b'SDDL' + struct.pack('<5i', w, h, 15, len(out), len(out)))
        for i, d in enumerate(out):
            r, g, b, a = [x.transpose(Image.FLIP_LEFT_RIGHT).resize((w, h), Image.LANCZOS) for x in Image.fromarray(d[y0:y1, x0:x1], 'RGBA').split()]
            j = Image.new('RGB', (w * 2, h)); j.paste(Image.merge('RGB', (r, g, b)), (0, 0)); j.paste(Image.merge('RGB', (a, a, a)), (w, 0)); e = io.BytesIO(); j.save(e, 'JPEG', quality=90, subsampling=0); o.write(struct.pack('<2i', i, len(e.getvalue())) + e.getvalue())

def face(): Image.open(os.path.join(HERE, '制作脚本', '跳脸原图.webp')).convert('RGBA').save(os.path.join(HERE, '跳脸.png'), optimize=True)

def jackpot():   # 老虎机：一串往上跑的铃声，最后大和弦，后面一直掉硬币
    R = 44100; y = np.zeros(int(R * 4.2)); rnd = np.random.default_rng(7)
    def ring(at, f, amp, dec, parts=((1, 1), (2.01, .5), (3.02, .3), (5.4, .16))):
        n = min(int(R * dec * 5), len(y) - int(at * R)); t = np.arange(n) / R; y[int(at * R):int(at * R) + n] += amp * np.minimum(1, t * 900) * sum(v * np.sin(2 * np.pi * f * k * t) * np.exp(-t * (.6 + .4 * k) / dec) for k, v in parts)
    note = lambda m: 440 * 2 ** ((m - 69) / 12)
    for i, m in enumerate([72, 76, 79, 84, 76, 79, 84, 88, 79, 84, 88, 91]): ring(i * .075, note(m), .5, .16)
    for k in range(3):
        for m in (72, 76, 79, 84, 88): ring(.95 + k * .16 + (.1 if k == 2 else 0), note(m), .32, .1 if k < 2 else .7)
    for i in range(46): ring(1.15 + 2.6 * (i / 46) ** 1.15 + rnd.uniform(0, .03), rnd.choice([2637, 3136, 3520, 4186, 4699]) * rnd.uniform(.99, 1.01), .2 * (1 - .6 * i / 46), .07, ((1, 1), (1.51, .5), (2.7, .3)))
    y = np.tanh(y / np.abs(y).max() * 1.5) * .62; y[-4000:] *= np.linspace(1, 0, 4000)
    with wave.open(os.path.join(HERE, '中奖.wav'), 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((y * 32767).astype('<i2').tobytes())
    print('中奖', len(y) / R, '秒')

def coin():
    p = np.asarray(Image.open(os.path.join(HERE, '制作脚本', '铜钱韭菜盒子原图.png')).convert('RGB')).astype(np.float32); over = p[..., 1] - np.maximum(p[..., 0], p[..., 2])
    a = 1 - np.clip((over - 45) / 70, 0, 1); p[..., 1] -= np.maximum(0, over - 12) * (a < .995); m = a > .5; r, c = np.where(m.any(1))[0], np.where(m.any(0))[0]; k = 60
    d = Image.fromarray(np.dstack([p, a * 255]).clip(0, 255).astype(np.uint8), 'RGBA').crop((c[0] - 4, r[0] - 4, c[-1] + 5, r[-1] + 5)); d.thumbnail((400, 400), Image.LANCZOS); o = Image.new('RGBA', (d.width + 2 * k, d.height + 2 * k)); o.paste(d, (k, k)); o.save(os.path.join(HERE, '铜钱韭菜盒子.png'))
    s = np.asarray(o)[..., 3].astype(np.float32); g = np.clip(cv2.GaussianBlur(s, (0, 0), 9) * .75 + cv2.GaussianBlur(cv2.dilate(s, np.ones((13, 13))), (0, 0), 20) * .8, 0, 255)
    Image.fromarray(np.dstack([np.full_like(s, 255), np.full_like(s, 214), np.full_like(s, 70), g]).astype(np.uint8), 'RGBA').save(os.path.join(HERE, '铜钱韭菜盒子光.png')); print('铜钱', o.size)

if __name__ == '__main__': chair(); face(); jackpot(); coin()
