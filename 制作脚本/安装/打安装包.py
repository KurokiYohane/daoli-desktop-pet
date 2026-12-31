# 生成 安装包/说的道理桌宠安装包.exe：先编译桌宠，再把要带的文件压进一个 exe
# python 打安装包.py。不带进去的：你的设置、日记、AI key，和不许转发的那包 MIDI
import os, sys, subprocess, zipfile
HERE = os.path.dirname(os.path.abspath(__file__)); PET = os.path.dirname(os.path.dirname(HERE)); OUT = os.path.join(PET, '安装包'); TMP = sys.argv[1] if len(sys.argv) > 1 else os.path.join(OUT, '临时')
CSC = os.path.join(os.environ['WINDIR'], r'Microsoft.NET\Framework64\v4.0.30319\csc.exe')
FILES = ['AI人设.txt', '台词本.txt', '道理的反应.txt', '语音用法.txt', '打工见闻.txt', '语音心情.txt', '古神价钱.txt', '街坊事.txt', '群里的话.txt', '掌柜台词.txt', '掌柜原声.txt', '掌柜玩法.txt', '掌柜人设.txt', '古神语.txt', '打歌弹幕.txt', '连续剧.txt', '节日.txt', '听人声.bin', '招牌字.ttf', '招牌字-许可.txt', '使用说明.md', '中奖.wav', '吉诗草.mp3', '冰.png', '欧内的手.png', '跳脸.png', '轮椅.png', '轮椅冲.pet', '说的道理.pet', '铜钱韭菜盒子.png', '铜钱韭菜盒子光.png', '韭菜盒子.png']
DIRS = {'古神': ('.pet', '.mp3'), '掌柜': ('.pet', '.mp3', '.png', '.jpg'), '压缩图': ('.px',), '演奏': ('.wav',), '活字印刷': ('.wav', '.txt'), '语音': None, 'otto-copywriting': ('.md', '.yaml'), '表演才艺midi/其他midi': ('.mid',)}   # MIDI-….zip 是 Uaaaaak 的，作者不让转发文件

def csc(out, *more):
    r = subprocess.run([CSC, '/nologo', '/utf8output', '/codepage:65001', '/target:winexe', '/platform:x64', '/optimize+', '/win32icon:' + os.path.join(HERE, '栗子头.ico'), '/win32manifest:' + os.path.join(PET, '制作脚本', 'app.manifest'),
        '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:System.IO.Compression.dll', '/r:System.IO.Compression.FileSystem.dll', '/resource:' + os.path.join(HERE, '栗子头.png') + ',栗子头.png', '/out:' + out, *more, os.path.join(HERE, 'Setup.cs')], capture_output=True)
    if r.returncode: sys.exit(r.stdout.decode('utf-8', 'replace'))

if __name__ == '__main__':
    os.makedirs(TMP, exist_ok=True); exe = os.path.join(TMP, '说的道理桌宠.exe'); src = os.path.join(PET, '制作脚本')
    r = subprocess.run([CSC, '/nologo', '/utf8output', '/unsafe', '/codepage:65001', '/target:winexe', '/platform:x64', '/optimize+', '/nowarn:0108,1690', '/win32manifest:' + src + r'\app.manifest', '/win32icon:' + src + r'\图标.ico', '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll',
        '/r:System.Web.Extensions.dll', '/r:System.Security.dll', '/r:System.IO.Compression.dll', '/r:System.IO.Compression.FileSystem.dll', '/out:' + exe] + [os.path.join(src, f) for f in sorted(os.listdir(src)) if f.endswith('.cs')], capture_output=True)
    if r.returncode: sys.exit(r.stdout.decode('utf-8', 'replace'))
    gone = os.path.join(TMP, '卸载.exe'); csc(gone); jobs = [(exe, '说的道理桌宠.exe'), (gone, '卸载.exe')] + [(os.path.join(PET, f), f) for f in FILES]
    for d, ok in DIRS.items():
        for root, _, names in os.walk(os.path.join(PET, d)):
            for n in names:
                if n.startswith('._') or n == 'desktop.ini' or ok and not n.lower().endswith(ok): continue
                f = os.path.join(root, n); jobs.append((f, os.path.relpath(f, PET).replace('\\', '/')))
    z = os.path.join(TMP, 'payload.zip')
    with zipfile.ZipFile(z, 'w') as o:
        for f, n in jobs:
            if n.lower().endswith(('.md', '.txt', '.yaml')):   # 文字里别带着你的用户名
                b = open(f, 'rb').read(); home = os.path.expanduser('~')
                for h in (home, home.replace('\\', '/')): b = b.replace(h.encode(), b'~')
                o.writestr(n, b, zipfile.ZIP_DEFLATED); continue
            o.write(f, n, zipfile.ZIP_STORED if n.lower().endswith(('.mp3', '.pet', '.png')) else zipfile.ZIP_DEFLATED, 6)
    out = os.path.join(OUT, '说的道理桌宠安装包.exe'); csc(out, '/resource:' + z + ',payload.zip')
    print('%d 个文件，%.0f MB → %s' % (len(jobs), os.path.getsize(out) / 1e6, out))
