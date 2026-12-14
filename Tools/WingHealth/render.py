"""종이 하트, 길이 조절 리본, 피격 및 회복 프레임을 같은 원화로 만든다."""
from math import sin, cos, pi
from pathlib import Path
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = (Path(sys.argv[1]) if len(sys.argv) > 1 else
       Path(__file__).resolve().parents[2] / 'Assets/_WingIt/Art/UI/Hud/Health')
OUT.mkdir(parents=True, exist_ok=True)
S = 6
INK = '#4c2b3e'
HQ = Image.Resampling.LANCZOS


def blank(w, h):
    return Image.new('RGBA', (w*S, h*S))


def px(points):
    return [(round(x*S), round(y*S)) for x, y in points]


def line(im, points, color, width):
    d = ImageDraw.Draw(im)
    d.line(px(points), color, width=round(width*S), joint='curve')
    r = width*S*.48
    for x, y in px(points):
        d.ellipse((x-r, y-r, x+r, y+r), color)


def poly(im, points, fill, edge=None, width=1):
    ImageDraw.Draw(im).polygon(px(points), fill)
    if edge:
        line(im, [*points, points[0]], edge, width)


def paper(im, seed):
    colors = np.array(im)
    h, w = colors.shape[:2]
    rng = np.random.default_rng(seed)
    grain = rng.normal(0, 6, (h, w))
    for n, strength in [(3, 4.8), (9, 4.2), (27, 3.0), (70, 1.8)]:
        dots = rng.normal(0, strength, (h//n, w//n)).astype('f')
        grain += np.asarray(Image.fromarray(dots).resize((w, h), Image.Resampling.BICUBIC))
    colors[:, :, :3] = np.clip(colors[:, :, :3]+grain[:, :, None], 0, 255)
    top = Image.fromarray(colors)
    result = Image.new('RGBA', im.size, (63, 28, 43, 0))
    result.putalpha(im.getchannel('A').filter(ImageFilter.GaussianBlur(1.15*S)).point(lambda a: a*.34))
    shadow = blank(w//S, h//S)
    shadow.alpha_composite(result, (0, round(1.65*S)))
    shadow.alpha_composite(top)
    return shadow


def glint(im, x, y, r, stroke=None):
    poly(im, [(x+u*r, y+v*r) for u,v in [(0,-1),(.25,-.24),(.92,0),(.25,.23),
          (0,1),(-.24,.23),(-.92,0),(-.24,-.24)]], '#fffde9', stroke, r*.22)


def heart(full):
    im = blank(64, 64)
    # 종이 모서리를 둥글게 접어 두 갈래가 명확히 보이도록 한다.
    shape = [(32,15),(39,9),(44,7.5),(51,8),(57.5,13.5),(60,20),(59.5,26),
             (56,33),(47,43),(32,55.5),(17,43),(8,33),(4.5,26),(4,19),
             (7.5,12.5),(13,8),(21,7.5),(26,9.5)]
    def inset(k, dy=0):
        return [(32+k*(x-32), 29+dy+k*(y-29)) for x,y in shape]
    if full:
        poly(im, inset(1,1.6), '#8f253b', INK, 4.3)
        poly(im, shape, '#ff6650', '#5d2034', 3.6)
        poly(im, inset(.954), '#ff5347', '#ffb075', 1.7)
        p = inset(.95)
        tip, ridge = p[9], (32,28)
        poly(im, [p[0],*p[1:9],tip], '#de253e')
        poly(im, [p[0],*p[1:6],(47,17),ridge], '#f43e43')
        poly(im, [*p[1:6], (47,17)], '#ff795b')
        poly(im, [p[5],*p[6:9],tip,(47,17)], '#b91e3c')
        poly(im, [p[5],p[6],p[7],(47,17)], '#e8323a')
        poly(im, [*p[12:],p[0],ridge,(17,16)], '#ff7761')
        poly(im, [p[11],*p[12:16],(17,16)], '#ff9470')
        poly(im, [tip,p[10],p[11],(17,16)], '#ec3745')
        poly(im, [(17,16),ridge,tip], '#ff574b')
        line(im, [p[13],p[14],p[15],p[16]], '#ffe0a0', 1.95)
        line(im, [p[1],p[2],p[3],p[4]], '#ffbd83', 1.55)
        line(im, [p[0],(32,28),(32,47)], '#ff8a6b', .88)
        glint(im, 17.6, 19.4, 6.3)
    else:
        poly(im, inset(1,1.3), '#fff8d7', '#fff9e4', 3.9)
        poly(im, shape, '#77505a', '#673f4a', 3.5)
        poly(im, inset(.88,1.4), '#bf9279', '#956556', 1.8)
        poly(im, inset(.78,2.2), '#e4c19e', '#ffe1b0', 1.5)
        p = inset(.78,2.2)
        poly(im, [p[0], *p[1:10]], '#d5ad92')
    return paper(im, 76)


def ribbon():
    im = blank(364,96)
    # 양쪽 접힌 꼬리와 장식은 늘어나지 않는 9슬라이스 가장자리에 둔다.
    for right in [False,True]:
        def flip(points):
            return [(364-x if right else x,y) for x,y in points]
        def face(points, c, edge=None, width=1):
            poly(im, flip(points), c, edge, width)
        face([(5,22),(64,29),(67,83),(6,77),(21,51)], '#284d73', INK, 4.7)
        face([(8,25),(55,31),(55,75),(9,75),(24,51)], '#4886a8')
        face([(9,25),(53,30),(52,40),(18,39)], '#7ec4d7')
        face([(22,55),(48,43),(56,77),(11,75)], '#366186')
        line(im, flip([(12,30),(45,34)]), '#ffebb2', 1.9)
        line(im, flip([(14,71),(46,73)]), '#e7b36a', 1.9)
        face([(33,36),(60,55),(62,82),(38,70)], '#243857', INK, 3)
    outer = [(51,9),(313,9),(326,17),(330,67),(316,82),(48,82),(34,67),(38,17)]
    poly(im, [(x,y+3.5) for x,y in outer], '#a65342', INK, 5.2)
    poly(im, outer, '#e79c50', INK, 4.5)
    poly(im, [(51,11),(313,11),(324,18),(328,61),(315,76),(49,76),(36,61),(40,18)], '#ffd581')
    poly(im, [(53,13),(311,13),(322,20),(325,62),(314,74),(50,74),(39,62),(42,20)], '#fff0c9')
    line(im, [(40,48),(42,20),(52,12),(312,12),(322,20)], '#fffbe1', 3.1)
    line(im, [(41,65),(50,75),(314,75),(323,65)], '#f3bf77', 2)
    for x in [56,308]:
        poly(im, [(x,36),(x+6,45),(x,54),(x-6,45)], '#f7b643','#78402f',2)
        poly(im, [(x,37),(x,47),(x-5,45)], '#fff3ae')
    ribbon_art = blank(364,96)
    ribbon_art.alpha_composite(im,(0,3*S))
    return paper(ribbon_art, 17)


filled, empty = heart(True), heart(False)
for name, im in [('HealthHeartFull',filled), ('HealthHeartEmpty',empty), ('HealthBarBacking',ribbon())]:
    im.resize((im.width//2,im.height//2), HQ).save(OUT/(name+'.png'))


def stamp(im, art, x, y, w, h, angle=0, opacity=1):
    tile = art.resize((round(w*S),round(h*S)),HQ)
    if angle:
        tile = tile.rotate(angle, resample=Image.Resampling.BICUBIC, expand=True)
    if opacity < 1:
        tile.putalpha(tile.getchannel('A').point(lambda a:a*opacity))
    im.alpha_composite(tile, (round(x*S-tile.width/2), round(y*S-tile.height/2)))


def hit(t):
    im = blank(128,128)
    jolt = sin(t*pi*4)*(1-t)**3
    stamp(im, empty, 64+5*jolt,64,64,64,7*jolt)
    # 빈칸은 첫 프레임부터 보인다. 접힌 종잇조각이 양쪽으로 흩어진다.
    for i, (dx,dy,r) in enumerate([(-31,-14,11),(35,-20,10),(22,19,7),(-17,16,6)]):
        a = min(1,t*(1+i*.12))
        dist = .47+.95*(1-(1-a)**2)
        x,y = 64+dx*dist, 64+dy*dist-16*sin(pi*a)+23*a*a
        size = r*(1-a**1.7)
        if size < .7:
            continue
        angle = i*1.48+a*(5 if i%2 else -5)
        def corner(u,v):
            return (x+size*(u*cos(angle)-v*sin(angle)),y+size*(u*sin(angle)+v*cos(angle)))
        p = [corner(-.85,-.84),corner(.96,-.26),corner(.2,1)]
        poly(im,p,'#e32844','#85233a',.17*size)
        poly(im,[p[0],corner(.35,-.46),p[2]],'#ff8a62')
    return im


def heal(t):
    im = blank(128,128)
    spring = sin(2.5*pi*t)*(1-t)**2
    w = 64*(1-.27*max(0,1-8*t)+.29*spring)
    stamp(im,filled,64,64-3*spring,w,64*(1+.16*spring),-6*spring)
    for dx,dy,r,delay in [(28,-24,12,0),(-30,4,8,.12),(12,24,6,.28)]:
        a = max(0,(t-delay)/(1-delay))
        size = r*sin(pi*a)**1.5
        if size>.8:
            glint(im,64+dx*(.92+.34*a),64+dy-13*a,size,'#de7b16')
    return im


# 12 프레임씩, 위에서 아래로 피격 다음 회복. 각 칸은 정지 그림의 두 배 영역이다.
sheet = Image.new('RGBA',(4*192,6*192))
for index in range(24):
    t = (index%12)/12
    frame = hit(t) if index<12 else heal(t)
    sheet.paste(frame.resize((192,192),HQ),((index%4)*192,(index//4)*192))
sheet.save(OUT/'HeartResponse.png')

