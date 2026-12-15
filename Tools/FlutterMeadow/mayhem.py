"""Meadow Mayhem 전용 파노라마와 지표면. 루트에서 python -B Tools/FlutterMeadow/mayhem.py 실행."""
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

OUT = Path('Assets/_WingIt/Art/Environment/MeadowMayhem')
OUT.mkdir(exist_ok=True, parents=True)
# Columns from the start, exclusive end, top in 0.75-unit cells above the common base.
RUNS = [
    (-7, 17, 7),
    (17, 26, 8),
    (26, 37, 7),
    (37, 56, 8),
    (56, 64, 10),
    (64, 79, 11),
    (79, 87, 10),
    (87, 99, 9),
    (99, 106, 11),
    (106, 120, 13),
    (128, 142, 12),
    (142, 153, 10),
    (153, 163, 11),
    (163, 178, 13),
    (178, 187, 10),
    (187, 193, 9),
    (193, 207, 10),
    (215, 237, 11),
    (237, 245, 13),
    (245, 252, 15),
    (252, 265, 13),
    (265, 279, 10),
    (279, 288, 9),
    (288, 294, 11),
    (294, 311, 12),
    (319, 326, 12),
    (334, 345, 12),
    (345, 359, 10),
    (359, 372, 12),
    (372, 385, 10),
    (385, 391, 11),
    (391, 405, 13),
    (405, 413, 10),
    (413, 429, 9),
    (429, 438, 11),
    (438, 460, 12),
    (460, 498, 13),
]


def panel_png(image, name):
    # Align BC blocks at the transparent top and right, preserving the lower-left origin.
    w,h=image.size
    image.crop((0,-(-h%4),w+(-w%4),h)).save(OUT/(name+'.png'),compress_level=4)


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
        ground = m.render(runs, 81 + index)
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
    Path('Temp/MayhemTerrain.txt').write_text('\n'.join(manifest),encoding='ascii')



r = s.r
U = 48
LEFT = -49
BOTTOM = -17


def tree(im, x, y, h, kind, near):
    # A little wedge cut from the same stock along each upright fold.
    trunk = '#976c52' if near else '#899782'
    d = ImageDraw.Draw(im)
    a = h * r.uniform(-.08,.08)
    fork = (x+a*.47,y-h*.36)
    d.polygon([(x-h*.056,y+2),(x+a,y-h*.82),(x+h*.047,y+2)],trunk)
    d.polygon([(x-h*.056,y+1),(x+a,y-h*.82),(x-h*.012,y+1)],m.tint(trunk,16))
    for sign in (-1,1):
        d.polygon([fork,(x+sign*h*.21+a,y-h*.59),(x,y-h*.25)],trunk)
    tones = (['#689472','#86a861','#a7bf5e','#cccf67'] if kind!=2 else
             ['#889859','#c1ac57','#e5b459','#ffcf71']) if near else ['#82a28d','#94af88','#aec78a','#bed087']
    if kind==1:
        crown = [(0,.66,.145,.43),(-.006,.74,.124,.36)]
    else:
        crown = [(.015,.655,.342,.26),(-.176,.597,.221,.196),(.156,.641,.233,.201),
                 (.046,.805,.249,.214),(-.144,.81,.187,.164)]
    for j,(u,v,w,b) in enumerate(crown):
        cx,cy=x+h*u+a,y-h*v
        color=tones[min(3,j)]
        g=s.irregular(cx,cy,w*h,b*h,.062,76)
        s.cut(im,[g],color,2 if near else 1,54 if near else 20,13)
        if kind==1 or (near and j>0):
            d.polygon(g[19:58]+[(cx-w*h*.07,cy)],m.tint(color,9))
        if near and j>=1:
            for _ in range(4):
                ox=r.uniform(-.5,.5)*w*h
                oy=r.uniform(-.68,.34)*b*h
                m.leaf(d,cx+ox,cy+oy,r.uniform(-2.4,-.7),h*.046,h*.024,m.tint(color,7),15)


def bridge(im, x, y, span, count):
    d=ImageDraw.Draw(im)
    a=span/count
    def course(dx,dy,c):
        arc=[(x+dx,y+dy),(x+dx+span,y+dy)]
        for i in reversed(range(count)):
            u=x+dx+(i+.5)*a
            arc += [(u+a*.5,y+dy+a*1.26),(u+a*.37,y+dy+a*1.26)]
            arc += [(u+.37*a*cos(t),y+dy+a*(.75-.49*sin(t))) for t in np.linspace(0,pi,42)]
            arc += [(u-.37*a,y+dy+a*1.26),(u-.5*a,y+dy+a*1.26)]
        d.polygon(arc,c)
    course(8,5,'#84978c')
    course(0,0,'#d4bf90')
    for i in range(count):
        u=x+(i+.5)*a
        for t in np.linspace(0,pi,14):
            points=[(u+(.37+n)*a*cos(t+q),y+a*(.75-(.49+n)*sin(t+q))) for n,q in [(0,0),(.065,0),(.065,.205),(0,.205)]]
            d.polygon(points,m.tint('#f1daad',r.randint(-8,7)))
        d.rectangle([u-.494*a,y+.09*a,u-.43*a,y+1.16*a],'#e8d19f')
    for off,h,c in [(4,5,'#bca27e'),(0,6,'#fae8c0'),(-6,4,'#8ca46d')]:
        d.rectangle((x-2,y+off,x+span+2,y+off+h),c)


def daisy(d,x,y,rad,phase,shade='#fff6d9'):
    for j in range(9):
        t=phase+j*2*pi/9
        pts=s.irregular(x+.63*rad*cos(t),y+.63*rad*sin(t),rad*.45,rad*.214,.079,20,t)
        d.polygon([(a,b+rad*.095) for a,b in pts],'#b89963')
        d.polygon(pts,m.tint(shade,-12*sin(t)))
    d.polygon(s.irregular(x,y,rad*.39,rad*.38),'#c07634')
    d.polygon(s.irregular(x-rad*.03,y-rad*.08,rad*.366,rad*.32),'#ffbd3c')
    d.polygon(s.irregular(x-rad*.1,y-rad*.18,rad*.13,rad*.09),'#ffe887')


def panorama():
    r.seed(1845)
    files=[]
    # Different world-space spans for the same camera journey. Texture grain is applied
    # to each whole plane before splitting and not restarted at panel boundaries.
    def layer(n,follow,vertical,top,grain,paint):
        w=int((46+365*(1-follow))*U)
        h=(top-BOTTOM)*U
        im=Image.new('RGBA',(w,h))
        def row(y):
            return int((top-y)*U)
        def bank(fn,c,depth=2):
            pts=[(i,row(fn(i/U))+r.uniform(-.85,.85)) for i in range(-4,w+5,3)]
            s.cut(im,[pts+[(w+4,h),(-4,h)]],c,depth,42,12)
        paint(im,ImageDraw.Draw(im),row,bank,w)
        im=Image.blend(im,m.paper(im,321+n),grain)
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

    def light(im,d,row,bank,w):
        for y in range(im.height):
            t=max(0,min(1,(y-row(7))/(10*U)))
            d.line((0,y,w,y),s.mix('#77bdda','#ffebbd',t**.88))
        x,y=29*U,row(1.75)
        for z,c in [(112,'#fae6b6'),(94,'#ffefbf'),(89,'#fff6d1')]:
            d.polygon(s.irregular(x,y,z,z,.013),c)
    layer(0,.981,1,10,.57,light)

    def clouds(im,d,row,bank,w):
        for x in range(-95,w+160,280):
            y=row(r.uniform(.85,4.3))
            a=r.randint(35,79)
            p=[s.irregular(x+v*a,y-b*a,a*u,a*u*.79,.05) for v,b,u in
               [(-1,.03,.47),(-.44,.14,.68),(.1,.42,.8),(.88,.06,.57),(1.36,-.05,.34)]]
            p.append(s.irregular(x,y+.22*a,1.87*a,.18*a,.04))
            s.cut(im,p,'#fff2d5',2,22,9)
            d.polygon(s.irregular(x+a,y+.56*a,a*1.6,2,.06),'#fdefd9')
        for x in (13,36,68,78):
            for j in range(3):
                a=x*U-34*j
                b=row(1.2+sin(j+x)*.4)
                d.polygon([(a-14,b-7),(a,b),(a+14,b-9),(a,b+5)],'#7fa5b1')
    layer(1,.873,.96,8,.44,clouds)

    def ridges(im,d,row,bank,w):
        def distant(x):
            return -.23+.72*sin(x*.41)+1.26*cos(x*.155)+.26*sin(x*1.13)
        def scree(x):
            return -1.46+.98*sin(x*.26+2)+.35*cos(x*.78)
        bank(distant,'#adcac5')
        for i in np.arange(0,w/U,.35):
            u=i*U
            y=row(scree(i))
            h=r.uniform(8,41)
            d.polygon([(u-13,y+14),(u,y-h),(u+12,y+14)],'#93b4ac')
        bank(scree,'#92b5ac')
    layer(2,.735,.86,6,.72,ridges)

    def valley(im,d,row,bank,w):
        def field(x):
            return -2.3+.96*sin(x*.39-1.94)+.32*sin(x*.94)
        def coast(x):
            return -3.56+.63*cos(x*.36)+.35*sin(x*.8)
        bank(field,'#b8c886')
        for x in np.arange(2,w/U-1,.78):
            if sin(x*.44)+cos(x*.17)>.12:
                tree(im,x*U,row(field(x))+9,r.uniform(40,120),1,False)
        bank(coast,'#91b792')
        bank(lambda x:-4.45+.04*sin(x),'#82bbb8')
        for _ in range(w//11):
            d.polygon(s.irregular(r.randrange(w),row(-r.uniform(4.55,8)),r.randrange(6,54),r.uniform(.5,2),.12),
                      r.choice(['#bee0c4','#f5e9bc']))
        for x,a,b,count in [(13,-1.14,11,3),(53,.12,18,4),(79,-1.25,10,2),(113,.28,20,5),(163,-.18,14,3)]:
            bridge(im,x*U,row(a),U*b,count)
            for xt in [x,x+b]:
                s.cut(im,[s.irregular(xt*U,row(a-3.8),U*2.55,U*4.13,.05)],'#a6bb75',2,32)
                tree(im,xt*U,row(a-.08),r.uniform(76,147),1,False)
            for j in range(count+1):
                u=(x+j*b/count)*U
                d.polygon(s.irregular(u,row(-4.55),.52*U,2,.09),'#ffedb8')
    layer(3,.559,.83,6,.77,valley)

    def glades(im,d,row,bank,w):
        def crest(x):
            return -3.96+1.05*cos(x*.323)+.88*sin(.502*x-.2)+.95*cos(x*.12)
        def hem(x):
            return -5.99+.95*cos(.461*x+.7)+.7*sin(.235*x)
        for x in np.arange(0,w/U,.35):
            h=r.uniform(.23,.85)*U
            if sin(.57*x)+sin(x*.21)>.4:
                d.polygon(s.irregular(x*U,row(crest(x))+6,h,h,.14),'#7da279')
        bank(crest,'#afc570')
        for i in range(w//2):
            x=r.randrange(w)
            y=row(crest(x/U)-.15-r.expovariate(1.6))
            d.polygon(s.irregular(x,y,r.uniform(.4,2.2),1.27,.26,9),r.choice(['#ffe8a1','#8eaf65','#fcf4c9']))
        bank(hem,'#84ad68')
        bank(lambda x:hem(x)-.65+.48*sin(x*.76),'#9db959')
        for x in np.arange(0,w/U,.21):
            y=row(hem(x)-1.08-.8*r.random())
            if sin(x*.565)+sin(x*1.55)>.35:
                m.flower(d,x*U,y,r.uniform(1.8,4.9),x,True)
    layer(4,.38,.74,4,.82,glades)

    def copses(im,d,row,bank,w):
        def roots(x):
            return -7.4+.68*sin(.53*x)+.64*cos(.217*x)
        for zone,length,spacing in [(1,13,4),(34,7,4),(62,26,3),(106,10,4),(147,14,3),
                                    (184,38,3),(257,10,3),(284,17,4),(316,10,4)]:
            for a in np.arange(zone,zone+length,spacing):
                x=a+r.uniform(-1.1,1.1)
                h=r.uniform(5.2,10.5)
                tree(im,x*U,row(roots(x))+14,h*U,r.choice([0,0,1,2]),True)
        bank(roots,'#758e4e')
        for x in np.arange(0,w/U,.35):
            y=row(roots(x))
            if r.random()>.74:
                for j in range(8):
                    m.leaf(d,x*U,y+3,r.uniform(-2.6,-.63),r.uniform(18,64),r.uniform(11,23),
                           r.choice(['#a7ba50','#698a46','#7d9f46']))
        bank(lambda x:roots(x)-.47+.24*sin(.8*x),'#98ab4e')
    layer(5,.218,.6,6,.88,copses)
    Path('Temp/MayhemVista.txt').write_text('\n'.join(files),encoding='ascii')


def sunlight():
    # RGB for HillDaylight: direct light, ground occlusion, moving dapple.
    w,h=4096,384
    x=np.linspace(-52,364,w,dtype='f')[None,:]
    y=np.linspace(18,-14,h,dtype='f')[:,None]
    rng=np.random.default_rng(128)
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
    for c in [225,470]:
        occlusion+=.58*bell((x-(.75*c-31.871))/.54)*bell((depth-.025)/.17)
    canopy=sum(bell((x-u+.43*y)/radius) for u,radius in
               [(-11,3),(36,11),(51,7),(91,4),(121,8),(194,14),(216,6),(278,8),(311,5)])
    sun=.695+.046*np.sin(x*.79+.38*y)+.032*noise(176,16)
    shade=np.clip(canopy,0,1)*(.22+.086*noise(720,82)+.055*noise(1280,150))
    shade*=.3+.7*bell((depth-.12)/1.47)
    pixels=np.stack((sun,occlusion,shade),axis=-1)
    Image.fromarray(np.uint8(pixels.clip(0,1)*255)).save(OUT/'CloverLight.png')



def underpass():
    # Top piece exactly matches the six by two solid tiles. Recessed piers are scenery.
    r.seed(579)
    w,p=6*m.CELL,m.PAD
    slab=Image.new('RGBA',(w+p*2,2*m.CELL+p*2))
    d=ImageDraw.Draw(slab)
    d.rounded_rectangle((p,p,w+p-1,p+191),12,'#815239')
    for i in range(7):
        x=p+i*w/7
        d.rounded_rectangle((x,p+68,x+80,p+185),7,r.choice(['#d29764','#d4a16f','#daa56b']))
        d.line((x+7,p+180,x+71,p+180),'#be845b',5)
    d.rounded_rectangle((p,p+106,w+p-1,p+124),4,'#9f6240')
    d.rounded_rectangle((p,p+102,w+p-1,p+116),4,'#f1c282')
    m.turf(slab,[(p,p+w,p)],r)
    m.garden(slab,[(p,p+w,p)],r)
    m.paper(slab,155).save(OUT/'StoneSpan.png')
    arch=Image.new('RGBA',(w,3*m.CELL))
    for z,col in [(0,'#876548'),(15,'#b27f55'),(36,'#d3a872')]:
        curve=[(w/2+(196+z)*cos(t),270-(215+z*.6)*sin(t)) for t in np.linspace(0,pi,73)]
        s.cut(arch,[[(13,-3),(w-13,-3),(w-13,288),(w-92+z,288),*curve,(92-z,288),(13,288)]],
              col,2,49)
    d=ImageDraw.Draw(arch)
    for side in [0,1]:
        x=side*(w-74)
        d.rounded_rectangle((x,236,x+73,287),6,'#b68d5d')
        d.rounded_rectangle((x,229,x+73,245),5,'#f1c484')
    for i,t in enumerate(np.linspace(0,pi,14,endpoint=False)):
        pts=[(w/2+(218+j)*cos(t+k),270-(227+j*.56)*sin(t+k)) for j,k in [(0,0),(33,0),(33,.21),(0,.21)]]
        d.polygon(pts,m.tint('#ebc180',r.randint(-18,10)))
    m.paper(arch,154).save(OUT/'StoneArch.png')


def details():
    underpass()
    sunlight()
    def page_view(im):
        d=ImageDraw.Draw(im)
        for y in range(im.height):
            d.line((0,y,900,y),s.mix('#77bed5','#fff2be',min(1,y/520)))
        d.ellipse((212,242,691,721),'#fff4c5')
        bridge(im,28,651,837,5)
        for x,y in [(104,680),(138,710),(755,677),(818,692)]:
            tree(im,x,y,r.uniform(120,200),1,True)
        for idx,col in enumerate(['#92b274','#bac753','#8ca250']):
            s.cut(im,[[(x,736+idx*62+48*sin(.008*x+idx*2)) for x in range(910)]+[(915,1100),(0,1100)]],col,3,30)
        for _ in range(78):
            x=r.randrange(50,850)
            y=r.randrange(776,899)
            if abs(x-450)>182:
                daisy(d,x,y,r.uniform(3,14),x)
    r.seed(351)
    m.paper(page.illustrated_leaf(page_view),911).save(OUT/'MeadowLeaf.png')
    for n in range(6):
        im=Image.new('RGBA',(240,188))
        d=ImageDraw.Draw(im)
        d.polygon(s.irregular(120,178,105,8,.07),'#57492a56')
        for _ in range(24):
            x=r.randint(54,183)
            m.leaf(d,x,178,r.uniform(-2.75,-.45),r.uniform(25,83),r.uniform(12,35),
                   r.choice(['#84932b','#a7af39','#bbbf4d','#679144','#758532']))
        for j in range([3,2,0,1,5,0][n]):
            x=52+135*(j+r.uniform(.23,.82))/[3,2,1,1,5,1][n]
            y=r.randint(68,113) if n!=4 else r.randint(37,98)
            a=x+r.uniform(-18,18)
            d.line((a,172,x,y),'#648043',5)
            m.leaf(d,(x+a)*.5,140,r.choice([-2.4,-.7]),43,23,'#acb343')
            daisy(d,x,y,r.randint(14,25),r.random(),'#ffe295' if n==1 else '#fff9e1')
        for _ in range(8):
            m.leaf(d,r.uniform(47,189),178,r.uniform(-2.9,-.28),r.uniform(26,59),14,'#afba43')
        m.paper(im,n+912).save(OUT/f'Marguerite{n}.png')


if __name__ == "__main__":
    for job in tasks or ["terrain", "panorama", "details"]:
        {"terrain": terrain, "panorama": panorama, "details": details}[job]()
