# 从 otto-hzys（MIT，https://github.com/hua-zhi-wan/otto-hzys）的压缩包做出 活字印刷/：单字、原声短句、读音.txt。python 整理活字.py
import json, os, re, sys, wave
import numpy as np
here = os.path.dirname(os.path.abspath(__file__)); pet = os.path.dirname(here); root = os.path.dirname(pet); sys.path.insert(0, os.path.join(root, '3D城市学习', '白湾道理剧场'))
from 活字语音 import OttoVoice
MINE = re.compile('[a-z]+$')   # 只收电棍本人的短句（它们的文件名是字母）；汉字名的是哈基米、曼波那些别人的声音
FIX = '重新 chong xin,重来 chong lai,重复 chong fu,音乐 yin yue,乐器 yue qi,银行 yin hang,行业 hang ye,还有 hai you,还是 hai shi,还在 hai zai,还没 hai mei,还要 hai yao,还行 hai xing,长大 zhang da,头发 tou fa,觉得 jue de,觉着 jue zhe,睡觉 shui jiao,音调 yin diao,曲调 qu diao,跑调 pao diao,调子 diao zi,一行 yi hang,进行 jin xing,得到 de dao,就得 jiu dei,都得 dou dei,总得 zong dei,角色 jue se,好奇 hao qi,便宜 pian yi,参差 cen ci,着急 zhao ji,着火 zhao huo,睡着 shui zhao,为了 wei le,了解 liao jie,了不起 liao bu qi,不了 bu liao,干嘛 gan ma,哪吒 ne zha,朝着 chao zhe,多少 duo shao,少年 shao nian,薄 bao,给 gei,谁 shui,嗯 en,呃 e,嘿 hei,嚯 huo,欸 ei,哇袄 wa ao,卧槽 wo cao,瑞平 rui ping,锐评 rui ping'
o = OttoVoice(); out = os.path.join(pet, '活字印刷'); os.makedirs(out + '/单字', exist_ok=True); os.makedirs(out + '/原声', exist_ok=True)
def save(p, a):
    a = a * min(.17 / max(.02, float(np.sqrt((a * a).mean()))), .92 / max(.05, float(abs(a).max())))   # 每个字一样响
    with wave.open(p, 'wb') as w: w.setparams((1, 2, 44100, 0, 'NONE', '')); w.writeframes((np.clip(a, -1, 1) * 32767).astype('<i2').tobytes())
have = []
for t in sorted(o.tokens):
    n = '%s/tokens/%s.wav' % (o.static, t)
    if n in o.archive.namelist() and re.fullmatch('[a-z]+', t):
        a = o.clip('tokens/%s.wav' % t)
        if len(a) > 400: save('%s/单字/%s.wav' % (out, t), a); have.append(t)
words = {}
for w, f in o.phrases.items():
    k = os.path.splitext(os.path.basename(f))[0]
    if not MINE.match(k): continue
    a = o.clip(f)
    if len(a) > 44100 * 9: continue
    save('%s/原声/%s.wav' % (out, k), a); words.setdefault(k, []).append(w)
E = {}; miss = 0; ALT = {'nve': 'nie', 'shei': 'shui', 'dei': 'de', 'ei': 'ai', 'en': 'an', 'o': 'ao', 'yo': 'you', 'n': 'en', 'ng': 'en', 'm': 'mu', 'hng': 'heng', 'hm': 'heng', 'hang': 'han', 'ang': 'an', 'ca': 'cha', 'cen': 'ceng', 'nuan': 'luan', 'zhuai': 'zhuan', 'seng': 'sen', 'dei': 'de', 'yo': 'you', 'nin': 'ni', 'pang': 'pan', 'te': 'ta', 'lve': 'lie', 'lue': 'lie'}
allc = [chr(c) for c in range(0x4e00, 0x9fa6)]
for i in range(0, len(allc), 400):
    for c, p in zip(allc[i:i + 400], o.pinyin(' '.join(allc[i:i + 400])).split()):
        p = p if p in have else ALT.get(p, p)
        if p in have: E.setdefault(p, []).append(c)
        else: miss += 1
one = {'的': 'de', '了': 'le', '着': 'zhe', '地': 'di', '得': 'de', '还': 'hai', '都': 'dou', '行': 'xing', '重': 'zhong', '长': 'chang', '么': 'me', '吗': 'ma', '呢': 'ne', '吧': 'ba', '啊': 'a', '哦': 'ao', '嗯': 'en', '谁': 'shui', '给': 'gei', '没': 'mei', '这': 'zhe', '那': 'na', '哪': 'na', '只': 'zhi', '个': 'ge', '说': 'shuo', '大': 'da', '好': 'hao', '发': 'fa', '分': 'fen', '种': 'zhong', '看': 'kan', '乐': 'le', '调': 'diao', '觉': 'jue', '便': 'bian', '几': 'ji', '车': 'che', '单': 'dan', '曾': 'ceng', '会': 'hui', '和': 'he', '干': 'gan', '倒': 'dao', '袄': 'ao', '逼': 'bi', '槽': 'cao'}
for c, p in one.items():
    if p in have:
        for q in E.values():
            if c in q: q.remove(c)
        E.setdefault(p, []).append(c)
L = ['# 每行：读音 用这个读音的字。多音的词写在最后，词 后面跟每个字的读音。想改哪个字的念法就挪一下。'] + ['%s %s' % (p, ''.join(sorted(cs))) for p, cs in sorted(E.items())] + ['', '[词]']
for x in FIX.split(','):
    k = x.split(' '); 
    k[1:] = [p if p in have else ALT.get(p, p) for p in k[1:]]
    if len(k) == len(k[0]) + 1 and all(p in have for p in k[1:]): L.append(' '.join(k))
    else: print('没收', x, [p for p in k[1:] if p not in have])
AZ = 'a ai,b bi,c xi,d di,e yi,f ai fu,g ji,h ai chi,i ai,j jie,k kai,l ai lu,m ai mu,n en,o ou,p pi,q kou,r a er,s ai si,t ti,u you,v wei,w da bu liu,x ai ke si,y wai,z zei'; L += ['', '[字母]'] + [x for x in AZ.split(',') if all(p in have for p in x.split()[1:])]; print('字母', len(L) and [x for x in AZ.split(',') if not all(p in have for p in x.split()[1:])])
L += ['', '[原声]'] + ['%s %s' % (k, '|'.join(v)) for k, v in sorted(words.items())]
open(out + '/读音.txt', 'w', encoding='utf-8').write('\n'.join(L) + '\n')
b = sum(os.path.getsize(os.path.join(d, f)) for d, _, fs in os.walk(out) for f in fs); print('单字', len(have), '原声', len(words), '查不到读音的字', miss, '共 %.1f MB' % (b / 1e6)); 
