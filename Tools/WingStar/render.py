"""Render Wing Star art and chimes with Pillow + NumPy. Pass a folder to preview outside Unity."""
from pathlib import Path
from math import sin, cos, pi
import sys, wave
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = (Path(sys.argv[1]) if len(sys.argv)>1 else
       Path(__file__).resolve().parents[2]/'Assets/_WingIt/Art/Items/WingStar')
OUT.mkdir(exist_ok=True,parents=True)
INK='#592d35'
TAU=2*pi
S=4


def line(d,p,c,w):
    pts=[(round(x*S),round(y*S)) for x,y in p]
    d.line(pts,c,width=round(w*S),joint='curve')
    for x,y in pts:
        r=w*S*.48
        d.ellipse((x-r,y-r,x+r,y+r),c)


def shape(d,p,c,stroke=None,w=1):
    d.polygon([(round(x*S),round(y*S)) for x,y in p],c)
    if stroke: line(d,[*p,p[0]],stroke,w)


def glint(d,x,y,r,edge='#d47829'):
    shape(d,[(x+r*u,y+r*v) for u,v in [(0,-1),(.22,-.21),(.85,0),(.22,.2),
          (0,1),(-.22,.21),(-.85,0),(-.22,-.21)]],'#fffdeb',edge,max(1.15,r*.15))


def paper(img):
    px=np.array(img)
    rng=np.random.default_rng(68)
    h,w=px.shape[:2]
    grain=rng.normal(0,4,(h,w))
    for scale in [4,13]:
        m=rng.normal(0,3,(h//scale,w//scale)).astype('f')
        grain+=np.array(Image.fromarray(m).resize((w,h),Image.Resampling.BICUBIC))
    px[:,:,:3]=np.clip(px[:,:,:3]+grain[:,:,None],0,255)
    return Image.fromarray(px)


def star(d,x,y,r):
    def vertices(radius,dy=0):
        return [(x+radius*(.562 if i%2 else 1)*sin(i*pi/5),
                 y+dy-radius*(.562 if i%2 else 1)*cos(i*pi/5)) for i in range(10)]
    shape(d,vertices(r,r*.06),'#c45224',INK,r*.245)
    shape(d,vertices(r),'#ffba23','#783426',r*.15)
    shape(d,vertices(r),'#ffda40','#fff2ac',r*.042)
    pts=vertices(.982*r)
    for i,c in enumerate(['#ffc02d','#ffe344','#f59916','#fdad11','#e67118',
                          '#ffac1a','#fa9320','#ffcf21','#fff18a','#fff368']):
        shape(d,[(x,y),pts[i],pts[(i+1)%10]],c)
    line(d,[pts[8],pts[9],pts[0]],'#fffad3',r*.048)
    glint(d,x-.23*r,y-.31*r,r*.19,None)


def emblem(angle=0,empty=False):
    # Single hinge for each three-feather wing, lit folds on the upper silhouette.
    im=Image.new('RGBA',(224*S,128*S))
    d=ImageDraw.Draw(im)
    for side in [-1,1]:
        def wing(p):
            return [(112+side*(30+u*cos(angle)-v*sin(angle)),62+u*sin(angle)+v*cos(angle)) for u,v in p]
        outline=[(-5,-11),(6,-20),(22,-23),(40,-24),(56,-28),(70,-34),
                 (69,-23),(66,-15),(61,-8),(55,-4),(58,-2),(53,7),
                 (46,13),(38,16),(40,19),(33,26),(24,30),(13,31),(0,27),(-5,20)]
        shape(d,wing(outline),'#a16947',INK,7)
        shape(d,wing([(u,v-1) for u,v in outline]),'#ffedbb','#65343a',3)
        shape(d,wing([(-2,-4),(10,-15),(26,-18),(45,-20),(62,-26),(54,-13),(42,-6),(18,0)]),'#fffdf0')
        shape(d,wing([(2,25),(13,15),(31,13),(51,4),(43,12),(29,17),(36,18),(26,24),(17,27)]),'#f2b966')
        shape(d,wing([(7,10),(23,0),(46,-5),(63,-13),(54,-5),(45,0),(30,4)]),'#df9452')
        shape(d,wing([(0,27),(11,22),(26,22),(36,19),(28,25),(17,28)]),'#beccbc')
        line(d,wing([(4,-17),(25,-21),(48,-23),(67,-31)]),'#fffef2',3.6)
    star(d,112,66,47)
    if empty:
        alpha=im.getchannel('A')
        im=Image.new('RGBA',im.size,'#fff0c8')
        im.putalpha(alpha)
        im.paste('#6d4850',mask=alpha.filter(ImageFilter.MinFilter(23)))
        im.paste('#c49874',mask=alpha.filter(ImageFilter.MinFilter(43)))
        p=[(112+38*(.53 if i%2 else 1)*sin(i*pi/5),66-38*(.53 if i%2 else 1)*cos(i*pi/5)) for i in range(10)]
        shape(ImageDraw.Draw(im),p,'#815464','#ffe9bf',6.0)
    return paper(im)


def stamp(im,icon,x,y,w):
    h=w*icon.height/icon.width
    tile=icon.resize((round(w*S),round(h*S)),Image.Resampling.LANCZOS)
    im.alpha_composite(tile,(round((x-w*.5)*S),round((y-h*.5)*S)))


def glow(im,x,y,r,power):
    g=Image.new('RGBA',im.size,(255,233,106,0))
    d=ImageDraw.Draw(g)
    for pct,opacity in [(1,.2),(.72,.48),(.44,1)]:
        a,b=x*S,y*S
        z=r*S*pct
        d.ellipse((a-z,b-z,a+z,b+z),(255,233,106,int(255*opacity*power)))
    im.alpha_composite(g.filter(ImageFilter.GaussianBlur(S*r*.16)))


def idle(i):
    t=i*TAU/16
    im=Image.new('RGBA',(256*S,256*S))
    y=126-10*sin(t)
    glow(im,128,y,98,.69+.14*cos(t))
    stamp(im,emblem(.17*sin(2*t+.5)-.06),128,y,208)
    d=ImageDraw.Draw(im)
    for x,dy,delay in [(66,48,0),(181,-47,2.1),(222,16,4.2)]:
        s=max(0,cos(t-delay))**3
        if s>.035:glint(d,x,y+dy-6*s,3+11*s)
    return im


def burst(i):
    t=i/20
    im=Image.new('RGBA',(384*S,384*S))
    x,y=192,192
    z=1-(1-t)**5
    if t<.6:
        f=(1-t/.6)**1.4
        glow(im,x,y,90+z*37,f*.86)
        d=ImageDraw.Draw(im)
        r=24+z*105
        for delta,c,w in [(0,(234,139,45,int(f*235)),9),(-1,(255,255,217,int(f*255)),6)]:
            a=(r+delta)*S
            d.ellipse((x*S-a,y*S-a,x*S+a,y*S+a),outline=c,width=max(1,round(S*w*f)))
    d=ImageDraw.Draw(im)
    for k in range(16):
        a=k*TAU/16+.16*sin(7*k)
        r=(112+36*sin(k*1.7))*(.17+.83*z)
        u,v=x+cos(a)*r,y+sin(a)*r*.79-84*t+116*t*t
        f=min(1,4.0*(1-t))*(.83+.26*cos(k*2.9))
        if f<.04:continue
        if k%3==0:
            glint(d,u,v,(19+4*sin(14*t+k))*f)
        else:
            a+=t*(3+k%5)
            c=['#ffd84e','#fb8160','#71d5c5','#fff3ac'][k%4]
            poly=[(u+f*(p*cos(a)-q*sin(a)),v+f*(p*sin(a)+q*cos(a)))
                  for p,q in [(-6,-10),(6,-8),(6,10),(-6,8)]]
            shape(d,poly,c,'#9d503b',1.4*f)
            shape(d,poly[:3],'#fff0bc' if k%2 else '#fffadf')
    if t<.73:
        lift=126*(1-(1-t/.73)**7)
        k=min(1,(.73-t)*3.0)
        w=(112+25*sin(min(1,t*3.6)*pi))*k
        stamp(im,hero,192,192-lift,w)
        if t<.3:glint(d,x,192-lift,35*(1-t/.3),None)
    return im


def atlas(name,draw,rows,width):
    sheet=Image.new('RGBA',(width*4,width*rows))
    for i in range(rows*4):
        im=draw(i).resize((width,width),Image.Resampling.LANCZOS)
        sheet.paste(im,(i%4*width,i//4*width))
    sheet.save(OUT/(name+'.png'))


def chime(n,hz):
    rate=44100
    t=np.arange(int(.52*rate))/rate
    mix=np.zeros_like(t)
    for start,ratio,amp in [(0,1,.45),(.069,1.5,.33),(.145,2,.22 if n==3 else 0)]:
        s=np.maximum(t-start,0)
        phase=TAU*hz*ratio*s
        tone=np.sin(phase)+.28*np.sin(2.005*phase)*np.exp(-18*s)+.13*np.sin(3.94*phase)*np.exp(-32*s)
        mix+=amp*tone*np.exp(-10*s)*(1-np.exp(-440*s))
    mix*=np.clip((.52-t)/.045,0,1)
    with wave.open(str(OUT/f'Chime{n}.wav'),'wb') as stream:
        stream.setparams((1,2,rate,0,'NONE','not compressed'))
        stream.writeframes((np.clip(mix,-1,1)*32767).astype('<i2').tobytes())


if __name__=='__main__':
    hero=emblem()
    hero.resize((336,192),Image.Resampling.LANCZOS).save(OUT/'WingStar.png')
    emblem(empty=True).resize((336,192),Image.Resampling.LANCZOS).save(OUT/'WingSlot.png')
    atlas('Hover',idle,4,256)
    atlas('Pickup',burst,5,384)
    for n,hz in enumerate([659.26,783.99,1046.5],1):
        chime(n,hz)

