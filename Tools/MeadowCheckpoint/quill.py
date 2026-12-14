"""Standalone folded quill, trace and soft paper chime. Run at the project root with Pillow and NumPy."""
from pathlib import Path
from math import cos,sin,pi,tau
from random import Random
import sys,wave
import numpy as np
from PIL import Image,ImageDraw,ImageColor,ImageFilter,ImageChops

out=Path(sys.argv[1]) if len(sys.argv)>1 else Path('Assets/_WingIt/Art/Environment/MeadowCheckpoint')
out.mkdir(parents=True,exist_ok=True)
S=4

def path(*args):
    points=[]
    for p in args:
        if len(p)==2:
            points.append(p)
        else:
            a=points[-1]
            for t in np.arange(1,21)/20:
                u=1-t
                points.append(tuple(a[i]*u**3+3*p[i]*u*u*t+3*p[i+2]*u*t*t+p[i+4]*t**3 for i in range(2)))
    return [(round(x*S),round(y*S)) for x,y in points]

def edge(src,x,y):
    result=Image.new('L',src.size)
    result.paste(src,(round(x*S),round(y*S)))
    return result

def quill(gold):
    im=Image.new('RGBA',(192*S,256*S))
    def col(c):
        return ImageColor.getrgb('#'+c.split('/')[gold])
    def paper(c,*args,depth=0):
        p=path(*args)
        if depth:
            a=Image.new('L',im.size)
            ImageDraw.Draw(a).polygon(p,255)
            under=edge(a,depth,3*depth).filter(ImageFilter.GaussianBlur(2.6*depth*S))
            under=ImageChops.multiply(im.getchannel('A'),under).point(lambda x:x*.53)
            im.paste(col('474058/ae6127')+(255,),mask=under)
            im.paste(col('959095/c47a25')+(255,),mask=edge(a,.15*depth,1.4*depth))
        ImageDraw.Draw(im).polygon(p,col(c))
    # A paper nib, rolled on its long edge with a slit and a pinhole.
    paper('756964/955120',(29,236),(36,209),(52,189),(64,192),(61,207),(43,224),depth=.8)
    paper('d9c6aa/e9a739',(31,232),(38,210),(51,190),(63,192),(58,205),(42,221))
    paper('fff4d6/ffeca0',(31,232),(38,210),(51,190),(56,193),(44,210))
    paper('7e6d67/925322',(30,234),(43,209),(46,210))
    ImageDraw.Draw(im).ellipse((42*S,207*S,48*S,213*S),col('77625d/87421d'))
    # Long lower vane. Its negative spaces break the outer contour.
    tip=(163,16)
    paper('b0a99c/eaae43',tip,(155,32,160,61,150,85),(137,94),(150,89),
          (147,113,127,130,111,137),(131,132),(126,149,103,163,82,165),
          (100,166),(93,175,80,183,64,181),(73,186),(64,190,55,187,52,182),(78,107),depth=1.1)
    paper('e4e1d7/ffdc75',tip,(151,36,160,67,149,83),(126,98),(147,92),
          (143,115,116,135,98,140),(127,134),(118,151,91,164,72,163),
          (95,167),(85,178,70,183,54,178),(83,109))
    paper('faf6eb/fff3c9',tip,(158,31,148,53,129,72),(98,121),(133,87,144,74,154,49))
    paper('c4c2be/e6a03d',(133,65),(152,54),(125,86),(96,123))
    paper('f8f7ef/fff2b6',(150,61),(143,92,118,86,94,125),(124,82))
    paper('c0bfbc/eeb24b',(146,95),(133,123,94,114,79,150),(105,110))
    paper('fffdf5/fff1af',(146,92),(138,111,102,115,85,143),(109,104),(129,98))
    paper('d0cec8/eeb34d',(118,131),(105,133,92,132,82,144),(74,157))
    paper('fffdf3/fff0ad',(126,134),(114,151,92,144,69,165),(84,145))
    paper('eeeae3/ffce69',(94,167),(81,171),(60,169),(58,177),(68,181),(82,176))
    paper('b5b3ae/d89741',(154,35),(132,90,91,150,66,177),(58,181),(69,145))
    # Overlapping cut sections on the sunlit half. One turned edge per section.
    paper('e1dfdb/ffda6d',tip,(117,23,84,47,70,75),(74,90),(66,82),
          (56,95,47,116,49,138),(60,129),(44,148,43,162,50,174),
          (53,166),(52,174,52,181,58,185),(87,143),(135,75),depth=.77)
    paper('fefdf8/fff6d1',tip,(115,26,84,50,72,74),(76,98),(65,85),
          (52,107,49,119,51,135),(61,123),(67,118),(48,147,44,160,51,171),
          (56,158),(58,180),(84,139),(136,69))
    paper('e4e3df/ffe6a1',(160,18),(117,33,91,70,80,109),(77,84),(102,46))
    paper('fdfdf9/fff5d4',(161,17),(125,31,96,48,85,82),(106,63),(137,45))
    paper('d9d9d5/ffcf79',(162,17),(129,41,112,63,94,104),(102,69),(136,37))
    paper('ffffff/fff6d8',(152,24),(109,44,94,76,91,105),(106,74),(127,49))
    paper('e6e3dd/ffda75',(73,77),(80,105),(78,121),(70,96))
    paper('ffffff/fff9da',(65,86),(60,119,69,126,65,151),(80,124),(75,99))
    paper('d2d0c8/f3bf5e',(51,135),(68,110),(64,89),(66,119))
    paper('f4f5ef/ffe5a0',(51,170),(50,151,63,135,66,126),(58,158))
    paper('d8d6cd/e9a647',(55,167),(64,132,82,98,101,83),(122,61),(83,136),(58,183))
    # Tapered ridge with two paper faces and a narrow, warm reflected edge.
    paper('aea08b/c78335',(45,200),(66,146,104,75,163,16),(112,87,79,136,57,201),depth=.74)
    paper('e6d5b5/fbc450',(46,199),(69,149,100,82,162,17),(111,87,79,134,54,200))
    paper('fffdfa/ffef9d',(46,198),(67,150,104,77,161,18),(106,82,77,143,50,199))
    paper('c8b58f/c88426',(44,199),(49,188),(62,193),(57,205),depth=.55)
    paper('fff5d9/fff1b3',(44,198),(49,188),(55,190),(50,201))
    paper('e9d6b7/e5a334',(57,191),(62,193),(57,204),(52,202))
    # Pulp stays fixed to the paper through all colour changes.
    tip_cut=ImageDraw.Draw(im)
    for coords in [[(58,139),(80,110),(57,128),(42,144)],[(61,71),(84,96),(71,59)],[(133,85),(164,72),(161,63)],[(155,110),(107,138),(135,133)],[(74,170),(109,169),(103,161)]]:
        tip_cut.polygon(path(*coords),fill=(0,0,0,0))
    # Offset the hand-cut sections into a long, gently swept plume.
    yy,xx=np.indices((im.height,im.width),dtype='f')/S
    sweep=-12*np.sin(np.clip((yy-16)/178,0,1)*pi)
    sweep+=8*np.maximum(0,1-yy/84)**2
    pixels=np.array(im)
    pick=np.clip(np.rint((xx-sweep)*S).astype(int),0,im.width-1)
    im=Image.fromarray(pixels[np.arange(im.height)[:,None],pick])
    small=im.resize((192,256),Image.Resampling.LANCZOS)
    rng=np.random.default_rng(174)
    f=np.zeros((256,192),np.float32)
    for period,amp in [(24,3),(12,3),(6,4),(3,4),(1,6.5)]:
        n=rng.normal(0,amp,(256//period+1,192//period+1)).astype('f')
        f+=np.array(Image.fromarray(n).resize((192,256),Image.Resampling.BICUBIC))
    fiber=Image.new('L',small.size,128)
    d=ImageDraw.Draw(fiber)
    r=Random(32)
    for i in range(2000):
        x,y=r.randrange(192),r.randrange(256)
        a=r.uniform(-2.2,.46)
        l=r.uniform(1,9)
        d.line((x,y,x+l*cos(a),y+l*sin(a)),r.randrange(96,158))
    f+=np.asarray(fiber,dtype='f')-128
    ar=np.asarray(small).copy()
    ar[:,:,:3]=np.clip(ar[:,:,:3]+f[:,:,None],0,255)
    small=Image.fromarray(ar)
    alpha=small.getchannel('A')
    # Coloured paper edge and a close, soft shadow for pale backgrounds.
    back=Image.new('RGBA',small.size)
    for dx,dy,radius,opacity in [(2,4,4.6,.37),(.6,1.6,1.55,.57),(0,0,1,.6)]:
        l=Image.new('RGBA',small.size,col('54505b/955629'))
        mask=edge(alpha.filter(ImageFilter.MaxFilter(5)),dx/S,dy/S)
        l.putalpha(mask.filter(ImageFilter.GaussianBlur(radius)).point(lambda x:x*opacity))
        back.alpha_composite(l)
    back.alpha_composite(small)
    return back

white,ivory=quill(0),quill(1)
sheet=Image.new('RGBA',(192*4,256*4))
for i in range(16):
    sheet.paste(Image.blend(white,ivory,i/15),((i%4)*192,(i//4)*256))
sheet.save(out/'FoldedQuill.png')

def smooth(t):
    t=min(1,max(0,t))
    return t*t*(3-2*t)

def trace(t):
    a=Image.new('RGBA',(192*S,192*S))
    draw=ImageDraw.Draw(a)
    def shape(color,alpha,*p):
        draw.polygon(path(*p),ImageColor.getrgb(color)+(round(255*min(1,max(alpha,0))),))
    def glint(x,y,r,v):
        for k,c in [(1,'#ffb839'),(.73,'#fffce2')]:
            s=r*k
            shape(c,v,*[(x+s*i,y+s*j) for i,j in [(0,-1),(.18,-.2),(.8,0),(.19,.22),(0,1),(-.18,.19),(-.8,0),(-.14,-.17)]])
    if t is None:
        glint(96,96,11,.98)
    else:
        # Trailing arcs follow the two ends, tapering to a hairline.
        for sign,radius,start,w in [(1,65,-1.0,2.65),(-1,61,-1.0,1.35),(1,69,-1.0,.73)]:
            prev=None
            for i in range(42):
                d=i/41
                u=t-.158*(1-d)
                theta=start+tau*smooth((u-.075)/.79)
                slope=sin(theta)
                rad=radius*sign
                x,y=96+rad*cos(theta),96+rad*slope
                fade=(smooth((u-.065)*5)*smooth((.96-t)*6))**.6
                k=w*(.06+.94*d)*fade
                pair=((x+k*cos(theta),y+k*slope),(x-k*cos(theta),y-k*slope))
                if prev is not None:
                    shape('#ffcb52' if w<2 or d<.55 else '#fff4a9',d*.88*fade,*prev,*pair[::-1])
                prev=pair
        for i in range(13):
            r=Random(27+i)
            start=.12+r.random()*.46
            u=(t-start)/(.32+.12*r.random())
            if not 0<u<1:continue
            theta=i*2.4
            radius=42+39*(1-(1-u)**2)
            x=96+radius*cos(theta)
            y=96+.82*radius*sin(theta)+24*u*u-11*u
            k=sin(pi*u)**.72
            if i%4==0:
                glint(x,y,k*7,k)
            else:
                angle=theta+u*4.5
                pts=[(x+k*(a*cos(angle)-b*sin(angle)),y+k*(b*cos(angle)+a*sin(angle))) for a,b in [(-2.6,-4),(1,-3.5),(3,1),(-1,4.8)]]
                shape('#ffbd3e',k,*pts)
                shape('#fffade',k,*pts[:3])
    return a.resize((192,192),Image.Resampling.LANCZOS)

fx=Image.new('RGBA',(1152,1152))
for j in range(36):
    fx.paste(trace(j/34 if j<35 else None),((j%6)*192,(j//6)*192))
fx.save(out/'QuillTrace.png')

# A breath of paper, ascending felted tones, then a quiet overtone on settling.
rate=44100
t=np.arange(int(rate*1.64))/rate
rng=np.random.default_rng(610)
air=rng.normal(size=len(t))
air=np.convolve(air,np.hanning(13)/6,mode='same')-np.convolve(air,np.hanning(39)/19,mode='same')
audio=air*(.09*np.exp(-((t-.12)/.09)**2)+.06*np.exp(-((t-.55)/.23)**2))
for onset,hz,amp in [(0,523.25,.51),(.167,783.99,.35),(.37,987.77,.23),(.61,1318.51,.21),(.86,1567.98,.11)]:
    u=np.maximum(0,t-onset)
    p=tau*hz*u
    tone=np.sin(p)+.15*np.sin(p*2.006)*np.exp(-6*u)+.06*np.sin(p*3.12)*np.exp(-13*u)
    audio+=tone*amp*(1-np.exp(-115*u))*np.exp(-4.5*u)
audio*=np.clip(t/.014,0,1)*np.clip((1.64-t)/.19,0,1)
with wave.open(str(out/'QuillLift.wav'),'wb') as f:
    f.setparams((1,2,rate,0,'NONE','not compressed'))
    f.writeframes((audio/max(abs(audio))*22100).astype('<i2').tobytes())
