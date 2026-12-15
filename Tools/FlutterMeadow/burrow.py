"""Rabbit Burrow의 종이 지층, 뿌리, 채광창. 프로젝트 루트에서 python -B Tools/FlutterMeadow/burrow.py"""
from pathlib import Path
from random import Random
from math import sin, cos, pi, ceil
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import meadow as paper

OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else Path('Assets/_WingIt/Art/Environment/RabbitBurrow')
OUT.mkdir(exist_ok=True, parents=True)
# 첫 열, 끝 열(미포함), 표면 높이. 한 칸은 0.75 유닛.
GROUND = [
    (-7, 15, 7),
    (15, 26, 9),
    (26, 55, 7),
    (55, 65, 5),
    (65, 74, 7),
    (74, 78, 9),
    (78, 110, 5),
    (110, 126, 7),
    (126, 141, 9),
    (148, 164, 8),
    (164, 177, 12),
    (177, 189, 14),
    (197, 209, 12),
    (209, 234, 8),
    (234, 245, 6),
    (245, 257, 8),
    (265, 289, 9),
    (289, 299, 11),
    (299, 319, 7),
    (319, 332, 11),
    (339, 348, 10),
    (354, 382, 9),
    (382, 391, 11),
    (391, 403, 13),
    (403, 446, 6),
    (446, 461, 8),
    (461, 481, 10),
    (481, 493, 14),
    (501, 514, 13),
    (514, 524, 11),
    (524, 549, 8),
    (549, 564, 10),
    (571, 583, 12),
    (583, 608, 9),
    (608, 620, 8),
    (620, 643, 5),
    (643, 656, 7),
    (656, 669, 11),
    (669, 682, 13),
    (690, 715, 12),
    (715, 728, 14),
    (728, 762, 16)
]
BRIDGES = [(82, 91, 11), (93, 106, 13), (215, 230, 14), (304, 311, 13), (407, 418, 14), (426, 435, 15), (437, 444, 13), (529, 544, 13), (623, 636, 10)]
WELLS = [9, 39, 94, 151, 183, 247, 276, 328, 368, 425, 477, 516, 580, 630, 684, 739]
TAU = pi*2
rng = Random(1105)
tint = paper.tint
green = ['#4c7852','#678e44','#84a342','#acc246','#dcc95d']
plum = ['#563849','#74434b','#9b574a','#b06a49','#dc9359']


def oval(d,x,y,w,h,c):
    d.ellipse((x-w,y-h,x+w,y+h),fill=c)


def patch(d,x,y,w,h,c,seed=1):
    d.polygon([(x+cos(t)*w*(1+.044*sin(7*t+seed)),y+sin(t)*h*(1+.06*cos(5*t-seed))) for t in np.arange(0,TAU,.096)],c)


def ribbons(d,path,width,colors):
    # 뿌리의 굴곡과 끝으로 갈수록 좁아지는 폭을 따라 종이 띠를 겹친다.
    a=np.array(path); norm=np.gradient(a,axis=0)
    side=np.column_stack((-norm[:,1],norm[:,0]))
    side*=np.array(width)[:,None]/np.maximum(.0001,np.linalg.norm(side,axis=1))[:,None]
    for lo,hi,c in colors:
        d.polygon(list(map(tuple,np.concatenate((a+lo*side,(a+hi*side)[::-1])))),c)


def root(d,x,y,u,v,r,c,seed):
    t=np.linspace(0,1,85)
    a=x+u*t+r*(1.5*np.sin(t*5+seed)+.35*np.sin(t*15))*np.sin(t*pi)
    b=y+v*t+u*.16*np.sin(t*7+seed)*np.sin(t*pi)
    p=np.column_stack((a,b))
    ribbons(d,p,r*(1-t)**.8*(1+.1*np.sin(t*22)),[(-1,1,tint(c,-16)),(-.73,1,c),(.52,.86,tint(c,10)),(-.25,-.18,tint(c,-12))])


def tuft(d,x,y,r,pal=green):
    for j in range(5):
        paper.leaf(d,x,y,-2.88+j*.63+rng.uniform(-.26,.26),r*rng.uniform(.62,1.3),r*.45,rng.choice(pal),16)


def cap(d,x,y,r,c):
    stem=[(x-r*.18,y),(x-r*.07,y-r*.97),(x+r*.075,y-r*.97),(x+r*.21,y)]
    d.polygon(stem,'#c69465')
    d.polygon(stem[1:]+[(x,y)],'#ffe5aa')
    oval(d,x,y-r*.79,r*.68,r*.17,tint(c,-45))
    d.polygon([(x+r*.71*cos(t),y-r*(.78+.54*sin(t)**.7)) for t in np.linspace(0,pi,31)],c)
    d.arc((x-r*.69,y-r*1.33,x+r*.7,y-r*.19),186,318,tint(c,30),max(1,int(.055*r)))
    for u,v,w in [(-.24,1.12,.09),(.19,1.17,.06),(.39,.99,.09),(-.51,.94,.05)]:
        oval(d,x+u*r,y-r*v,w*r,.72*w*r,'#ffedb6')


def cog(d,x,y,r,c,bg):
    n=12 if r>40 else 9
    for off,col in [(3,tint(c,-30)),(0,c)]:
        d.polygon([(x+r*s*cos((i+t)*TAU/n),y+off+r*s*sin((i+t)*TAU/n)) for i in range(n)
                   for t,s in [(0,.82),(.07,1),(.42,1),(.5,.82)]],col)
    oval(d,x,y,r*.68,r*.68,tint(c,13))
    oval(d,x,y,r*.62,r*.62,bg)
    for t in np.arange(0,TAU,.4*pi):
        d.line((x,y,x+cos(t)*r*.68,y+sin(t)*r*.68),c,max(2,int(.14*r)))
    for k,p in [(.29,tint(c,-20)),(.25,c),(.12,bg)]:
        oval(d,x,y,r*k,r*k,p)


def toykey(d,x,y,r,angle,c):
    def pt(a,b):
        return x+r*(a*cos(angle)-b*sin(angle)),y+r*(a*sin(angle)+b*cos(angle))
    for a in [-.38,.38]:
        u,v=pt(a,-1.39)
        d.ellipse((u-r*.5,v-r*.5,u+r*.5,v+r*.5),outline=tint(c,-32),width=int(.25*r))
        d.ellipse((u-r*.5,v-r*.54,u+r*.5,v+r*.46),outline=c,width=int(.21*r))
    d.line((pt(0,0),pt(0,-1.2)),tint(c,-22),max(2,int(.31*r)))
    d.line((pt(-.05,0),pt(-.05,-1.18)),c,max(2,int(.15*r)))


def lawn(im,x,y,r,j):
    d=ImageDraw.Draw(im)
    if j%5==2:
        toykey(d,x,y,r*.61,-.66,'#d29547')
    elif j%3:
        cap(d,x,y,r,rng.choice(['#e47a49','#d25c42','#d48d3a']))
        cap(d,x+r*.59,y+1,r*.69,'#e79a46')
    else:
        for k in range(3):
            u=x+r*(k-1)*.38; v=y-r*rng.uniform(.5,1.2)
            d.line((u,v,x,y),'#84a147',2)
            paper.flower(d,u,v,.23*r,k,True)
    tuft(d,x-r*.45,y+1,r*.47)
    tuft(d,x+r*.54,y+1,r*.55)


def pieces(im,base,size,seed):
    # 선형 필터링 경계에 빈틈이 없게 이웃 그림과 4픽셀씩 겹친다.
    for i,x in enumerate(range(0,im.width,size)):
        crop=im.crop((x,0,min(im.width,x+size+4),im.height))
        crop=crop.crop((0,-(-crop.height%4),crop.width+(-crop.width%4),crop.height))
        paper.paper(crop,seed+i).save(OUT/f'{base}_{i:02}.png',compress_level=3)


def soil():
    unit=54
    islands=[]
    for a,b,h in GROUND:
        if not islands or islands[-1][-1][1]!=a:
            islands.append([])
        islands[-1].append((a,b,h))
    for i,runs in enumerate(islands+[[s] for s in BRIDGES]):
        bridge=i>=len(islands)
        x0=runs[0][0]
        width=(runs[-1][1]-x0)*unit
        height=(2 if bridge else max(q[2] for q in runs))*unit
        # 바깥으로 뻗는 풀잎을 위해 좌우에 한 칸씩 여유를 둔다.
        depth=0 if bridge else 216
        im=Image.new('RGBA',(width+108,height+depth+144))
        d=ImageDraw.Draw(im)
        floor=height+108+depth
        offsets=[]
        for a,b,h in runs:
            y=floor-depth-unit*(2 if bridge else h)
            offsets.extend([y]*((b-a)*unit))
        xx=np.arange(width); base=np.array(offsets)
        # 턱 아래에서도 지층이 부드럽게 이어지도록 평균 높이를 따른다.
        guide=np.convolve(np.pad(base,160,mode='edge'),np.ones(321)/321,'valid')
        for j,c in enumerate(['#603543','#803e40','#9c4e3f','#af5940','#c87147','#db8a53','#edab67'][::-1]):
            wave=14*np.sin(xx/112+j)+7*np.cos(xx/51-j)+np.array(paper.noise1(rng,width,13,1.8))
            edge=np.maximum(base+42,guide+j*66+wave) if j else base
            if bridge: edge=base+j*20+wave*.35*(j>0)
            if bridge:c=['#dd9a53','#bb6735','#a95936','#955038','#773b35','#663336','#4a2930'][j]
            line=[(54+int(x),min(floor-1,int(edge[x]))) for x in xx]
            d.polygon([(54,floor-1)]+line+[(width+53,floor-1)],c)
            if j:
                d.line(line,tint(c,-15),2)
                if bridge:d.line([(x,y+3) for x,y in line if y<floor-4],tint(c,7),1)
        for _ in range(width*height//1050):
            x=rng.randrange(width)
            if floor-base[x]<53: continue
            y=rng.randrange(base[x]+40,floor-5)
            col=im.getpixel((x+54,y))[:3]
            sz=rng.uniform(1,5)
            if min(base[max(0,x-5):x+6])!=max(base[max(0,x-5):x+6]):continue
            patch(d,x+54,y,sz,sz*.6,tint(col,rng.choice([-19,-11,8,23,28])))
        for j,(a,b,h) in enumerate(runs):
            x=54+(a-x0)*unit; e=54+(b-x0)*unit
            y=offsets[x-54]
            for wall,side,nextj in [(x,1,j-1),(e-1,-1,j+1)]:
                other=floor if nextj<0 or nextj>=len(runs) else offsets[unit*(runs[nextj][0]-x0)]
                if other<=y:continue
                for n in range(4):
                    u=wall+n*side
                    d.line((u,y,u,other-1),tint(im.getpixel((u,min(other-1,y+22)))[:3],-68+n*4))
                for k in range(2):
                    root(d,wall+side*(7+17*k),y+12,side*12,min(other-y,139)-10,7-k*2,'#985033',k)
                if other-y>96:
                    for v in range(y+21,min(y+123,other-12),14):
                        paper.leaf(d,wall,v,rng.uniform(.37,2.72),rng.uniform(13,28),15,rng.choice(green[:3]))
            for q,c in enumerate(['#814134','#4f5334','#728235','#98ad43','#c3ce59','#f3df85']):
                if bridge and q<3:c=['#7e4432','#974f2f','#ac7034'][q]
                ls=[(u,y+int([40,34,28,20,12,4][q]+(sin(u*.089+q)+cos(u*.17-q))*(5-q)*.64+rng.uniform(-1,1))) for u in range(x,e)]
                d.polygon([(x,y)]+ls+[(e-1,y)],c)
                d.line(ls,tint(c,-15),1)
            d.line((x,y,e-1,y),'#fff5bb',2)
            for u in range(x+8,e-9,13):
                if rng.random()<.52:
                    paper.leaf(d,u,y+17,rng.uniform(.27,2.7),rng.uniform(10,26),12,rng.choice(green[1:4]))
            for u in [x+11,e-13]:
                tuft(d,u,y+1,rng.uniform(13,29))
        pieces(im,f'Bank{i:02}',1944,700+i*10)

# 하나의 연속 좌표계에서 그린 다음 스프라이트로 자른다.
def ridge(d,xs,ys,bottom,c):
    edge=list(zip(xs,ys))
    d.polygon([(xs[0],bottom)]+edge+[(xs[-1],bottom)],c)
    if isinstance(c,str):d.line(edge,tint(c,12),2)


def room(d,x,y,r,family,gear):
    deep,wood,light,amber=family
    if gear:
        cog(d,x-r*1.02,y-.88*r,.85*r,wood,deep)
        cog(d,x-.01*r,y-1.23*r,.62*r,light,deep)
    else:
        for s in [-1,1]:
            paper.leaf(d,x+s*.29*r,y-.65*r,-1.57+.4*s,1.54*r,.64*r,wood)
            paper.leaf(d,x+s*.32*r,y-.73*r,-1.57+.4*s,1.15*r,.33*r,light)
    for k,c in [(1.18,deep),(1.07,wood),(.96,light),(.88,deep),(.77,amber)]:
        oval(d,x,y,k*r,k*r,c)
    d.line((x-r*.83,y,x+r*.83,y),wood,max(2,int(r*.12)))
    d.line((x,y-r*.83,x,y+r*.83),wood,max(2,int(r*.12)))
    for i in [-1,1]:
        patch(d,x+i*1.16*r,y+.28*r,.33*r,.81*r,wood)
        d.line((x+i*1.16*r,y-.36*r,x+i*1.16*r,y+.96*r),deep,2)
        oval(d,x+i*r,y+.4*r,r*.08,r*.08,amber)


def atmosphere():
    rng.seed(151)
    w,h=4608,768
    xx=np.arange(w); y=np.arange(h)[:,None]
    # 초원 입구에서 꿀빛과 보랏빛 방을 거쳐 출구로 이어진다.
    im=Image.new('RGBA',(w,h))
    stops=[0,795,1150,1820,2230,2580,3220,3810,4090,w]
    sky=['#8bc0c6','#b4c8ae','#c98970','#9c6470','#a57a69','#dcb475','#9e737d','#794c64','#d7936d','#eed295']
    rgb=np.array([paper.rgb(c) for c in sky])
    a=np.column_stack([np.interp(xx,stops,u) for u in rgb.T])
    glow=np.clip((y-64)/400,0,1)*.25
    for c in [38,154,270,372,481,580,684,745]:
        glow=glow+np.exp(-((xx-800-c*3.84+(y-390)*.28)/117)**2)*.24
    col=a[None,:,:]*(1-glow[:,:,None])+glow[:,:,None]*np.array([255,238,178])
    im.paste(Image.fromarray(np.uint8(col)),(0,0));d=ImageDraw.Draw(im)
    for j in range(3):
        wave=450+j*69+34*np.sin(xx/106+j*2)+41*np.cos(xx/167+j)+paper.noise1(rng,w,29,5)
        ridge(d,xx,wave,h,['#b2b691','#94aa85','#789880'][j])
    # 멀리 보이는 굴의 단면.
    for j,c in enumerate(['#be8c75','#ad786c','#905969']):
        start=925+j*60
        wave=395+j*65+39*np.sin(xx/88-j)+30*np.cos(xx/124+j)+paper.noise1(rng,w,34,4)
        wave+=np.maximum(0,start+144-xx)*1.57
        ridge(d,xx,wave,h,c)
        for x in range(start+80,w,132):
            if rng.random()<.53: continue
            u=wave[x]
            for z in range(3):
                patch(d,x+55*z,u,55,50+rng.random()*47,c)
            if j==0 and rng.random()>.43:
                room(d,x+36,u-53,rng.uniform(20,34),['#996864','#c18c63','#e0ab74','#ffe798'],x>2250)
        roof=322-j*78+57*np.cos(xx/137+j)+72*np.sin(xx/86+.6*j)+paper.noise1(rng,w,38,4)
        roof-=np.maximum(0,1190-xx)*1.56
        ridge(d,xx,roof,0,['#c18c72','#b37d69','#99676a'][j])
    for x in range(1220,w,250):
        if x//250%5 in [2,3]:continue
        for u in np.arange(0,1,.067):
            oval(d,x+u*250,314+75*sin(u*pi)+sin(x)*54,2.3,3.4,'#ffe69b')
    colour_air(im,3.84)
    pieces(im,'Vista0',1920,834)


def galleries():
    rng.seed(152)
    w,h=9856,800
    im=Image.new('RGBA',(w,h));d=ImageDraw.Draw(im)
    x=np.arange(w)
    # 채광창 주변의 굴곡진 천장.
    slope=np.clip((x-940)/350,0,1)
    for i,c in enumerate(['#a17366','#925e59','#784550']):
        edge=(194+58*np.cos(x/156+i*.3)+76*np.sin(x/270)+63*np.sin(x/80+i*.27))*slope-52*i
        for u in WELLS:
            edge-=185*np.exp(-((x-800-u*10.56)/87)**2)
        edge+=paper.noise1(rng,w,19,5)
        ridge(d,x,edge,0,c)
    for i,(c,c2) in enumerate([('#ac7865','#819675'),('#925c5a','#58765b')]):
        floor=516+83*i+43*np.sin(x/190+i)+47*np.cos(x/87-i)+paper.noise1(rng,w,29,6)
        ridge(d,x,floor,h,c)
        for n in range(-10,w,49):
            u=floor[n]
            if n<1180:patch(d,n,u,94,104,c2)
            else: patch(d,n,u+8,rng.uniform(50,88),rng.uniform(24,82),c)
    for j,u in enumerate([142,513,890,1203,1520,1980,2540,2940,3550,3910,4360,4990,5290,5840,6170,6560,7140,7580,8160,8560,9180,9800]):
        z=rng.uniform(50,110); sign=(-1)**j
        color='#76554b' if u<1500 else rng.choice(['#824e48','#824e50','#704052'])
        root(d,u,0,sign*z*2,719,z,color,j+.7)
        root(d,u+18,30,-sign*z*3,440,z*.58,color,j)
        for k in range(4):
            root(d,u+rng.uniform(-100,100),30,sign*rng.uniform(-139,135),rng.uniform(221,362),
                 rng.uniform(7,17),color,k)
        if u<1450:
            for k in range(15):
                patch(d,u+rng.uniform(-198,198),rng.uniform(74,175),99,85,rng.choice(['#8fa366','#6c935c','#a2b465']))
        if u>3500 and j%2:
            for k in range(2):
                cog(d,u+sign*(143+127*k),210-65*k,110-45*k,'#aa7454','#8b5450')
        for k in range(5):
            tuft(d,u+rng.uniform(-115,118),floor[u]-25,rng.uniform(55,110),['#895250','#945d50','#985451'] if u>1400 else green[:2])
    for j,u in enumerate([1330,2140,2655,3370,3780,4440,4900,5470,6000,6770,7350,7800,8330,8800]):
        v=445+47*sin(j*2.7)
        for k,c in enumerate(['#774755','#935a4c','#ab6750']):
            patch(d,u,v+175+8*k,241-k*19,250-12*k,c)
        if j in [1,3,5,7,9,11,13]:
            if j in [1,5,11]:
                for n in range(3):
                    cap(d,u-84+75*n,v+54,[126,158,84][n],'#be7257')
            elif j in [3,7]:
                toykey(d,u,v+54,82,.54,'#df9750')
                cog(d,u-76,v+18,68,'#bb774f','#774852')
            else:
                cog(d,u,v,106,'#c68858','#7b4e56')
                for t in np.arange(0,TAU,pi/6):
                    oval(d,u+50*cos(t),v+50*sin(t),4,5,'#ffdf8d')
                d.line([(u-16,v-33),(u,v),(u+48,v-26)],'#ffe1a0',6)
        else:
            room(d,u,v-42,55,['#75464a','#ae704e','#dc9e60','#ffe6a2'],u>4700 and j%2==0)
        for k in range(7):
            tuft(d,u+rng.uniform(-209,209),v+81,rng.uniform(54,91),['#98564d','#ad6646','#755552'])
    # 햇살은 중경과 함께 움직인다.
    haze=Image.new('RGBA',(w,h));draw=ImageDraw.Draw(haze)
    for j in WELLS:
        u=800+10.56*j
        for i in range(5):
            x0=u+rng.uniform(-62,92)
            width=rng.uniform(11,66)
            draw.polygon([(x0,0),(x0+width,0),(x0+width*1.6-190,728),(x0-230,728)],(255,232,161,rng.randrange(13,48)))
    im.alpha_composite(haze.filter(ImageFilter.GaussianBlur(7)))
    for k in range(1600):
        u=rng.uniform(40,w); v=rng.uniform(141,550)
        if k%3==0:oval(d,u,v,1,1,'#ffdb92')
    colour_air(im,10.56)
    pieces(im,'Vista1',1920,852)

def story_page():
    import story_page as book

    def painting(im):
        d=ImageDraw.Draw(im)
        for y in range(1100):
            d.line((0,y,900,y),book.s.mix('#9c848e','#ffe7a1',min(y/620,1)))
        oval(d,459,451,249,241,'#fff2c6')
        xx=np.arange(900)
        for i,color in enumerate(['#efc895','#d69a74','#aa705a']):
            u=534+85*i+44*np.sin(xx/73+i*.8)+paper.noise1(rng,900,14,3)
            ridge(d,xx,u,1100,color)
        for i,side in enumerate([-1,1]):
            root(d,446+side*118,0,side*239,795,102,'#95604f',i)
            root(d,446+side*115,0,side*226,389,69,'#805147',3)
            cog(d,446+side*264,325+i*23,83,'#dea25a','#b37a5c')
            room(d,446+side*242,614,53,['#89594c','#b96b49','#efad55','#ffeb9f'],False)
        for j,color in enumerate(['#b7a948','#898e43','#596c43']):
            u=798+39*j+27*np.sin(xx/129+j*2)+paper.noise1(rng,900,13,3)
            ridge(d,xx,u,1100,color)
        for u in [129,193,709,746]:
            cap(d,u,838,81 if u%2 else 52,'#de6943')
            tuft(d,u,851,56)
        for i in range(74):
            u=rng.randrange(76,822);v=rng.randrange(228,819)
            oval(d,u,v,3,4,'#ffed9d')
    rng.seed(155)
    book.rng.seed(3272)
    paper.paper(book.illustrated_leaf(painting),972).save(OUT/'Keyhole.png')


def colour_air(im,factor):
    # 격자당 시차 이동 픽셀을 이용해 두 배경의 색 변화를 같은 구역에 맞춘다.
    x=(np.arange(im.width)-800)/factor
    for centre,radius,colours,amount in [
        (157,47,['#72546b','#a18383','#fae2a7'],.46),
        (220,42,['#543d52','#a7654d','#ffdda1'],.27),
        (366,46,['#355a59','#88a379','#ffeea8'],.78),
        (490,60,['#49304d','#96627d','#fed997'],.64),
        (614,54,['#493455','#885875','#ffd080'],.67),
        (740,30,['#5d3b42','#c7804b','#ffeab0'],.62)]:
        f=np.exp(-((x-centre)/radius)**2)*amount
        start,end=np.where(f>.012)[0][[0,-1]]
        part=np.array(im.crop((start,0,end,im.height)))
        value=part[:,:,:3].astype('f')
        luma=value@np.array([.31,.55,.14],dtype='f')
        t=f[None,start:end]
        colours=np.array([paper.rgb(c) for c in colours])
        for i in range(3):
            part[:,:,i]=np.clip(value[:,:,i]*(1-t)+t*np.interp(luma,[66,137,225],colours[:,i]),0,255)
        im.paste(Image.fromarray(part),(start,0))


def borders():
    rng.seed(153)
    # 지표 아래를 가리는 접힌 잎사귀.
    w,h=14976,464
    im=Image.new('RGBA',(w,h));d=ImageDraw.Draw(im)
    x=np.arange(w)
    for j in range(3):
        edge=181+39*j+36*np.sin(x/195+j*.7)+28*np.sin(x/88-j)+paper.noise1(rng,w,13,6)
        color=['#834956','#693f50','#513047'][j]
        ridge(d,x,edge,h,color)
        for u in range(0,w,37):
            y=edge[u]
            patch(d,u,y,47,rng.uniform(24,52),color,u)
            if rng.random()<.39:
                pal=['#805755','#855250','#985a4c'] if j==0 else ['#6e4951','#643d50','#70404c']
                if u<1720 or 6540<u<7680 or u>13510:pal=['#4e614d','#506a52','#6d824e']
                tuft(d,u,y,rng.uniform(33,84),pal)
    pieces(im,'Vista2',1920,877)
    # 화면 위쪽 가장자리의 뿌리와 잎.
    im=Image.new('RGBA',(20480,160));d=ImageDraw.Draw(im)
    x=np.arange(im.width)
    for i,col in enumerate(['#743d40','#633337','#512e3b']):
        y=85+22*np.sin(x/207)+14*np.cos(x/76)+paper.noise1(rng,len(x),14,3)-13*i
        for u in WELLS:
            y-=155*np.exp(-((x-800-u*25.68)/159)**2)
        y-=np.maximum(0,1740-x)
        ridge(d,x,y,0,col)
        if i:continue
        for u in range(92,len(x),137):
            if y[u]<44:continue
            root(d,u,12,rng.uniform(-91,91),rng.uniform(95,145),rng.uniform(8,20),'#713e38',u)
            for n in range(8):
                v=u+rng.randint(-30,30)
                paper.leaf(d,v,y[v]-9,rng.uniform(.12,2.99),rng.uniform(17,43),19,rng.choice(['#5c5432','#816234','#928336']))
    pieces(im,'Vista3',1920,921)
    for j in range(12):
        im=Image.new('RGBA',(224,160));d=ImageDraw.Draw(im)
        r=53+j%4*9
        if j in [1,4,8]:
            cog(d,126,157,56,'#be7c39','#805248')
            tuft(d,75,158,47)
        if j in [0,3,9]:
            root(d,10,217,160,-65,41,'#8f4d35',j)
            for u in range(3):
                tuft(d,51+u*36,145,41)
        lawn(im,104,158,r,j)
        paper.paper(im,211+j).save(OUT/f'Sprig{j:02}.png')


def lamps():
    w,h=4096,320
    x=np.linspace(-62,555,w,dtype='f')[None,:]
    y=np.linspace(19,-17,h,dtype='f')[:,None]
    bell=lambda v:np.exp(-v*v)
    light=sum(bell((x+31.871-u*.75-.31*(y-1))/5.4) for u in WELLS)
    soil=np.full_like(x,-17)
    shade=np.zeros((h,w),dtype='f')
    for a,b,k in GROUND:
        soil[(x>=a*.75-31.871)&(x<b*.75-31.871)]=k*.75-9.95
    for a,b,k in BRIDGES:
        shade+=.29*bell((x+31.871-(a+b)*.375)/((b-a)*.43))*bell((y-k*.75+12.7)/2)
    depth=soil-y
    shade+=np.clip(depth*.095,0,.25)+.12*bell((depth-.44)/.25)
    for a,b,k in GROUND:
        for wall,sign in [(a,-1),(b,1)]:
            if any((stop==a if sign<0 else start==b) and z>k for start,stop,z in GROUND):
                shade+=.22*bell((x-(wall*.75-31.871)+sign*.16)/.31)*bell((depth-.21)/1.23)
    for c in [368,738]:
        shade+=.57*bell((x-(.75*c-31.871))/.54)*bell((depth-.025)/.17)
    sun=.59+.22*light+.037*np.sin(x*1.31-.5*y)
    grain=np.random.default_rng(158).normal(0,1,(80,620)).astype('f')
    dapple=(.09+np.array(Image.fromarray(grain).resize((w,h)))*.056)*(.4+light*.5)
    pixels=np.stack((sun,shade,dapple),axis=-1)
    Image.fromarray(np.uint8(pixels.clip(0,1)*255)).save(OUT/'HoneyLight.png')


if __name__=='__main__':
    soil()
    atmosphere()
    galleries()
    borders()
    lamps()
    story_page()
