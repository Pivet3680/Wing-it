"""Bake gameplay and UI sprites from the original quill, preserving the pickup component."""
from pathlib import Path
from math import sin,cos,pi,tau
from random import Random
import sys,wave
import numpy as np
from PIL import Image,ImageDraw,ImageFilter,ImageChops,ImageEnhance

art=Path(__file__).resolve().parents[2]/'Assets/_WingIt/Art'
original=art/'Environment/MeadowCheckpoint'
out=Path(sys.argv[1]) if len(sys.argv)>1 else art/'Items/PaperQuill'
out.mkdir(exist_ok=True,parents=True)
# Last (ivory and gold) frame of the original 4 by 4 quill sheet.
quill=Image.open(original/'FoldedQuill.png').convert('RGBA').crop((576,768,768,1024))
quill=ImageEnhance.Color(quill).enhance(1.12)
mask=quill.getchannel('A').point(lambda x:min(255,max(0,3*(x-86))))
def layer(c,a):
    im=Image.new('RGBA',a.size,c)
    im.putalpha(a)
    return im

# A warm cut edge separates the pale fibres from the sky at camera scale.
full=layer('#85451d',mask.filter(ImageFilter.MaxFilter(13)))
full.alpha_composite(quill)
empty=layer('#fff3cb',mask.filter(ImageFilter.MaxFilter(19)))
empty.alpha_composite(layer('#674152',mask.filter(ImageFilter.MaxFilter(7))))
empty.alpha_composite(layer('#997071',mask.filter(ImageFilter.MinFilter(7))))
ImageDraw.Draw(empty).line([(46,211),(78,135),(99,97),(137,48)],fill='#e2be9b',width=6,joint='curve')
S=3
def stamp(im,source,x,y,size,angle):
    tile=source.rotate(angle,Image.Resampling.BICUBIC,expand=True)
    box=tile.getchannel('A').point(lambda p:255 if p>22 else 0).getbbox()
    tile=tile.crop(box)
    tile=tile.resize((max(1,round(S*size*tile.width/tile.height)),max(1,round(S*size))),Image.Resampling.LANCZOS)
    im.alpha_composite(tile,(round(S*x-tile.width/2),round(S*y-tile.height/2)))

def halo(im,x,y,r,power):
    a=Image.new('L',im.size)
    b=r*S*.58
    ImageDraw.Draw(a).ellipse((x*S-b,y*S-b,x*S+b,y*S+b),round(180*power))
    im.alpha_composite(layer('#ffdb6a',a.filter(ImageFilter.GaussianBlur(r*S*.34))))

def shape(d,pts,color):
    d.polygon([(int(x*S),int(y*S)) for x,y in pts],color)
def gleam(d,x,y,r):
    for k,c in [(1,'#e39329'),(.75,'#fffde3')]:
        shape(d,[(x+r*k*u,y+r*k*v) for u,v in [(0,-1),(.2,-.24),(.82,0),(.2,.2),(0,1),(-.24,.2),(-.82,0),(-.23,-.21)]],c)

def draw(i):
    im=Image.new('RGBA',(192*S,192*S))
    if i<24:
        a=i/24*tau
        y=96-6.4*sin(a)
        halo(im,96,y,63,.59+.08*sin(a))
        stamp(im,full,96,y,87,-10+4.5*sin(a-.63))
        d=ImageDraw.Draw(im)
        for x,dy,phase in [(60,-24,0),(127,25,2.16),(143,-36,4.18)]:
            k=max(0,cos(a-phase))**4
            if k>.02:gleam(d,x,y+dy-k*5,10*k)
    elif i<45:
        t=(i-24)/20
        z=1-(1-t)**4
        halo(im,96,96,78,(1-t)**2)
        d=ImageDraw.Draw(im)
        # A handwritten flick and a fan of paper slivers.
        for j in range(2):
            f=min(1,t*2.4)
            trail=[]
            for s in np.linspace(max(0,f-1.2*(1-t)),f,28):
                trail.append((S*(67+69*s+16*sin(s*pi)+j*5),S*(122-74*s+12*sin(s*tau)+8*j)))
            d.line(trail,fill=('#fff9da','#ffcb53')[j],width=max(1,int(4*S*(1-t)**2)))
        for n in range(13):
            r=Random(80+n)
            a=n*2.4
            k=sin(t*pi)**.65
            length=z*r.uniform(54,83)
            x,y=96+length*cos(a),96+.78*length*sin(a)-66*t+80*t*t
            if n%3==0:gleam(d,x,y,k*10)
            else:
                b=a+t*5
                p=[(x+k*(u*cos(b)-v*sin(b)),y+k*(u*sin(b)+v*cos(b))) for u,v in [(-2,-6),(3,-4),(2,4),(-2,6)]]
                shape(d,p,'#e99f34' if n%2 else '#e8c983')
                shape(d,p[:3],'#fff7cc')
        if t<.78:
            s=t/.78
            size=(87+14*sin(pi*min(1,s*2.1)))*(1-s**1.7)
            stamp(im,full,96+13*sin(s*pi),96-62*s,size,-10+24*sin(s*pi))
            if s>.35:gleam(d,102,92-56*s,12*sin(s*pi))
    else:
        stamp(im,full if i==45 else empty,96,96,160,-14)
    return im.resize((192,192),Image.Resampling.LANCZOS)

atlas=Image.new('RGBA',(8*192,6*192))
for i in range(47):
    atlas.paste(draw(i),(i%8*192,i//8*192))
atlas.save(out/'QuillPickup.png')

def read(path):
    with wave.open(str(path),'rb') as stream:
        assert stream.getnchannels()==1 and stream.getframerate()==44100
        return np.frombuffer(stream.readframes(stream.getnframes()),dtype='<i2').astype(float)
air=read(original/'QuillLift.wav')
for i in range(1,4):
    note=read(art/'Items/WingStar'/f'Chime{i}.wav')
    t=np.arange(len(note))/44100
    # Keep the three rising pickup pitches, soften the attack with the original quill sound.
    mix=note*.81+air[:len(note)]*.21*np.exp(-5*t)
    mix*=np.clip((t[-1]-t)/.05,0,1)
    with wave.open(str(out/f'Lift{i}.wav'),'wb') as w:
        w.setparams((1,2,44100,0,'NONE','not compressed'))
        w.writeframes(np.clip(mix,-32767,32767).astype('<i2').tobytes())
