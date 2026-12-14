"""Bake a rolled paper flag, fixed post and paper rustle. Python 3, NumPy and Pillow."""
from math import pi,tau,sin,cos,exp
from pathlib import Path
from random import Random
import sys,wave
import numpy as np
from PIL import Image,ImageDraw,ImageFilter,ImageChops,ImageColor

out=Path(sys.argv[1]) if len(sys.argv)>1 else Path("Assets/_WingIt/Art/Environment/MeadowCheckpoint")
out.mkdir(exist_ok=True,parents=True)
S=3
L,H=143,88
AXIS=54
def sat(x):return min(1,max(0,x))
def ease(t):
    t=sat(t)
    return t*t*(3-2*t)
def sheet(w=256,h=256):
    return Image.new('RGBA',(w*S,h*S))
def pts(p):
    return [(round(x*S),round(y*S)) for x,y in p]
def poly(im,c,*p):
    ImageDraw.Draw(im).polygon(pts(p),c)
def line(im,c,w,*p):
    ImageDraw.Draw(im).line(pts(p),c,width=max(1,round(w*S)),joint='curve')
def disk(im,c,x,y,r,h=None):
    b=h if h else r
    ImageDraw.Draw(im).ellipse(pts([(x-r,y-b),(x+r,y+b)]),c)
def grain(im,seed):
    h,w=im.height,im.width
    rng=np.random.default_rng(seed)
    field=np.zeros((h,w),np.float32)
    for length,amp in [(57,3.8),(23,4),(10,3.3),(5,4),(2,5),(1,6)]:
        noise=rng.normal(0,amp,(h//length+1,w//length+1)).astype('f')
        field+=np.asarray(Image.fromarray(noise).resize(im.size,Image.Resampling.BICUBIC))
    d=Image.new('L',im.size,128)
    g=ImageDraw.Draw(d)
    r=Random(seed)
    for _ in range(h*w//73):
        x,y=r.randrange(w),r.randrange(h)
        a=r.random()*pi
        l=r.uniform(2,17)
        g.line((x,y,x+cos(a)*l,y+sin(a)*l*.73),r.randrange(97,157),r.choice([1,2]))
    field+=np.asarray(d,dtype='f')-128
    rgba=np.array(im)
    rgba[:,:,:3]=np.clip(rgba[:,:,:3]+field[:,:,None]*[1,.94,.8],0,255)
    return Image.fromarray(rgba)

def finish(im,edge,cast):
    a=im.getchannel('A')
    result=sheet()
    for radius,dx,dy,strength,color,spread in [(3,1.6,3.8,.34,'#532b31',1),(.72,0,1.6,.9,edge,1.25),(.65,0,0,.58,cast,.9)]:
        shade=Image.new('RGBA',im.size,color)
        mask=a.filter(ImageFilter.MaxFilter(2*round(spread*S)+1))
        shade.putalpha(mask.filter(ImageFilter.GaussianBlur(radius*S)).point(lambda x:x*strength))
        result.alpha_composite(shade,pts([(dx,dy)])[0])
    result.alpha_composite(im)
    return result.resize((256,256),Image.Resampling.LANCZOS)

def post():
    a=sheet()
    # A single matte strip of folded kraft paper, lit from the upper left.
    poly(a,'#885137',(122,22),(124,19),(132,19),(134,22),(134,250),(122,250))
    poly(a,'#bd7950',(122,22),(131,21),(131,248),(122,248))
    poly(a,'#dfa26c',(122,22),(126,22),(125,238),(122,248))
    poly(a,'#f1c58b',(122,22),(124,19),(132,19),(134,22))
    line(a,'#a56541',1,(130,148),(129,188),(130,209))
    line(a,'#80482c',1.4,(122,127),(133,127))
    return finish(grain(a,151),'#78492f','#805239')

def stock():
    base=sheet(L,H)
    poly(base,'#297d79',(0,0),(L,0),(L,H),(0,H))
    # Barely visible turned edge, no printed surround.
    poly(base,'#398d86',(0,0),(L,0),(L,4),(0,2))
    poly(base,'#286969',(0,H-2),(L,H-4),(L,H),(0,H))
    back=grain(base,94)
    # An inset of folded ivory paper.
    mark=[(40,44),(49,35),(65,50),(94,20),(104,29),(65,68)]
    poly(base,'#185957',*[(u+1,v+3) for u,v in mark])
    poly(base,'#fff5d9',*mark)
    poly(base,'#e8dabe',mark[0],mark[1],mark[2],mark[5])
    poly(base,'#fffbeb',mark[2],mark[3],mark[4],(65,54))
    return np.asarray(grain(base,94)),np.asarray(back)

FRONT,BACK=stock()
def release(t):
    # Constant stock length. The remaining arc is wound about a vertical axis;
    # its radius decreases with each released layer. Sample both faces in depth order.
    p=ease((t-.055)/.66)
    c=L*p
    radius=12+7*(1-p)**.66
    bounce=sin(17*(t-.67))*exp(-9*max(0,t-.67))*ease((t-.58)/.09)*(1-ease((t-.88)/.12))
    w=256*S
    x=np.arange(w)/S-AXIS
    h=np.arange(152*S)[:,None]/S-76+H/2
    result=np.zeros((len(h),w,4),np.uint8)
    def wave(u):
        q=u/L
        return p*(-4.2*np.sin(tau*q+.17)+1.2+2*np.sin(3*pi*q)*q)+q*(8*bounce-9*sin(pi*p))
    def face(u,valid,z,shade,source):
        # Projected depth changes the curl's visible underside and the grain direction.
        v=h-wave(np.minimum(u,c))-z
        uv=np.maximum(0,u)
        deckle=.38*np.sin(uv*.51)+.24*np.sin(uv*2.2)
        end=L-15*np.maximum(0,1-np.abs(v-H/2)/(H*.5))**1.22
        visible=valid&(u<end)&(v>=deckle)&(v<=H+deckle)
        iy,ix=np.nonzero(visible)
        if not len(ix):return
        uu=uv[ix]
        vv=v[iy,ix]
        raw=source[np.clip((vv*S).astype(int),0,H*S-1),np.clip((uu*S).astype(int),0,L*S-1),:3]
        crease=2.6*np.sin(uu*.4+vv*.19)+1.2*np.sin(uu*.15-vv*.15)
        lip=np.where(vv<1.9,18,np.where((vv>H-2)|(u[ix]>end[iy,ix]-2),-24,0))
        values=raw*shade[ix,None]+(lip+crease)[:,None]
        result[iy,ix,:3]=np.clip(values,0,255)
        result[iy,ix,3]=255

    # The exposed part stays anchored. No scaling of the paper or the check mark.
    u=x+np.maximum(x,0)*.017*(1-p)
    folds=1+.048*np.cos(tau*u/L+.6)-.083*np.exp(-((u-108)/21)**2)
    folds-=.17*np.exp(-((x-1)/6)**2)+.24*np.exp(-((x-c+radius*.72)/10)**2)*sat((L-c)/44)
    face(u,(x>=-6)&(u<=c+.3),0,folds,FRONT)
    if c<L:
        f=(x-c)/radius
        a=np.arcsin(np.clip(f,-1,1))
        inside=np.abs(f)<=1
        u1=c+radius*a
        z=-radius*.245*(1-np.cos(a))
        face(u1,inside&(f>=0),z,1-.38*f**2,FRONT)
        u2=c+radius*(pi-a)
        lit=.71+.32*np.cos(a)-.21*np.sin(a)+.065*np.sin(3*a+1.3)
        face(u2,inside,-.275*radius*(1+np.cos(a)),lit,BACK)
    im=sheet()
    im.paste(Image.fromarray(result),(0,52*S))
    # The lower rim reveals successive turns of stock beneath the front face.
    if c<L:
        q=min(2.6*pi,(L-c)/radius)
        cx=AXIS+c
        cy=128+H/2+wave(c)-.265*radius
        if q>pi:
            r=radius*ease((q-pi)/(pi*.57))
            disk(im,'#164a48',cx,cy,r,.276*r)
            disk(im,'#276661',cx-.65,cy+.6,r*.84,.221*r)
            v=np.linspace(0,pi*3.45,84)
            spiral=[(cx+r*(.86-.057*a)*cos(a),cy+.26*r*(.86-.057*a)*sin(a)) for a in v]
            line(im,'#a4cec0',1.6,*spiral)
            disk(im,'#163b39',cx,cy,r*.24,r*.098)
        arr=np.linspace(0,min(q,1.5*pi),80)
        rim=[(cx+radius*sin(b),cy+.264*radius*cos(b)) for b in arr]
        line(im,'#134e4d',3.6,*rim)
        line(im,'#9cc6ac',1.65,*rim)
        if c<7:
            # The shaft passes through the roll while it is still tied.
            poly(im,'#9a5529',(AXIS-6,cy),(AXIS+6,cy),(AXIS+6,cy+6),(AXIS-6,cy+6))
            poly(im,'#e9a457',(AXIS-5,cy),(AXIS,cy),(AXIS,cy+6),(AXIS-5,cy+6))
    art=finish(im,'#245e57','#305953')
    # A handful of small torn paper chips.
    if 0<t<1:
        fx=sheet()
        for j in range(6):
            r=Random(j+87)
            u=(t-r.uniform(.13,.53))/.45
            if not 0<u<1: continue
            x=AXIS+12+j*23+16*sin(u*3+j)
            y=128+(1 if j%2 else -1)*(38+sin(u*pi)*(27+15*r.random()))+22*u*u
            size=sin(u*pi)**.82
            a=u*4+j
            dots=[(x+size*(i*cos(a)-v*sin(a)),y+size*(i*sin(a)+v*cos(a))) for i,v in [(-3,-5),(3,-3),(3,3),(-2,6)]]
            poly(fx,'#e6c088' if j%2 else '#3b8e81',*dots)
            poly(fx,'#fff5d4',*dots[:3])
        art.alpha_composite(fx.resize(art.size,Image.Resampling.LANCZOS))
    return art

def rustle():
    sr=44100
    t=np.arange(round(sr*1.45))/sr
    rng=np.random.default_rng(327)
    n=rng.normal(0,1,len(t))
    def blur(w):
        a=np.hanning(w)
        return np.convolve(n,a/a.sum(),mode='same')
    air=(blur(8)-blur(55))
    y=air*(.28*np.exp(-((t-.32)/.185)**2)+.2*np.exp(-((t-.61)/.05)**2))
    for _ in range(160):
        dt=t-rng.uniform(.04,.63)
        y+=air*np.exp(-(dt/rng.uniform(.001,.007))**2)*rng.uniform(.013,.09)
    for start,hz,amp in [(.02,392,.27),(.32,587.33,.16),(.56,783.99,.19)]:
        u=np.maximum(0,t-start)
        a=tau*hz*u
        y+=amp*(np.sin(a)+.17*np.sin(a*2.012)*np.exp(-u*13))*(1-np.exp(-145*u))*np.exp(-u*5)
    y*=np.clip(t/.02,0,1)*np.clip((1.45-t)/.17,0,1)
    with wave.open(str(out/'PaperRelease.wav'),'wb') as f:
        f.setparams((1,2,sr,0,'NONE','not compressed'))
        f.writeframes((y/max(abs(y))*19000).astype('<i2').tobytes())

if __name__=="__main__":
    rustle()
    atlas=Image.new('RGBA',(2048,1536))
    atlas.paste(post(),(0,0))
    for i in range(1,48):
        atlas.paste(release((i-1)/46),((i%8)*256,(i//8)*256))
    atlas.save(out/'WindPaper.png')
