# 小卖部掌柜（NYN 姐贵）的动画、店面、语音，从 绿幕古神/nyn 里的 GB/BB 视频做成 掌柜 文件夹。
# 用法：python 打包掌柜.py [画|贴|话] [名字…]，要 numpy、pillow、scipy；FFMPEG 用环境变量指定
import os, sys, glob, io, struct, subprocess
import numpy as np
from PIL import Image
from scipy import ndimage
HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); SRC = os.path.join(HERE, '绿幕古神', 'nyn'); OUT = os.path.join(HERE, '掌柜'); FF = os.environ.get('FFMPEG', 'ffmpeg'); FPS = 10; BOX = 236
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
慢舞 BV1Mv4y1U7bC 11.2 18.6 .25 0 .75 1 1
怪舞二 BV1Qa4y1y7Pm 10.4 18 .22 .06 .78 1 1
吹喇叭 sm31288821 0 3 .1 0 .95 1 1
钻头 nynDrill 0 3 .1 0 .9 1 1
圆蛋 nynRoundEgg 0 1.8 .1 0 .9 1 1
绕圈 nynRoute 0 3.2 .1 0 .9 1 1
扭扭 134619168 0 8 .1 0 .9 1 1
扭扭二 134619168 8.5 17.5 .1 0 .9 1 1
机械 BV1ax411V7jk 5.5 10.5 .3 0 .75 1 1
抱抱 BV1haCMzvE3o 3 10.5 0 .02 1 .95 0
跟牛乳 BV1S54y1Q7F7 28 29.8 .1 0 .9 1 1
晃悠 BV1xANUzVE9J 9 9.8 .3 0 .72 1 1
打瞌睡 sm31945874 14 24 .3 0 .78 .595 1
睡着 sm31945874 27.5 36.5 .3 0 .78 .595 1
拍桌 sm30265696 11.5 18.5 .25 0 .78 .8 1
揽客 sm35906367 .3 5.6 .2 0 .8 1 1
夜舞 sm39415181 11.8 15 .2 0 .8 1 1
电舞 sm34078461 17.3 23.5 .2 0 .8 1 1
电舞二 sm34078461 29 35.5 .2 0 .8 1 1
电舞三 sm34078461 40.5 47 .2 0 .8 1 1
那个那个 sm32152601 0 3.9 .2 0 .8 1 1
跑来 sm30598781 2 5 .2 0 .8 1 1
摔倒 sm30598781 18.4 23 .1 .3 .9 1 1
敬礼 sm32029119 4 8 .2 0 .8 1 1
打游戏 sm31055152 1.6 6.6 .2 0 .8 1 1
纸片 sm32002962 4.3 6.6 .2 0 .8 1 1
一起走 sm32243809 .3 6.5 .05 0 .95 1 1
客_帕秋莉 sm38554668 12.4 13.4 0 0 .6 1 0
客_幽香 sm38556002 .4 1.6 .2 0 .9 1 0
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
# 名字 BV号 起 止。话写在 掌柜原声.txt 里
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
阿姆斯特丹 BV1GW411s7YL 0 1.6
爱丽丝讨厌 BV1GW411s7YL 2.1 3.9
兔子衣服土 BV1GW411s7YL 4.3 6.7
饭团乌冬 BV1GW411s7YL 9.5 11.9
线下聚会 BV1GW411s7YL 12.4 13.8
宝可梦晃 BV1GW411s7YL 14.3 16.5
朋友要走 BV1GW411s7YL 17.1 18.6
打广告 BV1GW411s7YL 19.3 20.7
高达模型 BV1GW411s7YL 24.5 25.6
哪一种 BV1GW411s7YL 28.7 31.4
笑起来吵 BV1GW411s7YL 37.2 39.4
语录说话 BV1GW411s7YL 53.7 56.4
探宝 BV1GW411s7YL 65.9 67.1
做什么模型 BV1GW411s7YL 77.9 80.0
帕秋莉 BV1GW411s7YL 95.8 96.9
帕露西 BV1GW411s7YL 97.3 98.5
靴子 BV1GW411s7YL 99.2 100.5
宝可梦不懂 BV1GW411s7YL 108.7 110.5
小圆 BV1GW411s7YL 115.6 117.3
玛格丽特 BV1GW411s7YL 117.9 119.3
想去幻想乡 BV1GW411s7YL 132.6 135.0
十年扭蛋 BV1GW411s7YL 142.1 146.0
旧模型 BV1GW411s7YL 146.8 150.3
神主的画 BV1GW411s7YL 155.6 158.1
叹气 BV1GW411s7YL 168.0 169.1
马肉好吃 BV1GW411s7YL 182.6 184.2
驱魔棒 BV1GW411s7YL 184.8 186.5
幽花 BV1GW411s7YL 186.9 188.0
做这个 BV1GW411s7YL 188.4 190.1
灵梦也是 BV1GW411s7YL 192.9 194.8
视觉系 BV1GW411s7YL 195.2 197.2
客_材料店 BV1As411U7V5 254.8 257.8
客_看一眼 BV1As411U7V5 258.4 260.4
客_那么 BV1As411U7V5 273.3 275.7
客_鸡蛋 BV1As411U7V5 277.9 279.3
客_牛奶 BV1As411U7V5 282.5 283.8
客_小麦粉 BV1As411U7V5 285.6 286.5
客_别干了 BV1As411U7V5 287.8 289.8
客_骗人 BV1As411U7V5 296.7 300.9
客_两块 BV1As411U7V5 311.3 312.7
客_幽香 BV1As411U7V5 263.5 266.6
客_灵梦番茶 BV1As411U7V5 84.8 88.0
客_灵梦喝茶 BV1As411U7V5 78.1 81.3
客_灵梦什么 BV1As411U7V5 130.1 130.9
客_灵梦站住 BV1As411U7V5 136.0 137.1
客_魔理沙我也要 BV1As411U7V5 81.8 84.5
客_魔理沙香味 BV1As411U7V5 115.6 117.2
客_魔理沙巧克力 BV1As411U7V5 193.3 195.8
客_魔理沙好吃 BV1As411U7V5 402.0 405.1
客_美铃吃不下 BV1As411U7V5 165.7 169.5
客_美铃找 BV1As411U7V5 473.8 477.0
客_咲夜偷懒 BV1As411U7V5 481.1 482.0
客_帕秋莉走门 BV1As411U7V5 246.8 251.0
114514 sm30309842 .05 .9
遵命 sm30309842 6.15 7.15
好悲伤 sm30309842 8.15 10.1
吓一跳 sm30309842 10.95 12.55
为什么 sm30309842 13.4 14.2
瞧你干的 sm30309842 15.15 16.35
请多关照 sm30309842 22.2 23
脑子有问题 sm30309842 29.35 30.8
草 sm30309842 33.65 34.4
好吃好吃 sm30309842 37.1 38.15
一般般 sm30309842 42.8 45.05
树才怪 sm30309842 45.95 46.8
沙拉吧 sm30309842 47.7 48.8
手帕手帕 sm30309842 49.8 51.75
手帕有 sm30309842 52.75 53.85
快去上班 sm30309842 56.45 57.95
这样这样 sm30309842 58.9 59.6
咦 sm31599844 .05 .95
好事啊 sm31599844 1.9 2.6
这个好 sm31599844 3.7 4.9
呜哦哦 sm31599844 5.95 6.9
真了不起 sm31599844 9.65 10.35
真可爱啊 sm31599844 11.4 12.9
好脏啊 sm31599844 13.9 17.2
蛋糕飞来 sm31599844 18.2 21.15
在此一句 sm31599844 22.3 23.55
得去煮饭 sm31599844 30.2 31.05
那行吧 sm31599844 32.1 32.9
因为嘛 sm31599844 38.95 40.3
刷推特 sm31599844 41.3 42.85
怎么办 sm31599844 46.85 47.6
为什么嘛 sm31599844 48.75 49.85
在干嘛呢 sm31599844 51.05 52.25
累死了 sm31599844 53.25 55.25
被拉黑 sm31599844 57.65 58.9
闹鬼了 sm31599844 63.65 64.5
老样子 sm31599844 65.6 66.8
没我不行 sm31599844 67.9 69.7
饶了我吧 sm31599844 71.05 72.3
不太懂 sm31599844 73.15 75.35
聊这么热闹 sm31599844 76.35 77.75
加油 sm31599844 79.15 79.95
好恶心 sm31599844 81 84.05
我不要 sm31599844 85.2 86.05
讨厌上班 sm31599844 86.95 88.25
我没说话 sm31599844 89.4 91.35
笑 sm31599844 92.85 93.8
还活着 sm31599844 99.75 101.75
还活着呢 sm31599844 102.9 103.7
声音迟到 sm31599844 104.85 107.4
还喘气呢 sm31599844 109 109.9
猜谜 sm31599844 111.15 114.2
啸叫了 sm31599844 115.3 116.85
关系真好 sm31599844 117.9 119
不想上班 sm31599844 120 121.6
别上当 sm31599844 122.7 123.95
惨叫 sm31599844 124.9 126.55
棒读的人 sm31910281 4.75 5.9
先热闹着 sm31910281 7.35 10
早中晚 sm31910281 13.65 15.9
全职主妇 sm31910281 17.3 19.1
好想辞职 sm31910281 22.9 24.8
操纵时间 sm31910281 26.25 28.1
看成毛豆 sm31910281 29.65 30.85
再利用 sm31910281 32.35 33.5
是什么呢 sm31910281 34.85 36.7
嗯长 sm31910281 38.15 39.3
是吧 sm31910281 40.75 42.55
嘿咻 sm31910281 44.1 44.95
是公主呢 sm31910281 49.35 50.3
真好骗 sm31910281 51.8 52.85
哈 sm31910281 54.25 54.7
笨蛋也能干 sm31910281 56.15 57.6
那是什么 sm31910281 59.1 60
选哪个好 sm31910281 61.4 63.4
等等嘛 sm31910281 64.8 66.6
不需要那种 sm31910281 68 69.25
用这种声音 sm31910281 70.75 72.75
不像话 sm31910281 74.2 75.05
状态正佳 sm31910281 76.45 78
痒痒痒 sm31910281 79.45 80.85
想要钱 sm31910281 82.25 83.5
心意收下 sm31910281 84.9 86.6
来唱歌 sm31910281 88 89.1
草莓更贵 sm31910281 90.6 93.3
喜欢草莓 sm31910281 94.8 95.8
不用勉强 sm31910281 97.1 98.7
讨厌那个 sm31910281 100.05 101.75
我说啊 sm31910281 103.15 104.1
烫烫烫茶 sm31910281 105.45 106.9
打哈欠 sm31910281 108.35 109.4
谢谢你哦 sm31910281 114.4 116.05
来来炒饭 sm31910281 121.9 123.3
晚酌 sm31910281 124.9 125.6
不知道嘛 sm31910281 127.1 128.2
喜欢葱 sm31910281 129.6 130.5
呕 sm31910281 141 141.45
粘上什么 sm31910281 143 144.6
想喝冰红茶 sm31234027 .05 1.75
啊不好意思 sm31234027 3.15 4.2
抓鳄鱼 sm31234027 5.45 7.15
有有 sm31234027 9.85 11.05
可以有 sm31234027 12 12.65
诶 sm31234027 15.2 15.75
原创角色 sm31234027 19 20.05
肚子饿 sm31234027 21.1 22.25
狐狸乌冬 sm31234027 23.45 24.45
对不起呀 sm31234027 25.55 26.55
这是什么 sm31234027 29.3 30
转头就忘 sm31234027 36.2 37.6
手机发烫 sm31234027 38.85 40.75
对呀 sm31234027 43.8 44.5
没用过电脑 sm31234027 45.5 48.15
哪有这种事 sm31234027 53 54.3
累了辛苦啦 sm31234027 55.35 56.55
太懂了 sm31234027 57.55 58.3
喂 sm31234027 62.3 63
不是没有 sm31234027 63.95 65.35
原来如此 sm31234027 66.35 66.85
真有意思 sm31234027 67.85 68.75
别哈我 sm31234027 69.8 71.15
电池不行 sm31234027 72.35 73.8
看了帮助 sm31234027 74.75 76.05
抱歉啦 sm31234027 82 83.9
看不下去 sm31234027 85 86.65
不妙啊 sm31234027 87.7 88.4
对吧 sm31234027 89.4 90.3
嗯 sm31234027 93.05 93.65
水很深 sm31234027 94.75 96.45
出什么事 sm31234027 101.8 102.95
搞错了 sm31234027 109.25 110.45
好想看啊 sm31234027 114.6 116.05
换一下就好 sm31234027 117.1 118.05
不是我做的 sm31234027 119.3 121.65
最喜欢了 sm31234027 128.7 129.55
帮我找找 sm31234027 130.6 131.55
好可怕 sm31234027 135 137.25
客_你好幽香 BV1As411U7V5 266.65 268.1
客_给灵梦 BV1As411U7V5 315.1 318.25
客_又偷懒 BV1As411U7V5 320.75 324.95
客_这个给你 BV1As411U7V5 328.15 330.65
客_买到两块 BV1As411U7V5 331.45 334.55
客_魔理沙也有 BV1As411U7V5 343.55 348.05
客_只买得到 BV1As411U7V5 350.4 357.95
客_好难受啦 BV1As411U7V5 366.95 370.8
客_走啦 BV1As411U7V5 406.35 408.9
客_做点心送人 BV1As411U7V5 268.25 272
客_情人节由来 BV1As411U7V5 301.25 307.4
客_没来哦 BV1As411U7V5 108.1 109.05
客_其实我 BV1As411U7V5 118 121.95
客_在休息 BV1As411U7V5 325.7 327.2
客_我也有 BV1As411U7V5 335.2 340.2
客_手工巧克力 BV1As411U7V5 382.5 386.45
客_呜呜呜 BV1As411U7V5 387.7 392
客_碎掉了 BV1As411U7V5 415.2 420.1
客_这么惊讶 BV1As411U7V5 93.75 95.65
客_去图书馆 BV1As411U7V5 96.2 101.1
客_爱丽丝不在家 BV1As411U7V5 101.45 107.2
客_一个人去 BV1As411U7V5 109.95 113.85
客_又喝茶偷懒 BV1As411U7V5 122.75 127.45
客_灵梦懒虫 BV1As411U7V5 127.9 129.8
客_灵梦生气了 BV1As411U7V5 131.65 135.7
客_到红魔馆了 BV1As411U7V5 145.55 149.3
客_今天走门 BV1As411U7V5 154.45 159.7
客_又打瞌睡 BV1As411U7V5 170.6 173.2
客_恶作剧 BV1As411U7V5 185.1 191.1
客_给咲夜的 BV1As411U7V5 196.35 202
客_料理是爱 BV1As411U7V5 202.65 208.05
客_味道普通 BV1As411U7V5 213.05 214.05
客_抹嘴上 BV1As411U7V5 214.9 220.35
客_会以为自己吃的 BV1As411U7V5 228.5 232
客_去找帕秋莉 BV1As411U7V5 232.7 234.95
客_没人吗 BV1As411U7V5 235.75 239.95
客_魔炮 BV1As411U7V5 242.05 246.4
客_爱丽丝来啦 BV1As411U7V5 341.2 342.95
客_给我的吗 BV1As411U7V5 348.7 349.95
客_都高兴 BV1As411U7V5 358.55 363.9
客_白情还礼 BV1As411U7V5 371.45 375.3
客_灵梦干嘛呢 BV1As411U7V5 394.9 396.35
客_拿一个 BV1As411U7V5 397 400.9
客_等等我 BV1As411U7V5 410 413.1
客_美铃好开心 BV1As411U7V5 175.1 180.45
客_对不起 BV1As411U7V5 482.3 484.7
客_做了巧克力 BV1As411U7V5 485.2 489.15
客_弄丢了 BV1As411U7V5 489.45 491.25
客_自己吃掉了 BV1As411U7V5 495.5 499.5
客_特地做的 BV1As411U7V5 502.05 504.1
客_诶美铃 BV1As411U7V5 507.65 508.55
客_沾着巧克力 BV1As411U7V5 491.85 495.35
客_你真是的 BV1As411U7V5 505.2 506.9
客_很甜 BV1As411U7V5 510.9 514.15
'''
def run(*a): return subprocess.run([FF, '-v', 'error', '-y', *a], check=True, capture_output=True).stdout
def src(bv): return [f for f in sorted(glob.glob(os.path.join(glob.escape(os.path.dirname(SRC)), '**', '*%s*' % bv), recursive=True)) if f.endswith(('.mp4', '.avi', '.mp3'))][0]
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
        r, g, b, a = [x.resize((w, h), Image.LANCZOS) for x in Image.fromarray(c[box[1]:box[3], box[0]:box[2]], 'RGBA').split()]; o = Image.new('RGB', (w * 2, h)); o.paste(Image.merge('RGB', (r, g, b)), (0, 0)); o.paste(Image.merge('RGB', (a, a, a)), (w, 0)); e = io.BytesIO(); o.save(e, 'JPEG', quality=76, subsampling=0); fr.append(e.getvalue())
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
    subprocess.run([FF, '-v', 'error', '-y', '-f', 's16le', '-ar', str(SR), '-ac', '1', '-i', '-', '-map_metadata', '-1', '-b:a', '56k', os.path.join(OUT, n + '.mp3')], input=(x * 32767).astype('<i2').tobytes(), check=True); print(n, '%.2f–%.2f' % (a + i / SR, a + j / SR), '%.2f 秒' % (len(x) / SR), flush=True)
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
