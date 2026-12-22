# 把 棍语音拓展包 里的语音放进桌宠的 语音 文件夹。已经统一过音量，直接拷；同名的不覆盖
import os, shutil
HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); PACK = os.path.join(os.path.dirname(HERE), '棍语音拓展包'); n = 0
for k in ('古神语', '鬼叫', '说话', '急眼'):
    os.makedirs(os.path.join(HERE, '语音', k), exist_ok=True)
    for f in os.listdir(os.path.join(PACK, k)):
        if os.path.exists(os.path.join(HERE, '语音', k, f)): continue
        shutil.copy2(os.path.join(PACK, k, f), os.path.join(HERE, '语音', k, f)); n += 1
print('新放进去', n, '条')
