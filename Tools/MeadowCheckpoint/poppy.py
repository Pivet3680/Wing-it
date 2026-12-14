"""Folded meadow poppy. Run from the project root with Pillow and NumPy."""
import sys
from pathlib import Path
from math import pi, tau, cos, sin, exp
from random import Random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageColor, ImageChops

out = Path(sys.argv[1] if len(sys.argv)>1 else 'Assets/_WingIt/Art/Environment/MeadowCheckpoint')
out.mkdir(parents=True, exist_ok=True)
S = 3

def rgb(c):
    return ImageColor.getrgb(c) if isinstance(c,str) else c

def tint(c,v):
    return tuple(min(255,max(0,int(b+v))) for b in rgb(c))

def clamp(v):
    return min(1,max(v,0))

def smooth(x):
    x = clamp(x)
    return x*x*(3-2*x)

def shift(a,dx,dy):
    b=Image.new('L',a.size)
    b.paste(a,(round(dx*S),round(dy*S)))
    return b

def start(w=256,h=256):
    global im
    im=Image.new('RGBA',(w*S,h*S))

def points(p):
    return [(round(x*S),round(y*S)) for x,y in p]

def paint(p,c):
    ImageDraw.Draw(im).polygon(points(p),rgb(c))

def cut(p,c,depth=1):
    # A narrow paper edge plus occlusion only where another sheet lies underneath.
    pts=points(p)
    xs,ys=zip(*pts)
    border=round(11*S*depth)+1
    l,t=max(0,min(xs)-border),max(0,min(ys)-border)
    box=(l,t,min(im.width,max(xs)+border),min(im.height,max(ys)+border))
    tile=im.crop(box)
    mask=Image.new('L',tile.size)
    ImageDraw.Draw(mask).polygon([(u-l,v-t) for u,v in pts],255)
    if depth:
        shade=shift(mask,1*depth,3.6*depth).filter(ImageFilter.GaussianBlur(2.8*S*depth))
        shade=ImageChops.multiply(shade,tile.getchannel('A')).point(lambda x:x*.43)
        tile.paste((68,31,19,255),mask=shade)
        tile.paste(tint(c,-39)+(255,),mask=shift(mask,.34*depth,1.4*depth))
    tile.paste(rgb(c)+(255,),mask=mask)
    im.paste(tile,(l,t))

def paper(seed):
    a=im.resize((im.width//S,im.height//S),Image.Resampling.LANCZOS)
    w,h=a.size
    rng=np.random.default_rng(seed)
    f=np.zeros((h,w),np.float32)
    for period,amp in [(25,4),(10,4),(5,4),(2,5),(1,7)]:
        noise=rng.normal(0,amp,(h//period+1,w//period+1)).astype('f')
        f+=np.asarray(Image.fromarray(noise).resize((w,h),Image.Resampling.BICUBIC))
    fiber=Image.new('L',(w,h),128)
    d=ImageDraw.Draw(fiber)
    r=Random(seed)
    for _ in range(w*h//32):
        x,y=r.randrange(w),r.randrange(h)
        t=r.random()*pi
        l=r.uniform(1,7)
        d.line((x,y,x+l*cos(t),y+l*sin(t)*.68),r.randrange(98,161),1)
    f+=np.asarray(fiber,dtype='f')-128
    px=np.array(a)
    for j,k in enumerate((1,.95,.81)):
        px[:,:,j]=np.clip(px[:,:,j]+f*k,0,255)
    return Image.fromarray(px)

def transform(x,y,angle=0,k=1):
    a,b=k*cos(angle),k*sin(angle)
    return lambda u,v:(x+u*a-v*b,y+u*b+v*a)

def leaf(x,y,angle,length,width,color,bend):
    T=transform(x,y,angle)
    def pt(t,v):
        return T(t*length,v*width+bend*4*t*(1-t))
    p=[pt(t,v) for t,v in [(0,0),(.14,-.37),(.35,-.51),(.68,-.36),(1,0),(.78,.29),(.51,.5),(.22,.42)]]
    cut(p,color,.87)
    mid=[pt(t,0) for t in [.65,.36,.14]]
    side=1 if cos(angle)>0 else -1
    paint(p[:5]+mid,tint(color,20*side))
    paint(p[4:]+[p[0]]+mid[::-1],tint(color,-22*side))
    paint([p[0],p[1],mid[-1],mid[1]],tint(color,-12))
    paint([p[2],p[3],p[4],mid[0]],tint(color,33*side))
    paint([p[0],*mid[::-1],p[4],pt(.49,-.048*side),pt(.28,-.05*side)],tint(color,54))
    for t in [.24,.47]:
        paint([pt(t,0),pt(t+.22,-.31*side),pt(t+.045,0)],tint(color,34))

def disk(T,r,color,n=15,depth=.7):
    p=[T(cos(i*tau/n)*r,sin(i*tau/n)*r) for i in range(n)]
    cut(p,color,depth)
    return p

def stem():
    start(160,192)
    leaf(82,185,-2.60,43,18,'#658537',1)
    leaf(82,184,-.29,48,17,'#688832',-3)
    # Two unequal halves of a bent, folded paper stalk.
    left=[(77,187),(73,147),(75,116),(81,91),(94,69),(102,51),(105,28)]
    right=[(86,187),(82,147),(84,116),(90,94),(102,72),(111,52),(113,28)]
    cut(left+right[::-1],'#65812b')
    mid=[((a+c)*.5,(b+d)*.5) for (a,b),(c,d) in zip(left,right)]
    paint(left+mid[::-1],'#aac447')
    paint([left[1],left[2],left[3],(77,119)],'#e8e883')
    paint([left[3],left[4],left[5],(95,72)],'#f4e88b')
    paint([right[2],right[4],mid[3]],'#4a6423')
    leaf(79,139,-2.32,61,27,'#88a938',7)
    leaf(84,121,-.48,50,22,'#718f32',-6)
    leaf(80,159,-.69,67,30,'#85a532',-8)
    leaf(80,157,-2.76,35,14,'#698c3b',4)
    leaf(82,184,-1.05,36,16,'#608239',-2)
    leaf(80,186,-2.1,33,16,'#94b039',3)
    leaf(84,187,-.32,37,16,'#97b740',-1)
    leaf(76,186,-2.91,29,13,'#b1c44e',2)
    for x,y,r in [(51,166,7),(41,174,4.6),(112,176,5)]:
        for i in range(5):
            T=transform(x,y,i*tau/5+.31,r)
            paint([T(u,v) for u,v in [(0,0),(.46,-.69),(.33,-1),(-.3,-.96),(-.42,-.4)]],'#fff4cc')
        disk(transform(x,y),r*.39,'#ffb624',7,0)
    paper(111).save(out/'PoppyStem.png')

def star(x,y,r):
    T=transform(x,y,.13,r)
    p=[T(u,v) for u,v in [(0,-1),(.2,-.24),(.82,0),(.22,.2),(0,1),(-.2,.25),(-.82,0),(-.19,-.23)]]
    cut(p,'#ffdc62',.44)
    paint([T(u,v) for u,v in [(0,-.91),(.11,-.15),(.74,0),(.11,.15),(0,.91),(-.11,.15),(-.74,0),(-.11,-.15)]],'#fffde5')

def bud(x,y,k,angle):
    T=transform(x,y,angle,k)
    def patch(pts,c,dep=0):
        cut([T(u,v) for u,v in pts],c,dep)
    # Four nested folded petals, the front wrapping across the seam.
    patch([(-22,-3),(-18,-22),(-5,-36),(3,-33),(9,-26),(15,-34),(19,-32),(24,-5),(12,9)],'#ffc351',.9)
    patch([(-18,-22),(-5,-36),(-10,-20),(-7,3)],'#fff3a7')
    patch([(-5,-36),(3,-33),(9,-26),(-7,-11)],'#ff9d42')
    patch([(9,-26),(15,-34),(19,-32),(20,-19),(1,-4)],'#ffe382')
    patch([(-30,-28),(-24,-29),(-6,-19),(7,-9),(20,11),(9,26),(-8,29),(-25,14),(-31,-5)],'#ff9147',1)
    patch([(-30,-28),(-24,-29),(-6,-19),(7,-9),(-18,-15)],'#ffde82')
    patch([(-30,-28),(-18,-15),(-4,23),(-23,13),(-31,-5)],'#ffb652')
    patch([(-30,-28),(-22,-14),(-24,6),(-31,-5)],'#ffe490')
    patch([(-18,-15),(7,-9),(15,20),(-5,24)],'#ee5b34')
    patch([(-20,14),(-9,0),(9,-13),(25,-22),(30,-24),(32,-6),(27,12),(15,24),(0,30)],'#f28834',1.1)
    patch([(-20,14),(-9,0),(9,-13),(30,-24),(13,-7),(-11,15)],'#ffda65')
    patch([(-20,14),(4,5),(30,-24),(15,4),(-7,22)],'#ffae39')
    patch([(30,-24),(32,-6),(27,12),(15,24),(0,30),(15,4)],'#db5c2c')
    patch([(32,-6),(27,12),(15,24),(0,30),(25,8)],'#be4523')
    patch([(-27,8),(-9,18),(1,28),(12,15),(27,9),(17,27),(3,35),(-11,32),(-20,24)],'#648328',.8)
    patch([(-27,8),(-9,18),(1,28),(-13,23)],'#bfcd4b')
    patch([(1,28),(12,15),(27,9),(9,28),(3,35)],'#97ad34')
    patch([(-13,23),(1,28),(3,35),(-11,32)],'#4c7129')

def blossom(x,y,k,angle,past,opened,tick):
    # Differing petal cuts with a valley fold and a turned lip.
    for i in [0,2,4,6,1,3,5,7]:
        r=Random(17+i)
        a=i*pi/4+angle+r.uniform(-.048,.048)
        T=transform(x,y,a,k)
        stretch=(.92+r.random()*.13)*(.50+.50*opened)
        wide=(.78+r.random()*.09)*(.6+.4*opened)
        def pt(u,v):
            return T(u*wide,v*stretch)
        p=[pt(u,v) for u,v in [(-4,-7),(-20,-27),(-22,-40),(-16,-51),(-6,-54),(0,-50),(9,-54),(18,-48),(22,-37),(18,-26),(5,-8)]]
        light=(7 if i%2 else -6)-7*sin(a)+6*cos(a)
        colors=['#d5ac61','#ebd695','#fff6db','#fffbe3','#fffeee','#ffefc4','#f4e2b3'] if past else ['#b33d27','#df482a','#ff783d','#ffad53','#ffdf8d','#ff9552','#ef5c31']
        colors=[tint(c,light) for c in colors]
        cut(p,colors[1],.98)
        o=pt(1,-10)
        paint([o,*p[1:5]],colors[2])
        paint([o,*p[2:5]],colors[3])
        paint([o,*p[4:7]],colors[2])
        paint([o,*p[6:9]],colors[5])
        paint([o,*p[8:10]],colors[6])
        paint([o,p[5],pt(3,-40)],colors[1])
        paint([p[2],p[3],p[4],p[5],pt(-12,-45)],colors[4])
        paint([p[5],p[6],p[7],pt(8,-48)],colors[3])
        paint([p[7],p[8],pt(14,-32)],colors[6])
        paint([o,pt(-11,-31),pt(-2,-23),pt(5,-29),pt(11,-26),pt(7,-15)],colors[1])
        paint([o,pt(3,-24),pt(7,-19)],colors[0])
    T=transform(x,y,angle*.4,k*(.6+.4*opened))
    for i in range(14):
        a=i*tau/14+.2
        disk(transform(*T(cos(a)*24,sin(a)*24)),k*2.4,'#ffcf52',6,.35)
    disk(T,23,'#c86222',16,1.2)
    disk(T,21,'#ffc442',14,.35)
    disk(transform(*T(-.9,-1),0,k*(.6+.4*opened)),18.9,'#ffed95',14,.23)
    if not past and tick>0:
        Q=transform(*T(.4,-.5),-.06,k*tick)
        check=[Q(u,v) for u,v in [(-15,0),(-10,-5),(-4,1),(10,-12),(15,-7),(-4,12)]]
        cut(check,'#743517',.86)
        paint([check[1],check[2],check[5]],'#944524')
    elif past:
        for i in range(9):
            a=i*tau/9
            disk(transform(*T(12*cos(a),12*sin(a))),k*2.7,'#ce7928',6,.2)

def butterfly(x,y,k,a,phase):
    T=transform(x,y,a,k)
    for sign in [-1,1]:
        w=sign*(.64+.36*cos(phase))
        p=[T(u*w,v) for u,v in [(0,1),(4,-8),(14,-12),(13,-3),(8,1),(11,5),(6,8),(2,6)]]
        cut(p,'#ffeda1',.54)
        paint(p[:3],'#fffde9')
        paint([p[0],p[2],p[3],p[4]],'#fff9d9')
        paint([p[0],p[4],p[5],p[6]],'#ffd46a')
    paint([T(-1,-3),T(1,-4),T(1,4),T(0,7)],'#9e662c')

def burst(t):
    for i in range(18):
        r=Random(i+3)
        a=i*2.4
        v=clamp(t*1.25-r.uniform(.03,.28))
        d=r.uniform(69,113)*(1-(1-v)**3)
        x=128+d*cos(a)
        y=129+.72*d*sin(a)-98*v+106*v*v
        k=min(1,v*6,4*(1-v))
        if k<.05:continue
        if i%3==0:
            star(x,y,(7+i%5)*k)
        else:
            T=transform(x,y,a+v*6,k)
            p=[T(u,w) for u,w in [(-3,-6),(3,-4),(4,2),(0,6),(-3,1)]]
            cut(p,['#ff9854','#fff9ce','#ffe159'][i%3],.4)
            paint([p[0],p[1],p[3]],'#fffefa')
    for i in [-1,1]:
        f=clamp((t-.16)*1.2)
        x=128+i*(82+9*i)*(1-(1-f)**2)+6*sin(10*f)
        y=130-(112-8*i)*f**.84-15*sin(f*6)
        s=min(1,f*5,(1-f)*4)
        if s>.04:butterfly(x,y,s*(1.16+.19*i),i*.56+sin(f*7)*.32,t*33+i)

def frame(i):
    start()
    a=tau*(i%8)/8
    if i<8:
        bud(128+1.8*sin(a),138+1.4*cos(a),1.04,.10+.07*sin(a))
        star(87,124,2.1+5.4*max(0,sin(a)))
        star(160,101,1.8+4*max(0,-sin(a)))
    elif i<24:
        past=i>=16
        blossom(128+1.4*sin(a),128+(16 if past else 0)+1.3*cos(a),.67 if past else 1,.14+.045*sin(a),past,1,1)
    else:
        t=(i-24)/24
        if t<.165:
            bud(128,138+8*sin(t*20),1.04-.14*sin(t*20),.1-.16*sin(t*20))
        else:
            f=smooth((t-.16)/.29)
            k=1+.13*sin(16*(t-.27))*exp(-max(0,t-.36)*6)
            blossom(128,141-13*f-5*sin(f*pi),k,.14-.41*(1-f),False,f,smooth((t-.27)*6))
        burst(t)
    return paper(483)

stem()
sheet=Image.new('RGBA',(1792,1792))
for i in range(49):
    sheet.paste(frame(i),(i%7*256,i//7*256))
sheet.save(out/'Poppy.png')
