# 把两个语音包整理成 语音/鬼叫、语音/说话、语音/急眼：去重、统一音量、剪掉开头静音。只读原素材。
import os, subprocess, hashlib, warnings, math, sys, re
warnings.simplefilter('ignore')
import audioop
from concurrent.futures import ThreadPoolExecutor
HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); ROOT = os.path.dirname(HERE)
FF = os.environ.get('FFMPEG') or os.path.join(ROOT, '音MAD PV 制作器', 'bin', 'ffmpeg.exe')   # 不在 otto-toolbox 里时，用环境变量 FFMPEG 指定
OUT = os.path.join(HERE, '语音')
SKIP = {'20250402-201315.wav',      # 200 秒的长录音，不是单条语音
        '群星 - 婚礼曲.mp3'}          # 歌曲
# 鬼叫文件夹以外、按文件名归到鬼叫的
GHOST = {
    '僵尸叫', '古神语', '哈姆', '嗷~ 死！', '卧槽 冰！', '卧槽', '冲！', '战嚎', '气急败坏 (1)', '气急败坏 (2)', '气急败坏 (3)',
    '奇怪的笑声？', '电棍の笑', '胡言乱语', '念经', '爸~', '爹~', '吨吨大冰', '嘟', '嘟嘟嘟', '西巴', '阿米诺斯',
    'ao', 'bzzz~', '叹气，啊', '哇哇哇、', '呵呵呵呵啊哈哈哈哈', '哎哎哎', '哼哼，哼哼，啊', '啊哈~hahaha', '狒狒惨叫', '唉'}
# 急眼：按文件名里的字挑，再手动补和剔
ANGRY = re.compile(r'草你|操你|草他|草泥|草拟|草尼|草了尼|傻逼|傻狗|尼玛|你妈|麻痹|mlgb|cnm|nmb|mb离谱|他他mb|畜生|恶心|气死|气人|垃圾|杂碎|脑残|贱|司马|有毛病|气急败坏|咆哮|战嚎|狗j8|死就完|离谱|弱智|死$|死！$|\$@|鸡掰|笨比|猪B|几把搞笑|没爹没妈|脏了|不平衡|阴阳怪气|杠精|鬼探头|驾驭|区的人')
CALM = re.compile(r'送走|唢呐|放$|炫狗|给你妈$|你回家|出病|浪死$')
ANGRY_MORE = {'好痛啊', '输了叫爹', '什么玩意就输了叫爹', '别跟我装啊，为什么这eq老打不出去啊', '谁他妈让你上车了这私家车', '前期一点战斗力都没有手都还不了',
    '你看你还给我电刀，这是最几把骚的', '没有龙鸣你吃啥 你吃屎啊', '这伤害怎么这么几把高', '那他妈咋整啊', '就我们这边的人都已经傻到极致了',
    '大伙都jb挺猛，怎么到你这就拉了跨啊', '你都知道你打不到他，你还不抗？', '打不到他也不抗吗？', '那我抗塔我怎么打他？', '那你进去的时候他打不打你！',
    '哎你在干嘛啊你是厂长啊为什么老喜欢f6', '给你爹急一波不行啊，你看你爹操作，是不是大进去的', '这波是什么β操作啊 我C', 'n你们在这军训我干什么万一啊',
    '为什么呀？', '我人都傻了真的理解不了他们是为什么会死的', '怎么可能打不过 他一个白银的我怎么可能打不过', '他妈⚪了', '他就是⚪⚪', '这个⚪⚪小孩'}
def kind(name, folder):
    if name in ANGRY_MORE or ANGRY.search(name) and not CALM.search(name): return '急眼'
    return '鬼叫' if folder == '鬼叫' or name in GHOST else '说话'
TARGET = -15.0
def files():
    for d in ('电棍 采样包', '电棍语音包'):
        for r, _, fs in os.walk(os.path.join(ROOT, d)):
            for f in sorted(fs):
                if f.lower().endswith(('.wav', '.mp3')) and f not in SKIP:
                    yield os.path.join(r, f)
def pcm(p):
    return subprocess.run([FF, '-v', 'error', '-i', p, '-vn', '-ac', '1', '-ar', '44100', '-f', 's16le', '-'], capture_output=True).stdout
def level(d):   # 有声部分的响度：100ms 一格，只算比最响一格低 20 dB 以内的
    n = 8820; r = [audioop.rms(d[i:i + n], 2) for i in range(0, max(1, len(d) - n // 2), n) if len(d[i:i + n]) > 1]
    m = max(r or [0]); a = [x for x in r if x > m / 10]
    return 20 * math.log10(math.sqrt(sum(x * x for x in a) / len(a)) / 32768) if m else None
def load(p):
    d = pcm(p); return p, hashlib.md5(d).hexdigest(), level(d), len(d) / 88200
def save(j):
    p, dst, g = j
    r = subprocess.run([FF, '-v', 'error', '-y', '-i', p, '-vn', '-ac', '1', '-ar', '44100', '-af',
        'volume=%.2fdB,silenceremove=start_periods=1:start_threshold=-42dB:start_silence=0.01,alimiter=limit=0.89:level=0' % g,
        '-b:a', '128k', '-map_metadata', '-1', dst], capture_output=True)
    return dst, r.returncode, r.stderr.decode('utf8', 'replace')
if __name__ == '__main__':
    for k in ('鬼叫', '说话', '急眼'): os.makedirs(os.path.join(OUT, k), exist_ok=True)
    with ThreadPoolExecutor(6) as ex:
        seen, used, jobs, dup, silent = set(), set(), [], [], []
        for p, h, l, t in ex.map(load, list(files())):
            f = os.path.basename(p); s = os.path.splitext(f)[0]
            if l is None: silent.append(f); continue
            if h in seen or '音频已提取' in s: dup.append(f); continue
            seen.add(h)
            k = kind(s, os.path.basename(os.path.dirname(p)))
            s = re.sub(r'\s*\(Av\d+,P1\)| - Copy|(?<=\))长 ?$', '', s).strip(); b, i = s, 2
            while (k, s.lower()) in used: s = '%s_%d' % (b, i); i += 1
            used.add((k, s.lower()))
            jobs.append((p, os.path.join(OUT, k, s + '.mp3'), max(-15, min(26, TARGET - l))))
        bad = [r for r in ex.map(save, jobs) if r[1]]
    print('写出', len(jobs), '鬼叫', sum('鬼叫' + os.sep in j[1] for j in jobs), '重复', dup, '无声', silent, '失败', bad)
