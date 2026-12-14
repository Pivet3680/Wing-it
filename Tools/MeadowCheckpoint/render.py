"""Render the folded pennant, paper bird and short checkpoint cadence."""
import math as m
import wave
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw

OUT=Path(__file__).resolve().parents[2]/'Assets/_WingIt/Art/Environment/MeadowCheckpoint'
OUT.mkdir(exist_ok=True, parents=True)
S=4
ink='#502c35'
cream='#fff3c6'
gold='#ffbf36'
def pts(p):
    return [(round(x*S),round(y*S)) for x,y in p]
def line(p,c,w):
    d.line(pts(p),fill=c,width=round(w*S),joint='curve')
    for x,y in pts(p):
        r=w*S*.46
        d.ellipse((x-r,y-r,x+r,y+r),fill=c)
def poly(p,c,edge=None,w=1):
    d.polygon(pts(p),c)
    if edge: line(p+[p[0]],edge,w)
def texture(im):
    a=np.array(im.resize((im.width//S,im.height//S),Image.Resampling.LANCZOS))
    rng=np.random.default_rng(51)
    h,w=a.shape[:2]
    s=rng.normal(0,5,(h,w))
    for scale in [4,12]:
        s+=np.asarray(Image.fromarray(rng.normal(0,4,(h//scale,w//scale)).astype('f')).resize((w,h),Image.Resampling.BICUBIC))
    a[:,:,:3]=np.clip(a[:,:,:3]+s[:,:,None],0,255)
    return Image.fromarray(a)
def sparkle(x,y,r):
    poly([(x+u*r,y+v*r) for u,v in [(0,-1),(.24,-.23),(.86,0),(.24,.23),(0,1),(-.24,.23),(-.86,0),(-.24,-.23)]],'#fffddd','#e99126',r*.19)
im=Image.new('RGBA',(64*S,256*S));d=ImageDraw.Draw(im)
# Brass-capped timber with twine and folded grass.
poly([(25,24),(39,24),(40,241),(25,241)],'#b06237',ink,4.5)
poly([(26,26),(34,26),(32,237),(26,237)],'#f6b969')
line([(26,28),(26,226)],'#ffe19c',2.3)
line([(36,81),(35,137),(37,159)],'#8b4433',1.7)
poly([(32,4),(47,19),(32,35),(17,19)],gold,ink,4)
poly([(19,19),(32,6),(32,19)],'#fff3aa')
poly([(44,19),(32,33),(32,19)],'#d77627')
poly([(20,32),(44,32),(42,41),(22,41)],'#aa5b31',ink,3)
line([(23,34),(40,34)],'#ffe3a2',3)
for y in [200,209]:
    poly([(21,y),(43,y-4),(43,y+4),(21,y+9)],'#f3c383','#703b32',3)
poly([(15,254),(17,222),(45,217),(50,254)],'#a35a36',ink,4)
poly([(17,235),(18,223),(43,219),(41,229)],'#e3924c')
for side,x,y in [(-1,5,221),(1,60,225),(-1,14,235)]:
    u=32+side*6
    poly([(u,253),(x+side*2,y+12),(x,y),(u,234)],'#8eae3c','#4a4b25',2)
    poly([(u,253),(x,y),(u,234)],'#c7d753')
texture(im).save(OUT/'Waypost.png')

def bird(t):
    a=1-(1-t)**2
    x=123+71*a
    y=123-98*a+13*a*a
    s=min(1,t*7,(1-t)*4)
    tilt=m.sin(4*m.pi*t)
    def part(p,c,edge=None,w=1):
        poly([(x+s*u,y+s*v) for u,v in p],c,edge,s*w)
    part([(-13,1),(-29,-12),(-17,6),(-27,13),(-4,9)],'#ffdf83',ink,2.5)
    part([(0,0),(13,-19-13*tilt),(15,-3),(7,5)],'#ffd389',ink,2)
    part([(-21,4),(4,-2),(12,-10),(19,-7),(25,-4),(17,0),(9,10),(-3,11)],'#fff7ce',ink,2.8)
    part([(17,-7),(25,-4),(17,-2)],'#f4972e')
    part([(11,-6),(14,-6),(14,-3),(11,-3)],ink)
    part([(3,5),(-10,-15-14*tilt),(-27,-20-15*tilt),(-17,2),(-6,8)],'#fffef0','#874426',2.5)
    part([(-26,-19-15*tilt),(-6,7),(2,5)],'#ffcf68')
def art(i):
    global d
    im=Image.new('RGBA',(256*S,256*S));d=ImageDraw.Draw(im)
    burst=i>=16
    t=(i-16)/20 if burst else 0
    phase=(i%8)/8*m.tau if not burst else 2*m.tau*t
    active=i>=8 and (not burst or i>=18)
    pop=1+.20*m.sin(min(1,t*2.4)*m.pi) if burst else 1
    width=(1 if active else .89)*pop
    if burst:width*=1-.68*m.exp(-((t-.092)/.052)**2)
    lift=9*m.sin(min(t*2,1)*m.pi) if burst else 0
    # Flagpole is at (93,128). The seam stays pinned as the free end undulates.
    def cloth(p):
        return [(94+u*width,122+(0 if active else 13)-lift+v*pop+
                 u*.08*m.sin(phase+u*.065)+(.09*u if not active else 0)) for u,v in p]
    if active:
        for v,l in [(16,66),(24,46)]:
            poly(cloth([(6,v-8),(l,v+9),(l-9,v+12),(l-3,v+20),(4,v+3)]),'#e49027',ink,3)
            poly(cloth([(6,v-7),(l-2,v+9),(l-10,v+11),(4,v)]),'#ffdc60')
    base='#15bb85' if active else '#ed6343'
    dark='#11716a' if active else '#b83938'
    pale='#70e9a1' if active else '#ff9856'
    outline=[(0,-26),(26,-29),(57,-25),(86,-28),(72,-2),(87,25),(57,28),(27,23),(0,26)]
    poly(cloth(outline),base,ink,4)
    poly(cloth([(50,-25),(84,-27),(70,-2),(85,24),(55,26),(63,7)]),dark)
    poly(cloth([(1,-24),(26,-27),(55,-23),(49,-17),(26,-20),(1,-16)]),pale)
    poly(cloth([(2,16),(28,14),(56,19),(84,23),(57,26),(27,21),(2,24)]),dark)
    line(cloth([(3,-23),(26,-26),(56,-22),(81,-25)]),cream,2.3)
    line(cloth([(2,22),(27,19),(56,24),(81,21)]),'#ffdf85',2.5)
    if active:
        tick=[(14,-1),(22,-8),(32,2),(50,-18),(57,-11),(33,16)]
        poly(cloth(tick),'#fffbd7','#10594d',3.7)
        line(cloth([(21,-5),(32,6),(50,-14)]),'#ffffff',2.4)
    else:
        wing=[(14,0),(20,-9),(36,-12),(55,-19),(51,-7),(45,-3),(49,-3),(40,6),(33,7),(37,9),(23,14),(15,10)]
        poly(cloth(wing),cream,'#87322f',3.5)
        poly(cloth([(16,1),(23,-7),(46,-13),(35,-6)]),'#ffffff')
        line(cloth([(23,5),(40,-2)]),'#e09842',3)
    for v in [-20,18]:
        poly(cloth([(-6,v-3),(6,v-4),(7,v+3),(-6,v+4)]),gold,ink,2.6)
    if burst:
        for j in range(17):
            a=j*2.4
            r=(58+(j%5)*10)*(1-(1-t)**3)
            x=126+m.cos(a)*r
            y=126+m.sin(a)*r*.77-108*t+125*t*t
            k=min(1,8*t,4*(1-t))
            if k<=0:continue
            if j%3==0:sparkle(x,y,k*(7+j%4))
            else:
                a+=t*(6+j%4)
                p=[(x+k*(u*m.cos(a)-v*m.sin(a)),y+k*(u*m.sin(a)+v*m.cos(a))) for u,v in [(-3,-6),(4,-4),(3,6),(-3,5)]]
                poly(p,[gold,'#ff7954','#67fac2',cream][j%4],'#843c30',k)
                poly(p[:3],cream)
        if t>.05:bird((t-.05)/.95)
    return texture(im)
sheet=Image.new('RGBA',(1536,1536))
for i in range(36):
    sheet.paste(art(i),(i%6*256,i//6*256))
sheet.save(OUT/'Pennant.png')
rate=44100
t=np.arange(int(rate*.78))/rate
a=np.zeros_like(t)
for start,hz,amp in [(0,392,.43),(.087,493.88,.34),(.177,659.26,.37),(.28,987.77,.23)]:
    u=np.maximum(0,t-start)
    p=u*m.tau*hz
    a+=amp*(np.sin(p)+.26*np.sin(p*2.01)*np.exp(-u*12)+.12*np.sin(p*3.003))*np.exp(-u*8)*(1-np.exp(-u*295))
noise=np.random.default_rng(42).normal(size=len(a))
a+=.045*np.diff(noise,prepend=0)*np.exp(-((t-.093)/.048)**2)
a*=np.minimum(1,(.78-t)/.08)
with wave.open(str(OUT/'TakeFlight.wav'),'wb') as w:
    w.setparams((1,2,rate,0,'NONE','not compressed'))
    w.writeframes((a/max(abs(a))*24400).astype('<i2').tobytes())

