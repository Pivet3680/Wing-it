"""바람이 지나는 언덕. 루트에서 python -B Tools/FlutterMeadow/hills.py 실행."""
from pathlib import Path
import sys
from math import sin, cos, pi, exp
import numpy as np
from PIL import Image, ImageDraw
import meadow as m
import scenery as s

OUT = Path('Assets/_WingIt/Art/Environment/WindSweptHills')
OUT.mkdir(exist_ok=True, parents=True)
# 1-1과 동일한 0.75 격자와 흙·잔디 원화 생성기. 각 행은 시작 열, 끝 열(제외), 높이.
RUNS = [
    (-8, 26, 7),
    (26, 50, 11),
    (50, 68, 7),
    (68, 97, 11),
    (97, 112, 15),
    (112, 119, 10),
    (119, 132, 13),
    (132, 139, 10),
    (139, 152, 14),
    (152, 159, 11),
    (159, 181, 15),
    (190, 203, 15),
    (212, 239, 16),
    (239, 246, 11),
    (246, 267, 15),
    (267, 282, 19),
    (292, 308, 17),
    (308, 348, 13),
]


def terrain():
    islands = []
    for a, b, h in RUNS:
        if not islands or islands[-1][-1][1] != a:
            islands.append([])
        islands[-1].append((a, b, h))
    manifest = []
    for index, island in enumerate(islands):
        a = island[0][0]
        runs = [(b-u, h) for u, b, h in island]
        ground = m.render(runs, 14 + index)
        # 동일한 원화에서 잘라 경계 양쪽에 각각 한 픽셀을 남긴다.
        width = island[-1][1] - a
        cuts = [0] + [m.PAD + x*m.CELL for x in range(16, width-4, 16)] + [ground.width]
        for j, (l, r) in enumerate(zip(cuts, cuts[1:])):
            x = max(0, l-1)
            im = ground.crop((x, 0, min(ground.width,r+1), ground.height))
            im = im.crop((0, max(0, im.getbbox()[1]-3), im.width, im.height))
            name = f'Sod{index+1}_{j+1:02d}'
            im.save(OUT/(name+'.png'), compress_level=4)
            manifest.append(f'{name} {(a-42)*m.CELL+x-m.PAD} {m.BASE*m.CELL-m.PAD}')
        print('terrain',index+1,flush=True)
        del ground
    Path('Temp/HillsTerrain.txt').write_text('\n'.join(manifest),encoding='ascii')


def horizon():
    # 두 패널에 걸쳐 봉우리와 들판을 이어 만든다.
    w, h, ppu = 6400, 720, 40
    im = s.canvas(w, h, 891)
    d = ImageDraw.Draw(im)
    def crest(x):
        return -2.63 + .46*sin(.38*x) + .38*cos(x*.69) + .8*sin(.11*x+.54) + sum(
            k*exp(-((x-u)/4.3)**2) for u,k in [(-18,1.6),(6,1.35),(29,1.47),(51,1.72),(86,1.95)])
    for x in range(-49,110,5):
        for i in range(s.r.randint(1,6)):
            u=x+s.r.uniform(-1.7,1.7)
            s.grovelet(im,(u+50)*ppu,(5-crest(u))*ppu+5,s.r.uniform(16,54),s.r.choice(['#75999a','#8cab85','#8aa775']))
    for x,kind,z in [(-18,'mill',.79),(6,'keep',.64),(29,'mill',.9),(51,'mill',.65),(86,'keep',.83)]:
        s.village(im,(x+50)*ppu,(5-crest(x))*ppu+3,z,kind)
    s.ridge(im,crest,ppu,-50,5,'#9ab794',1,27)
    for j,c in enumerate(['#c2cb82','#95b578','#d5cd72','#a4bd6b','#dfc978','#92b35d','#7caa68']):
        def contour(x):
            return -3.06-j*.82+.68*cos(.39*x+j*1.63)+.13*sin(x*.72+j)+.62*sin(.092*x+.65*j)
        ys=s.ridge(im,contour,ppu,-50,5,c,2,53)
        for i in range(0,w-30,4):
            if s.r.random()>.36: continue
            y=ys[i]+s.r.uniform(5,34)
            d.polygon([(i,y),(i+8,y-2),(i+15,y-2),(i+3,y+1)],m.tint(c,s.r.choice([-13,16,29])))
    printed=Image.blend(im,m.paper(im,7112),.64)
    for i in range(2):
        printed.crop((i*3200,0,(i+1)*3200+1,h)).save(OUT/f'Fields{i}.png')

    # 1-1과 같은 종이 조각을 접은 연과 풀 이삭.
    s.out=OUT
    im=s.canvas(480,476,342)
    d=ImageDraw.Draw(im)
    pts=[(265-i*1.17+19*sin(i*.034),211+i) for i in range(221)]
    d.line(pts,'#927d69',4)
    for j in (45,111,187):
        u,v=pts[j]
        s.cut(im,[[(u-27,v-11),(u+23,v-14),(u+23,v+20),(u-26,v+9)]],'#d88957',2,60)
    for a,b,c in [((210,45),(377,89),'#f0b14e'),((377,89),(265,217),'#c4684c'),
                   ((265,217),(133,152),'#e8a652'),((133,152),(210,45),'#fff0b9')]:
        s.cut(im,[[a,b,(239,122)]],c,2,37)
    d.line([(210,45),(265,217)],'#ffe5ac',4)
    s.save(im,'Kite',.85,2)
    im=s.canvas(420,316,878)
    d=ImageDraw.Draw(im)
    for k in range(31):
        x=s.r.randrange(12,263)
        length=s.r.uniform(46,156)
        m.leaf(d,x,297,-s.r.uniform(.52,1.58),length,length*.15,s.r.choice(m.SOD[1:4]))
    for x,height in [(58,156),(88,228),(157,122),(198,171),(259,116)]:
        def at(z):
            return x+height*(z*.16+.43*z*z),296-height*z
        d.line([at(i/100) for i in range(98)],'#9aa241',5)
        for i in range(13):
            u,v=at(.73+.022*i)
            m.leaf(d,u,v,-1.11 if i%2 else -.23,23-i*.5,10,'#f8d67b' if i%2 else '#f8eba3')
    s.save(im,'Oats',.8,2)



def light():
    # 288 x 32 유닛. 채널별로 햇빛, 발밑 음영, 잎그늘을 분리한다.
    w,h=4096,512
    x=np.linspace(-52,236,w,dtype='f')[None,:]
    y=np.linspace(18,-14,h,dtype='f')[:,None]
    def bell(t):
        return np.exp(-t*t)
    soil=np.full_like(x,-14)
    for a,b,level in RUNS:
        soil[(x>=a*.75-31.871)&(x<b*.75-31.871)]=(level-13)*.75-.2
    depth=soil-y
    canopy=np.zeros_like(x)
    roots=np.zeros_like(x)
    for cx in [-23.4,2.4,10.7,26.8,29,44,49.8,60.4,62.4,65,73.9,75.5,78,91,132,140.6,143,155.2,158,160.5,193,195.5,208.8,220,222.6]:
        r=2.3 if cx in (2.4,44,62.4,78,140.6,158,193,222.6) else 1.25
        canopy+=bell((x-cx-1.07)/r)
        roots+=bell((x-cx-.14)/(.41*r))
    for cx in [-33.56,-31.8,-30.91,-30.02,-29.13,136.879,216.379]:
        roots+=bell((x-cx)/.31)
    rng=np.random.default_rng(321)
    def noise(a,b):
        return np.array(Image.fromarray(rng.normal(size=(b,a)).astype('f')).resize((w,h),Image.Resampling.BICUBIC))
    occ=np.clip(depth/9,0,.34)+.15*bell((depth-.42)/.2)+.54*roots*bell((depth-.04)/.135)
    for left,right,k in RUNS:
        for wall,sign in [(left,-1),(right,1)]:
            if any((b==left if sign<0 else a==right) and z>k for a,b,z in RUNS):
                occ+=.31*bell((x-(wall*.75-31.871)+sign*.18)/.28)*bell((depth-.2)/1.42)
    sun=.71+.069*np.sin(x*1.24+.41*y)+.038*noise(134,16)
    leaves=np.clip(canopy,0,1)*(.24+.115*noise(635,105)+.058*noise(1243,168))
    leaves*=.22+.78*bell((depth-.24)/1.55)
    mask=np.stack((sun,occ,leaves),axis=-1)
    Image.fromarray(np.uint8(mask.clip(0,1)*255)).save(OUT/'GrassLight.png')


if __name__ == '__main__':
    terrain()
    horizon()
    light()
