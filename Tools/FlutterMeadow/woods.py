"""Whispering Woods 전용 파노라마와 지표면. 루트에서 python -B Tools/FlutterMeadow/woods.py 실행.

Firefly와 LogDance는 별도 삽화다. 이 도구는 생성한 PNG만 갱신한다.
타일 위치나 시차 배율을 바꾸면 Temp의 배치표와 씬도 맞춰야 한다.
"""
from pathlib import Path
import sys
from math import sin, cos, pi
import numpy as np
from PIL import Image, ImageDraw
import meadow as m

tasks = sys.argv[1:]
del sys.argv[1:]
import scenery as s
import story_page as page

OUT = Path('Assets/_WingIt/Art/Environment/WhisperingWoods')
OUT.mkdir(exist_ok=True, parents=True)
Path('Temp').mkdir(exist_ok=True)
# Columns from the start, exclusive end, top in 0.75-unit cells above the common base.
RUNS = [
    (-7, 13, 7),
    (13, 33, 8),
    (33, 43, 10),
    (43, 56, 14),
    (63, 79, 12),
    (79, 89, 10),
    (89, 106, 11),
    (106, 118, 13),
    (118, 145, 8),
    (145, 153, 10),
    (153, 174, 12),
    (174, 187, 16),
    (195, 208, 15),
    (208, 216, 13),
    (216, 229, 11),
    (229, 240, 9),
    (245, 262, 11),
    (262, 270, 12),
    (270, 288, 13),
    (288, 299, 11),
    (299, 315, 15),
    (315, 351, 10),
    (351, 360, 12),
    (360, 374, 14),
    (381, 394, 13),
    (394, 412, 11),
    (412, 420, 13),
    (420, 431, 15),
    (431, 442, 13),
    (451, 465, 14),
    (465, 487, 11),
    (487, 499, 13),
    (499, 511, 15),
    (519, 543, 14),
    (543, 551, 15),
    (551, 579, 16)
]


def panel_png(image, name):
    # Align BC blocks at the transparent top and right, preserving the lower-left origin.
    w,h=image.size
    image.crop((0,-(-h%4),w+(-w%4),h)).save(OUT/(name+'.png'),compress_level=4)


def terrain():
    m.SOD[:] = ['#284d36','#46753d','#739a42','#a7c34e','#e5e47b']
    m.EARTH[:] = ['#d28850','#b46c43','#99513a','#803f30','#653431','#502933']
    islands = []
    for a, b, h in RUNS:
        if not islands or islands[-1][-1][1] != a:
            islands.append([])
        islands[-1].append((a, b, h))
    manifest = []
    for index, island in enumerate(islands):
        a = island[0][0]
        runs = [(b-u, h) for u, b, h in island]
        ground = m.render(runs, 136 + index)
        # 동일한 원화에서 잘라 경계 양쪽에 각각 한 픽셀을 남긴다.
        width = island[-1][1] - a
        cuts = [0] + [m.PAD + x*m.CELL for x in range(16, width-4, 16)] + [ground.width]
        for j, (l, r) in enumerate(zip(cuts, cuts[1:])):
            x = max(0, l-1)
            im = ground.crop((x, 0, min(ground.width,r+1), ground.height))
            im = im.crop((0, max(0, im.getbbox()[1]-3), im.width, im.height))
            name = f'Sod{index+1}_{j+1:02d}'
            panel_png(im, name)
            manifest.append(f'{name} {(a-42)*m.CELL+x-m.PAD} {m.BASE*m.CELL-m.PAD}')
        print('terrain',index+1,flush=True)
        del ground
    Path('Temp/WoodsTerrain.txt').write_text('\n'.join(manifest),encoding='ascii')



r = s.r
U = 48
LEFT = -49
BOTTOM = -17



def crown(im,x,y,w,h,c,sharp=False):
    # Cut clouds of leaves from the same sheet, with a brighter overlap on the sun side.
    leaves=[s.irregular(x,y,w*.89,h*.85,.09)]
    for i in range(11):
        a=i*2*pi/11
        size=r.uniform(.22,.46)
        leaves.append(s.irregular(x+.74*w*cos(a),y+.68*h*sin(a),w*size,h*size,.12,21,a*.1))
    s.cut(im,leaves,c,2 if sharp else 1,64 if sharp else 27,16)
    if sharp:
        d=ImageDraw.Draw(im)
        for i in range(12):
            a=r.uniform(.15,3.07)
            x0,y0=x+cos(a)*w*.8,y+sin(a)*h*.69
            for j in [-.58,0,.58]:
                k=r.uniform(.22,.4)*h
                m.leaf(d,x0,y0,a+j,k,k*.62,m.tint(c,r.uniform(-19,25)),15)


def oak(im,x,y,z,wood,palette,detail=True,ground=None):
    # z is trunk radius. A twisting bole with two limbs and broad tapering buttresses.
    if ground:
        y=ground(x)+z*.48
    lean=r.uniform(-2.1,2.1)
    phase=r.uniform(0,6)
    def part(k):
        return x+z*(k*lean+.55*(sin(phase+k*10)-sin(phase))),y-z*k*18
    base=m.rgb(wood)
    def b(points,widths):
        s.branch(im,points,[z*u for u in widths],base,m.tint(base,14),m.tint(base,-15))
    b([part(k/20) for k in range(21)],[1.41,1.22,1,.95,.92,.83,.84,.77,.75,.83,.78,.65,.61,.59,.52,.47,.4,.37,.34,.3,.25])
    d=ImageDraw.Draw(im)
    for sign in [-1,1]:
        root=x+sign*z*r.uniform(2.33,3.82)
        cx,cy=part(.102)
        path=[]
        for j in range(8):
            t=j/7
            u=cx+(root-cx)*t
            h=ground(u) if ground else y
            path.append((u,h+.13*z-((ground(cx) if ground else y)-cy+.13*z)*(1-t)**2.16))
        b(path,[.66,.58,.48,.37,.27,.19,.11,.02])
        u,v=part(r.uniform(.25,.47))
        end=u+sign*z*r.uniform(3,5.6)
        b([(u,v),(u+sign*z,v-.89*z),(end-sign*z,v-2.33*z),(end,v-4*z)],[.59,.44,.23,.05])
        for k in range(3):
            crown(im,end+sign*(k-1)*1.52*z,v-(3.74+1.34*k)*z,z*r.uniform(2.05,3.32),z*1.82,
                  r.choice(palette),detail)
    if detail:
        # A small colony on one side, or a trail of ivy.
        if r.random()<.42:
            sign=r.choice([-1,1])
            for j in range(r.randrange(2,5)):
                u,v=part(.138+j*.026)
                a=u+sign*.76*z
                k=z*r.uniform(.17,.35)
                d.polygon(s.irregular(a,v,k,k*.35,.12,27,.17*sign),m.tint(base,-25))
                d.polygon(s.irregular(a,v-k*.14,k,k*.28,.12,27,.15*sign),'#c5a063')
        else:
            for j in range(9):
                u,v=part(.13+j*.012)
                a=u+.59*cos(j*.56)*z
                m.leaf(d,a,v,r.uniform(.6,2.68),r.uniform(.24,.59)*z,z*.23,r.choice(palette),17)
        for k in range(14):
            u,v=part(r.uniform(.12,.47))
            a=r.uniform(-.62,.62)*z
            d.polygon(s.irregular(u+a,v,z*.026,z*r.uniform(.09,.57),.12,12),m.tint(base,-15))


def fern(d,x,y,k,colors):
    for i in range(6):
        a=-2.61+i*.42+r.uniform(-.18,.18)
        h=k*r.uniform(.64,1.0)
        c=r.choice(colors)
        pts=[(x+t*h*cos(a),y+t*h*sin(a)+h*.47*t*t*abs(cos(a))) for t in [j/12 for j in range(13)]]
        d.line(pts,c,max(1,int(k*.024)))
        for j,(u,v) in enumerate(pts[3:12]):
            size=h*(.24-j*.017)
            for sign in [-1,1]:
                m.leaf(d,u,v,a+.62*cos(a)*j/10+sign*.91,size,size*.47,c,15)
        m.leaf(d,*pts[11],a+.63*cos(a),.19*h,h*.067,c)


def panorama():
    r.seed(4070)
    files=[]
    # Different world-space spans for the same camera journey. Texture grain is applied
    # to each whole plane before splitting and not restarted at panel boundaries.
    def layer(n,follow,vertical,top,grain,paint):
        w=int((46+430*(1-follow))*U)
        h=(top-BOTTOM)*U
        im=Image.new('RGBA',(w,h))
        def row(y):
            return int((top-y)*U)
        def bank(fn,c,depth=2):
            pts=[(i,row(fn(i/U))+r.uniform(-.85,.85)) for i in range(-4,w+5,3)]
            s.cut(im,[pts+[(w+4,h),(-4,h)]],c,depth,42,12)
        paint(im,ImageDraw.Draw(im),row,bank,w)
        im=Image.blend(im,m.paper(im,461+n),grain)
        for i,x in enumerate(range(0,w,1920)):
            l=max(0,x-1)
            panel=im.crop((l,0,min(w,x+1921),h))
            box=panel.getbbox()
            if not box:
                continue
            panel=panel.crop((0,max(0,box[1]-3),panel.width,h))
            name=f'Vista{n}_{i:02d}'
            panel_png(panel, name)
            files.append(f'{n} {name} {LEFT+l/U:.6f} {BOTTOM} {follow} {vertical}')
        print('layer',n,flush=True)


    def dawn(im,d,row,bank,w):
        for j in range(im.height):
            t=min(1,max(0,(j-130)/410))
            d.line((0,j,w,j),s.mix('#87c9c0','#ffefb4',t))
        for i in range(90):
            x=r.randrange(0,w)
            y=row(r.uniform(-4,6))
            d.polygon(s.irregular(x,y,46,23,.17,20),'#fff0bf')
        for i in range(53):
            x=r.randrange(0,w)
            y=row(r.uniform(-4,-2))
            c=r.choice(['#c1d9b3','#caded0','#cae2c0'])
            d.polygon(s.irregular(x,y,88,180,.11,36),c)
        bank(lambda u:-3+sin(u*.31)*1.6,'#a3c5ad')
    layer(0,.965,1,10,.66,dawn)

    def glade(im,d,row,bank,w):
        for band in range(2):
            for x in range(-50,w+90,34+band*19):
                if sin(x/128+band*.78)>.27:
                    continue
                u=x+r.randrange(-28,28)
                z=r.uniform(4,15)*(band+1)
                v=row(r.uniform(-1,3))
                c=m.tint(['#aecbb7','#8eb7aa'][band],r.randrange(-5,6))
                s.branch(im,[(u,row(-5)),(u+z*.13,v+116),(u-z,v-28),(u-z*.5,v-415)],
                         [z*1.9,z,z*.89,z*.56],c,m.tint(c,7),m.tint(c,-4))
                crown(im,u,v-124,z*3+64,77,r.choice(['#bed6a3','#c2d691','#acd1a6']))
            bank(lambda u:-3.1-band+1.34*cos(u*.31+band)+.5*sin(u*.69),['#a0c19f','#85b497'][band])
        d.rectangle((0,row(-3.32),w,im.height),'#98ccbd')
        for i in range(w//6):
            x=r.randrange(0,w)
            y=row(r.uniform(-6.54,-3.34))
            d.line((x,y,x+r.randrange(2,58),y),r.choice(['#cce1bc','#c0dbbc','#88b6a8']),r.randrange(1,4))
    layer(1,.82,.91,10,.74,glade)

    def giants(im,d,row,bank,w):
        def ground(u):
            return -6.2+sin(u*.35)+1.63*sin(u*.155)+.7*cos(u*.46)
        for x in range(49,w,178):
            u=x/U
            if sin(u*.4)>.49:
                continue
            oak(im,x,row(ground(u)) - 9,r.uniform(23,54),r.choice(['#84a59a','#91af94','#8ba79a']),
                ['#99be86','#a4c891','#98be91','#b3cd80'],False,lambda x:row(ground(x/U)))
        bank(ground,'#89b076')
        # Soft shafts of side light through breaks in the canopy.
        shafts=Image.new('RGBA',im.size)
        sun=ImageDraw.Draw(shafts)
        for i in range(w//290):
            a=r.randrange(50,w+345)
            for j in range(3):
                x=a+j*64+r.randrange(35)
                k=r.randrange(16,110)
                sun.polygon([(x,0),(x+k,0),(x-545+2*k,row(-9)),(x-555,row(-9))],
                            (255,245,190,r.randrange(18,44)))
        im.alpha_composite(shafts)
    layer(2,.65,.83,11,.77,giants)

    def rootwood(im,d,row,bank,w):
        def ground(u):
            return -5.2+.97*cos(u*.33)+.96*sin(u*.12)+.013*(u-87)
        for u in range(6,w//U,4):
            x=u*U+r.randrange(60)
            if cos(u*.39)<-.41:
                continue
            y=row(ground(x/U))
            for j in range(3):
                crown(im,x+(j-1)*74,y-13-j*26,79,81,r.choice(['#74a678','#7aa983','#659e7d']))
        for c in [-7,18,48,77,87,102,128,141,166,182,190,213,237,249,299,315,326,357,387,396,412,461,473,494,501,526,567]:
            x=(22.25+(c-6.83)*.75*.59)*U+r.uniform(-57,57)
            z=r.uniform(36,70)
            y=row(ground(x/U))-19
            oak(im,x,y,z,r.choice(['#79927b','#927966','#776c5e','#92785f']),
                ['#749a58','#84ac65','#91b356','#77a366'],True,lambda x:row(ground(x/U)))
            for j in range(4):
                dx=x+r.uniform(-z*2.3,z*2.3)
                fern(d,dx,row(ground(dx/U))+9,r.uniform(46,113),['#597b59','#81a84e','#a5bd56'])
        bank(ground,'#739868')
        bank(lambda u:ground(u)-1+.48*cos(u*.57),'#618863')
        # Visible windows of afternoon light at the stream, checkpoint and last crossing.
        sun=Image.new('RGBA',im.size)
        shafts=ImageDraw.Draw(sun)
        for c in [4,36,66,112,154,202,226,277,346,374,443,488,551]:
            x=(22.25+(c-6.83)*.75*.59)*U
            for j in range(5):
                a=x+r.uniform(-220,241)
                b=r.uniform(9,115)
                shafts.polygon([(a+311,0),(a+311+b,0),(a-245+2*b,row(-8)),(a-245,row(-8))],
                               (255,240,152,r.randrange(15,49)))
        from PIL import ImageFilter
        im.alpha_composite(sun.filter(ImageFilter.GaussianBlur(6)))
    layer(3,.41,.76,12,.87,rootwood)

    def dell(im,d,row,bank,w):
        def g(u):
            return -6.6+.8*sin(u*.76)+.81*cos(u*.26)+.009*u
        for x in range(23,w,62):
            h=r.uniform(40,96)
            if sin(x/217)<-.48:
                continue
            crown(im,x,row(g(x/U))+7,h*1.22,h,r.choice(['#609067','#689756','#7b9f56','#96af55']),True)
        for x in range(40,w,76):
            fern(d,x,row(g(x/U))+8,r.uniform(48,124),['#456f49','#5c8a4f','#80a34c'])
        bank(g,'#527545')
        bank(lambda u:g(u)-1.6,'#365e47')
    layer(4,.21,.68,9,.91,dell)
    Path('Temp/WoodsVista.txt').write_text('\n'.join(files),encoding='ascii')

def log_bridge(index,cells):
    from random import Random
    rng=Random(1872+index)
    pad=m.PAD
    w=cells*m.CELL
    im=Image.new('RGBA',(w+2*pad,2*m.CELL+2*pad))
    d=ImageDraw.Draw(im)
    d.rounded_rectangle((pad,pad,pad+w-1,pad+191),16,'#693f2a')
    for j,c in enumerate(['#a45d37','#bb7541','#a66139','#96532f','#75442a']):
        y=100+j*24
        line=[(x,y+r.uniform(-4,4)+6*sin(x/74+j)) for x in range(pad,pad+w-26,17)]
        line.append((pad+w-24,y))
        d.polygon(line+[(x,v+34) for x,v in reversed(line)],c)
        d.line(line,m.tint(c,26),3)
    for i in range(cells*3):
        x=r.uniform(95,w-100)
        y=r.uniform(110,211)
        d.polygon(s.irregular(x,y,r.uniform(12,49),r.uniform(1,6),.19,14),r.choice(['#79402a','#cb8442']))
    for j in range(6):
        c=['#623925','#bf7740','#efb65f','#c58442','#e3a352','#9e6235'][j]
        s.cut(im,[s.irregular(w+2,147,38-5*j,80-j*12,.037)],c,1,42,15)
    segments=[(pad,pad+w,pad)]
    m.turf(im,segments,rng)
    m.garden(im,segments,rng)
    panel_png(m.paper(im,312+index),f'SodL{index}')


def clearing(im):
    d=ImageDraw.Draw(im)
    for y in range(1100):
        d.line((0,y,900,y),s.mix('#84c6bc','#fff1b4',min(y/590,1)))
    d.ellipse((242,235,653,646),'#fff6c8')
    for j in range(2):
        for x in range(0,1000,63):
            y=r.uniform(366,663)+j*136
            u=x+r.uniform(-52,54)
            c=['#b2ce9f','#90b184'][j]
            d.polygon([(x-23,890),(u-8,y),(u+7,y),(x+26,890)],c)
            d.polygon(s.irregular(u,y,77,107,.17),c)
    for x in [81,789]:
        oak(im,x,894,51,'#867454',['#7ca953','#9cb447','#b2c851'])
    for j,c in enumerate(['#9fb854','#82a345','#657f43']):
        y=766+j*42
        pts=[(x,y+26*sin(x/137+j*1.9)+r.random()*3) for x in range(0,911,6)]
        s.cut(im,[pts+[(910,1100),(0,1100)]],c,3,67)
    for x in [70,163,232,645,737,814]:
        fern(d,x,887,r.uniform(124,231),['#467b4b','#6e9a3f','#97b845'])
    for j in range(45):
        x=r.randrange(50,841)
        y=r.randrange(759,884)
        m.flower(d,x,y,r.uniform(3,9),r.random(),j%3)


def details():
    r.seed(3009)
    m.SOD[:] = ['#284d36','#46753d','#739a42','#a7c34e','#e5e47b']
    for j,cells in enumerate([14,9,11]):
        log_bridge(j,cells)
    panel_png(m.paper(page.illustrated_leaf(clearing),941),'WoodsLeaf')
    for i in range(7):
        im=Image.new('RGBA',(348,208))
        d=ImageDraw.Draw(im)
        if i in [0,1,2,4]:
            fern(d,174,198,[189,143,116,111,162][i],
                 [['#426e40','#648e3b','#8eab45'],['#417152','#4d874a','#749d41']][i%2])
        else:
            for k in range(13):
                m.leaf(d,r.uniform(122,225),196,r.uniform(-3,-.24),r.uniform(44,103),r.uniform(18,36),
                       r.choice(m.SOD[:4]))
        if i in [2,3]:
            for x,y,z in [(187,97,56),(114,135,31),(241,132,28)]:
                s.cut(im,[s.irregular(x,(y+194)/2,z*.28,(199-y)/2,.06)],'#edd698',2,78)
                cap=[(x+cos(a*pi/26)*z,y-sin(a*pi/26)*z*.73) for a in range(27)]
                s.cut(im,[cap+[(x-z*.63,y+7),(x,y+9),(x+z*.55,y+8)]],['#c56838','#d88939'][i%2],3,85)
                for a,b in [(-.54,-.19),(-.21,-.51),(.33,-.33),(.77,-.11)]:
                    d.polygon(s.irregular(x+a*z,y+b*z,z*.092,z*.08,.13,14),'#ffe7a3')
        if i in [4,5,6]:
            for j in range(3):
                x=142+46*j
                y=r.uniform(34,97)
                d.line([(171,192),(x,y)],'#80a049',5)
                if i==5:
                    for k in range(3):
                        u,v=x+19*(-1)**k,y+k*28
                        d.line((x,v,u,v+6),'#688537',4)
                        s.cut(im,[s.irregular(u,v+14,11,13,.125,21)],'#fff4d1',2,60)
                else:
                    m.flower(d,x,y,r.uniform(12,20),r.random(),i==4)
        panel_png(m.paper(im,105+i),'Fern'+str(i))
    for i in range(4):
        im=Image.new('RGBA',(104,92))
        d=ImageDraw.Draw(im)
        a=[-.44,.58,2.33,-.77][i]
        m.leaf(d,52-40*cos(a),46-40*sin(a),a,80,41,['#e5ad41','#bfce5c','#8cb84d','#e9bc51'][i],42)
        panel_png(m.paper(im,805+i),'Gust'+str(i))
    for j in range(6):
        im=Image.new('RGBA',(960,240))
        d=ImageDraw.Draw(im)
        for a in range(2):
            x=224+464*a
            s.branch(im,[(452,-50),(x,46),(x+(-1)**a*190,65),(x+(-1)**a*260,11)],
                     [55,36,22,10],(94,77,42),(123,100,67),(70,63,45))
        for i in range(17):
            x=r.randint(137,823)
            y=r.uniform(-33,75)
            crown(im,x,y,r.uniform(72,116),r.uniform(48,84),r.choice(['#356643','#547b37','#608735','#3c723e']),True)
        for i in range(9):
            x=r.randrange(150,767)
            y=r.randrange(55,106)
            for a in [1.03,1.65,2.35]:
                k=r.uniform(41,111)
                m.leaf(d,x,y,a,k,k*.57,r.choice(['#8eac41','#669736','#407747','#a1bd45']),32)
        panel_png(m.paper(im,901+j),'Crown'+str(j))
    sunlight()
    trestles()


def trestles():
    # The two climbable log lanes have non-colliding forked trunks recessed behind them.
    r.seed(1359)
    for j,(cells,headroom) in enumerate([(14,4),(9,3),(11,4)]):
        w,h=96*cells,96*headroom
        im=Image.new('RGBA',(w,h+96))
        d=ImageDraw.Draw(im)
        for x,side in [(181,1),(w-171,-1)]:
            x+=r.uniform(-34,34)
            z=r.uniform(66,94)
            brown=r.choice(['#867551','#756949','#83704b'])
            def branch(path,widths):
                s.branch(im,path,widths,m.rgb(brown),m.tint(brown,16),m.tint(brown,-15))
            branch([(x,h+88),(x-25*side,h*.78),(x+23*side,h*.41),(x-9*side,78),(x-61*side,0)],
                   [z*1.54,z,z*.87,z*.66,z*.57])
            branch([(x,h*.64),(x+z*side,h*.41),(x+z*1.85*side,101),(x+2.29*z*side,0)],
                   [z*.64,z*.44,z*.34,z*.27])
            d.line([(x-66*side,0),(x-6*side,78),(x+37*side,h*.42),(x-20*side,h*.81)],m.tint(brown,21),6)
            for k in range(14):
                y=54+10*k
                u=x+sin(k*.35)*z*.48
                m.leaf(d,u,y,r.uniform(.48,2.54),r.uniform(27,65),25,r.choice(m.SOD[0:4]))
            fern(d,x,h+35,r.uniform(106,151),m.SOD[0:3])
        shade=Image.new('RGBA',im.size)
        for y in range(142):
            ImageDraw.Draw(shade).line((0,y,w,y),(44,27,39,round(112*(1-y/142)**2)))
        alpha=im.getchannel('A')
        im.alpha_composite(shade)
        im.putalpha(alpha)
        panel_png(m.paper(im,72+j),f'SodFork{j}')


def sunlight():
    # RGB for HillDaylight: direct light, ground occlusion, moving dapple.
    w,h=4096,384
    x=np.linspace(-52,428,w,dtype='f')[None,:]
    y=np.linspace(18,-14,h,dtype='f')[:,None]
    rng=np.random.default_rng(254)
    def noise(a,b):
        return np.array(Image.fromarray(rng.normal(size=(b,a)).astype('f')).resize((w,h),Image.Resampling.BICUBIC))
    def bell(z):
        return np.exp(-z*z)
    soil=np.full_like(x,-15)
    for a,b,level in RUNS:
        soil[(x>=a*.75-31.871)&(x<b*.75-31.871)]=(level-13)*.75-.2
    depth=soil-y
    occlusion=np.clip(depth/10,0,.31)+.13*bell((depth-.42)/.26)
    for a,b,k in RUNS:
        for wall,sign in [(a,-1),(b,1)]:
            if any((stop==a if sign<0 else start==b) and z>k for start,stop,z in RUNS):
                occlusion+=.26*bell((x-(wall*.75-31.871)+sign*.16)/.32)*bell((depth-.2)/1.26)
    for c in [276,555]:
        occlusion+=.58*bell((x-(.75*c-31.871))/.54)*bell((depth-.025)/.17)
    canopy=sum(bell((x-u+.43*y)/radius) for u,radius in
               [(-20,5),(1,7),(21,8),(43,13),(74,14),(94,8),(121,9),(138,12),(186,7),(203,16),(229,11),(248,8),(267,8),(287,11),(311,6),(337,18),(362,9)])
    sun=.72+.072*np.sin(x*1.53-.81*y)+.042*noise(176,16)
    shade=np.clip(canopy,0,1)*(.24+.108*noise(720,82)+.055*noise(1280,150))
    shade*=.3+.7*bell((depth-.12)/1.47)
    pixels=np.stack((sun,occlusion,shade),axis=-1)
    Image.fromarray(np.uint8(pixels.clip(0,1)*255)).save(OUT/'WoodsLight.png')





if __name__ == "__main__":
    for job in tasks or ["terrain", "panorama", "details"]:
        {"terrain": terrain, "panorama": panorama, "details": details}[job]()
