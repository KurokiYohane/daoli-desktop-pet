# 欧内的手.png：从绿幕古神里那条「大家好啊，我是欧内的手」抠出一只手，另一只由程序镜像。
# 大家好啊，我是电棍 欧内的手，好汉.mp3：「欧内的手 好汉」本来就是「大家好啊我是电棍」的倒放，正放倒放叠在一起。
# 演奏/*.wav：哇袄切片按大调音阶变调，长度不变。想换切片：python 做手和音阶.py 别的切片.wav
import os, sys, glob, subprocess, wave
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); ROOT = os.path.dirname(HERE)
FF = os.environ.get('FFMPEG') or os.path.join(ROOT, '音MAD PV 制作器', 'bin', 'ffmpeg.exe')   # 不在 otto-toolbox 里时，用环境变量 FFMPEG 指定
def ff(*a): return subprocess.run([FF, '-v', 'error', '-y', *a], check=True, capture_output=True).stdout
def pcm(f, *a): return np.frombuffer(ff('-i', f, '-vn', *a, '-ac', '1', '-ar', '44100', '-f', 's16le', '-'), np.int16) / 32768

def hand():
    src = glob.glob(os.path.join(HERE, '绿幕古神', '*BV1DmU8YAEqX*'))[0]
    raw = ff('-ss', '1', '-i', src, '-frames:v', '1', '-vf', 'crop=580:900:670:82,chromakey=0x00FF28:0.13:0.07,despill=type=green:mix=0.5:expand=0,format=rgba', '-f', 'rawvideo', '-')
    im = Image.fromarray(np.frombuffer(raw, np.uint8).reshape(900, 580, 4)); im = im.crop(im.getchannel('A').point(lambda v: 255 * (v > 20)).getbbox())
    im = im.convert('RGBa').resize((im.width * 560 // im.height, 560), Image.LANCZOS).convert('RGBA'); im.save(os.path.join(HERE, '欧内的手.png')); print('手', im.size)

def hello():
    back = pcm(os.path.join(ROOT, '电棍 采样包', '精华', '欧内的手 好汉 (1).wav'))
    loud = np.flatnonzero(np.abs(back) > .02); back = back[loud[0]:loud[-1]]
    mix = back + back[::-1]; mix *= .89 / np.abs(mix).max()
    out = os.path.join(HERE, '语音', '说话', '大家好啊，我是电棍 欧内的手，好汉.mp3')
    subprocess.run([FF, '-v', 'error', '-y', '-f', 's16le', '-ar', '44100', '-ac', '1', '-i', '-', '-af', 'volume=3dB,alimiter=limit=0.89:level=0', '-b:a', '160k', out], input=(mix * 32767).astype(np.int16).tobytes(), check=True)
    print('正反叠放', round(len(mix) / 44100, 2), '秒')

def ridge(x):   # 声音主体的音高：最响的那条谱线
    n = 8192; z = np.abs(np.fft.rfft(np.stack([x[i:i + n] * np.hanning(n) for i in range(int(len(x) * .2), int(len(x) * .72) - n, 512)]), 32768)); z = z.mean(0)
    f = np.arange(z.size) * 44100 / 32768; ok = (f > 80) & (f < 3000); return f[ok][z[ok].argmax()]

def notes(src):
    base = ridge(pcm(src)); out = os.path.join(HERE, '演奏'); os.makedirs(out, exist_ok=True); print('切片音高 %.0f Hz' % base)
    for o, name in ((-12, '低'), (0, ''), (12, '高')):
        for i, s in enumerate((-5, -3, -1, 0, 2, 4, 6)):   # 4 = 原声，1 到 7 是以它为 4 度的大调
            x = pcm(src, '-af', 'aresample=44100,rubberband=pitch=%.6f:transients=crisp:pitchq=quality' % 2 ** ((o + s) / 12) if o + s else 'anull')
            r = np.sqrt(np.sort(x ** 2)[len(x) // 4:].mean()); x = np.tanh(x * .3 / r); on = np.flatnonzero(np.abs(x) > .05)[0]; x = x[on:].copy()
            k = min(len(x), 2205); x[-k:] *= np.linspace(1, 0, k); x[:44] *= np.linspace(0, 1, 44)
            with wave.open(os.path.join(out, name + str(i + 1) + '.wav'), 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(44100); w.writeframes((x * 32000).astype(np.int16).tobytes())
            f = ridge(x); print(name + str(i + 1), '%.0f Hz' % f, '目标 %.0f' % (base * 2 ** ((o + s) / 12)), '差 %.0f 音分' % (1200 * np.log2(f / base) - 100 * (o + s)), '剪头 %d ms' % (on / 44.1), '长 %.2f' % (len(x) / 44100), '响度 %.2f' % np.sqrt((x ** 2).mean()))

if len(sys.argv) > 1: notes(sys.argv[1])
else: hand(); hello(); notes(os.path.join(ROOT, '电棍 采样包', '鬼叫', '哇袄.wav'))
