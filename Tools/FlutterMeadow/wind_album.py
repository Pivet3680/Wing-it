"""Wind-Swept Hills. 프로젝트 루트에서 python -B Tools/FlutterMeadow/wind_album.py"""
from math import sin, cos, pi, exp
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
import scenery as s
import story_page as page
from meadow import leaf, paper, tint

out = Path("Assets/_WingIt/Art/Environment/WindSweptHills/Album")
out.mkdir(parents=True, exist_ok=True)
r = s.r


def print_sheet(im, name, grain=.65, split=False):
    sheet = Image.blend(im, paper(im, sum(map(ord, name)) * 113), grain)
    if not split:
        sheet.save(out / (name + '.png'))
        return
    # One common sample keeps bilinear filtering continuous at the join.
    mid = sheet.width // 2
    for i in range(2):
        sheet.crop((mid*i, 0, mid*(i+1)+1, im.height)).save(out / f'{name}{i}.png')


def breeze(d, x, y, w, h, c):
    for i in range(2):
        path = [(x+w*t+i*w*.16, y-h*(.4*t+sin(t*5)*.34)+i*h*.20)
                for t in np.linspace(0, 1-i*.24, 84)]
        d.polygon(path+[(u, v+h*.065*max(0,sin(j*pi/83))**1.2) for j,(u,v) in enumerate(path)][::-1], c)


def sky():
    im = s.canvas(2700, 900, 172)
    d = ImageDraw.Draw(im)
    for y in range(im.height):
        t = np.clip((y-110)/388, 0, 1)
        d.line((0,y,2700,y), s.mix('#6cb9dc','#fff1c6',t**1.32))
    for rad,c in [(81,'#f7e9b5'),(74,'#ffe7aa'),(68,'#fff8d9')]:
        d.polygon(s.irregular(990,306,rad,rad,.009,132),c)
    for x,y,a in [(357,280,282),(908,357,306),(1203,236,286),(1420,319,254),
                  (1750,196,324),(1950,375,272),(2101,284,228)]:
        breeze(d,x,y,a,40,'#fffae2' if y>300 else '#d8eeed')
    for x,y in [(702,282),(1240,293),(1530,192),(1880,265)]:
        for n in range(r.randint(2,4)):
            u,v=x+n*26,y+r.uniform(-13,13)
            size=r.uniform(6,13)
            d.polygon([(u+a*size,v+b*size) for a,b in
                       [(-1,-.45),(-.4,-.39),(0,-.08),(.42,-.46),(1,-.61),(.28,-.2),(0,.29),(-.32,-.08)]],'#7b9da5')
    print_sheet(im,'TradeWinds',.49)
    # Long, asymmetric cloud banks, tapering along the breeze.
    for k in range(4):
        im=s.canvas(900,220,473+k)
        clouds=[]
        for x,y,w,h in [[(225,104,117,66),(364,122,94,38),(132,133,72,32),(484,144,134,19)],
                        [(343,129,215,39),(202,133,91,34),(540,148,128,19)],
                        [(435,115,120,57),(326,87,99,78),(144,132,121,37),(602,141,124,21)],
                        [(131,130,68,35),(237,122,91,39),(388,128,106,34),(509,146,119,18)]][k]:
            clouds.append(s.irregular(x,y,w,h,.028))
        clouds.append([(17,155),(240,131),(492,149),(872,157),(519,171),(215,173)])
        for i,c in [(2,'#ead4ae'),(1,'#fce8c3'),(0,'#fff9e6')]:
            s.cut(im,[[(x+i*10,y+i*11) for x,y in cloud] for cloud in clouds],c,2,28,8)
        d=ImageDraw.Draw(im)
        breeze(d,520,93,304,35,'#fff9e6')
        print_sheet(im.resize((450,110),Image.Resampling.LANCZOS),f'Cirrus{k}',.43)


def distance():
    im=s.canvas(3888,828,289)
    # Wide fells, occasional steep paper folds and a ribbon of water below.
    for j,c in enumerate(['#b6ced6','#9ebfc8','#8bb5bc','#85b5ab']):
        def top(x):
            q=x+8*j
            return .44-.86*j+1.1*sin(q/6.45)+.61*sin(q/3.1+.71*j)+.2*cos(q/1.48)
        ys=s.ridge(im,top,36,-50,7,c,2,32,.64)
        d=ImageDraw.Draw(im)
        for i in range(9,len(ys)-137,9):
            x = i/36-50
            if top(x)<max(top(x-.25),top(x+.25)):
                continue
            xx=list(range(i,min(i+137,len(ys))))
            d.polygon([(k,ys[k]+1) for k in xx]+[(i+222,ys[i]+181),(i+49,ys[i]+70)],tint(c,-9))
    s.ridge(im,lambda x:-2.5+.12*cos(x/7),36,-50,7,'#b1d5cd',1,22,.28)
    d=ImageDraw.Draw(im)
    for _ in range(220):
        x,y=r.randrange(3888),r.randint(352,442)
        d.polygon([(x,y),(x+38,y+1),(x+9,y+3)],r.choice(['#dee5cc','#cfe7d8','#8fbcc2']))
    print_sheet(im,'Fells',.59)


def mill(im,x,y,h,angle):
    d=ImageDraw.Draw(im)
    def poly(c,*pts):
        d.polygon([(x+u*h,y+v*h) for u,v in pts],c)
    poly('#fbebc5',(-.3,.1),(-.17,-.91),(.16,-.91),(.3,.14))
    poly('#d4ac87',(.04,-.86),(.17,-.91),(.3,.12),(.09,.12))
    poly('#ad644c',(-.27,-.85),(-.06,-1.19),(.06,-1.18),(.27,-.84))
    poly('#d78a5b',(-.27,-.85),(-.06,-1.19),(.06,-1.18),(-.02,-.85))
    poly('#825c50',(-.12,.06),(-.10,-.19),(-.04,-.236),(.022,-.21),(.03,.07))
    poly('#78665e',(-.066,-.45),(-.066,-.56),(.01,-.56),(.01,-.45))
    for a in np.arange(4)*pi/2+angle:
        def arm(t,w):
            return (x+h*(t*cos(a)-w*sin(a)), y+h*(t*sin(a)+w*cos(a)-.88))
        d.polygon([arm(.21,.0),arm(.88,0),arm(.85,.168),arm(.27,.086)],'#fff3cb')
        d.line([arm(.0,0),arm(.91,0)],'#986d59',max(2,int(h*.038)))
        for t in [.43,.65,.83]:
            d.line([arm(t,.0),arm(t,.081+t*.09)],'#e5bc90',max(1,int(h*.015)))
    d.polygon(s.irregular(x,y-h*.88,h*.088,h*.088),'#ac6645')


def cottage(d,x,y,h,roof):
    for c,pts in [('#fff1cc',[(-.69,.10),(-.69,-.64),(-.29,-1.01),(.62,-.6),(.62,.13)]),
                  ('#d4ae83',[(.11,-.6),(.62,-.6),(.62,.1),(.11,.1)]),
                  (roof,[(-.76,-.58),(-.32,-1.13),(.41,-1.05),(.79,-.57),(.08,-.57),(-.32,-.94)]),
                  ('#906852',[(-.43,.1),(-.42,-.37),(-.21,-.38),(-.18,.1)])]:
        d.polygon([(x+a*h,y+b*h) for a,b in pts],c)


def stand(im,x,ground,h):
    d=ImageDraw.Draw(im)
    for i in range(r.randint(2,4)):
        a=x+i*h*.36
        b=ground(a)+5
        j=h*r.uniform(.7,1.26)
        d.polygon([(a-2,b),(a+j*.24,b-j*.71),(a+2,b)],'#967d64')
        d.polygon(s.irregular(a+j*.2,b-j*.55,j*.212,j*.52,.092,36,.39),'#55928a')
        d.polygon(s.irregular(a+j*.16,b-j*.68,j*.156,j*.36,.1,36,.39),'#7da482')

def fields():
    im=s.canvas(6401,720,212)
    for i,color in enumerate(['#94b891','#a8c575','#d8c576','#8bab74']):
        def top(x):
            q=x+7*i
            return (-2.58-.86*i+.83*sin(q*.31)+.57*sin(.14*q+1.75*i)+.4*cos(q*.52)
                    +1.48*exp(-((x-60)/15)**2)+1.16*exp(-((x-12)/11)**2))
        # Place buildings behind each crest so all feet are occluded by the same cut edge.
        if i==0:
            for x,h,a in [(-33,83,-.47),(21,101,.55),(52,88,.94),(58,55,.43),(91,80,-.33)]:
                mill(im,(x+50)*40,(5-top(x))*40,h,a)
            for x,n in [(-31,3),(-9,2),(18,4),(40,3),(54,2),(74,2),(92,3)]:
                for j in range(n):
                    u=x+j*.96
                    cottage(ImageDraw.Draw(im),(u+50)*40,(5-top(u))*40, r.uniform(19,32),
                            r.choice(['#c57d5a','#869ba6','#b97957']))
        for x in ([-38,-28,-15,-2,6,14,25,33,44,49,63,78,85,98] if i==0 else
                  [-24,-18,-12,3,16,32,41,58,68,81,99] if i==1 else []):
            stand(im,(x+50)*40,lambda u:(5-top(u/40-50))*40,r.uniform(32,56))
        ys=s.ridge(im,top,40,-50,5,color,2,39,.65)
        d=ImageDraw.Draw(im)
        for xc in range(32,6310,427):
            j=xc+r.randint(-16,80)
            w=r.randrange(117,261)
            d.polygon([(x,ys[x]+2) for x in range(j,j+w)]+[(j+w+200,ys[j]+130),(j+w,ys[j]+104)],tint(color,10))
            for t in range(4):
                a=j+w+10+t*16
                d.polygon([(a,ys[a]+4),(a+8,ys[a]+3),(a+148,ys[a]+99)],tint(color,15))
        if i==1:
            for x in [-36,-7,23,56,88]:
                j=int((x+50)*40)
                path=[(j+sin(t*6)*t*163,ys[j]+2+t*163) for t in np.linspace(0,1,90)]
                d.polygon(path+[(a+6+k*.45,b) for k,(a,b) in enumerate(path)][::-1],'#f9e1a7')
        for _ in range(1400):
            x=r.randrange(6400)
            y=ys[x]+r.randrange(5,34)
            d.line((x,y,x+r.randint(1,6),y-1),tint(color,r.choice([22,-12,34])),2)
    print_sheet(im,'Harvest',.73,True)


def banks():
    im=s.canvas(7297,608,252)
    for i,c in enumerate(['#89ad6b','#6e9a78','#648e79']):
        def top(x):
            return -4.7-i*1.41+.96*cos(.32*x+2*i)+.74*sin(.51*x+2.84*i)+1.36*exp(-((x-78)/44)**2)
        if i==0:
            for x in [-39,-31,-16,-5,18,37,41,56,64,89,104,121,135,148,164]:
                stand(im,(x+50)*32,lambda u:(3-top(u/32-50))*32,r.uniform(38,69))
        ys=s.ridge(im,top,32,-50,3,c,2,60,.88)
        d=ImageDraw.Draw(im)
        for _ in range(3600):
            x=r.randint(1,7294)
            y=ys[x]+r.uniform(0,54)
            a=r.uniform(-.87,-.42)
            leaf(d,x,y,a,r.uniform(6,20),r.uniform(2,6),tint(c,r.randint(-12,27)),8)
            if r.random()<.25:
                d.ellipse((x,y,x+4,y+3),r.choice(['#ede08a','#f9ecb3']))
    print_sheet(im,'LongGrass',.79,True)


def page_landscape(im):
    d=ImageDraw.Draw(im)
    for y in range(im.height):
        d.line((0,y,900,y),s.mix('#80bdd8','#fff3c9',min(y/710,1)))
    for x,y,w in [(117,409,215),(463,385,287),(618,498,230),(143,576,160)]:
        breeze(d,x,y,w,48,'#fff9dc')
    for x,y,w,h in [(508,290,104,14),(545,267,44,34),(601,283,66,24),(678,297,94,9)]:
        d.polygon(s.irregular(x,y,w,h,.046),'#fff7dc')
    for i,c in enumerate(['#91b7b7','#83ada1','#a2be73','#f1ca70','#8dad57']):
        def y(x):
            summit=110*exp(-((x-661)/120)**2) if i==0 else 0
            return 596+64*i+62*sin(x*.008+1.7*i)+18*sin(x*.018+.4*i)-summit
        if i==0:
            mill(im,661,y(661),94,.53)
            stand(im,546,y,38)
        if i==1:
            stand(im,179,y,69)
        pts=[(x,y(x)+r.uniform(-1,1)) for x in range(900)]
        d.polygon(pts+[(900,1100),(0,1100)],c)
        d.line(pts,tint(c,32),4)
        for _ in range(130):
            x=r.randrange(900)
            b=y(x)+r.randint(5,38)
            d.line((x,b,x+10,b-4),tint(c,18),3)
    d.polygon([(0,882),(240,891),(396,894),(710,884),(900,862),(900,1100),(0,1100)],'#fdefc6')


if __name__=='__main__':
    r.seed(3272)
    print_sheet(page.illustrated_leaf(page_landscape),'WindLeaf',.91)
    sky()
    distance()
    fields()
    banks()
