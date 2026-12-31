# 把能公开的代码和表抄进 daoli-desktop-pet/，再出两个发布文件。python 同步公开仓库.py <放发布文件的文件夹>
# 先跑 安装/打安装包.py。不抄：你的设置日记和 AI key、Uaaaaak 的 MIDI、动画和语音（这些在发布文件里）
import os, re, sys, json, shutil, zipfile
HERE = os.path.dirname(os.path.abspath(__file__)); PET = os.path.dirname(HERE); REPO = os.path.join(os.path.dirname(PET), 'daoli-desktop-pet'); HOME = os.path.expanduser('~')
TEXT = ('.cs', '.py', '.ps1', '.txt', '.md', '.yaml', '.manifest'); TABLES = ['AI人设.txt', '台词本.txt', '道理的反应.txt', '语音用法.txt', '打工见闻.txt', '语音心情.txt', '古神价钱.txt', '街坊事.txt', '群里的话.txt', '掌柜台词.txt', '掌柜原声.txt', '掌柜玩法.txt', '掌柜人设.txt', '古神语.txt', '打歌弹幕.txt', '连续剧.txt', '节日.txt', '招牌字-许可.txt', '使用说明.md', '活字印刷/读音.txt']
def copy(rel):
    a, b = os.path.join(PET, rel), os.path.join(REPO, rel); os.makedirs(os.path.dirname(b), exist_ok=True); d = open(a, 'rb').read()
    if rel.lower().endswith(TEXT):
        for h in (HOME, HOME.replace('\\', '/')): d = d.replace(h.encode(), b'~')
    open(b, 'wb').write(d)
def walk(d, ok):
    for root, _, names in os.walk(os.path.join(PET, d)):
        for n in names:
            if n.lower().endswith(ok) and '__pycache__' not in root: yield os.path.relpath(os.path.join(root, n), PET).replace('\\', '/')
for d in ('制作脚本', 'otto-copywriting', '活字印刷'): shutil.rmtree(os.path.join(REPO, d), ignore_errors=True)
L = TABLES + list(walk('制作脚本', TEXT + ('.ico', '栗子头.png'))) + list(walk('otto-copywriting', TEXT))
for f in L: copy(f)
used = {}
for l in open(os.path.join(HERE, '打包古神.py'), encoding='utf-8'):
    m = re.match(r'(\S+)\s+(BV\w{10})\s', l)
    if m: used.setdefault(m[2], []).append(m[1])
info = {}
def dig(x):
    if isinstance(x, dict):
        v = x.get('bvid') or x.get('bv')
        if v: info.setdefault(v, (x.get('title') or '', x.get('author') or x.get('up') or ''))
        for y in x.values(): dig(y)
    elif isinstance(x, list): [dig(y) for y in x]
dig(json.load(open(os.path.join(PET, '绿幕古神', '候选.json'), encoding='utf-8')))
for l in open(os.path.join(PET, '绿幕古神', '索引.md'), encoding='utf-8'):
    c = [x.strip() for x in l.split('|')]; m = re.findall(r'BV\w{10}', c[-2]) if len(c) > 8 else []
    if m: info[m[0]] = (re.sub(r'^\[(.*)\]\(<.*$', r'\1', c[2]), c[3])
bad = [b for b in used if not info.get(b, ('', ''))[1]]
if bad: print('没查到作者：', {b: used[b] for b in bad})
clean = lambda s: re.sub(r'<[^>]+>', '', s).replace('|', '／')
rows = sorted(((info.get(b, ('', '（见原视频）')), b, n) for b, n in used.items()), key=lambda r: r[0][1])
open(os.path.join(REPO, '素材来源.md'), 'w', encoding='utf-8', newline='\n').write('''# 素材来源

桌宠里的东西大多是大家做的，谢谢各位。哪位作者不想自己的素材出现在这里，[开个 issue](../../issues) 说一声就删。

## 古神（绿幕素材）

| 古神 | 作者 | 原视频 |
|---|---|---|
''' + ''.join('| %s | %s | [%s](https://www.bilibili.com/video/%s/) |\n' % ('、'.join(n), clean(a), clean(t) or b, b) for (t, a), b, n in rows) + open(os.path.join(HERE, '安装', '其他来源.md'), encoding='utf-8').read())
if len(sys.argv) > 1:
    out = sys.argv[1]; os.makedirs(out, exist_ok=True); shutil.copyfile(os.path.join(PET, '安装包', '说的道理桌宠安装包.exe'), os.path.join(out, 'DaoliPet-Setup.exe'))
    with zipfile.ZipFile(os.path.join(PET, '安装包', '临时', 'payload.zip')) as i, zipfile.ZipFile(os.path.join(out, 'DaoliPet-Portable.zip'), 'w') as o:
        for z in i.infolist():
            if z.filename != '卸载.exe': o.writestr('说的道理桌宠/' + z.filename, i.read(z), z.compress_type)
print(len(L), '个文件，', len(rows), '个素材出处')
