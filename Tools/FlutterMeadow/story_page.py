"""초원 이야기의 마지막 장. 프로젝트 루트에서 python -B Tools/FlutterMeadow/story_page.py"""
from pathlib import Path
from math import pi, sin, cos
import wave
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops
import meadow as m
import scenery as s

OUT=Path("Assets/_WingIt/Art/Environment/StoryPage")
OUT.mkdir(parents=True,exist_ok=True)
size=(900,1100)
rng=s.r
rng.seed(3272)


def arc(x,y,w,h,a,b,n=100,noise=0):
    return [(x+w*cos(t),y+h*sin(t)+rng.uniform(-noise,noise)) for t in np.linspace(a,b,n)]


def frame(inset,x=0,y=0):
    return [(74+inset+x,1049-inset+y),(74+inset+x,790+y),(69+inset+x,628+y),
            *arc(446+x,423+y,377-inset,367-inset,pi,2*pi,240,.92),
            (820-inset+x,620+y),(826-inset+x,844+y),(824-inset+x,1048-inset+y),
            (655+x,1043-inset+y),(388+x,1053-inset+y),(199+x,1045-inset+y)]


def star(x,y,r,n=5,ratio=.55):
    return [(x+r*(1 if i%2==0 else ratio)*sin(pi*i/n),y-r*(1 if i%2==0 else ratio)*cos(pi*i/n)) for i in range(n*2)]


def save(im,name,grain=.91):
    Image.blend(im,m.paper(im,413),grain).save(OUT/(name+'.png'))


def meadow_landscape(scenery):
    p=ImageDraw.Draw(scenery)
    for y in range(size[1]):
        t=max(0,min(1,(y-150)/405))
        p.line((0,y,900,y),s.mix('#8fc4d8','#fff4d7',t**.69))
    p.polygon(s.irregular(460,463,161,165,.01,120),'#ffedba')
    p.polygon(s.irregular(460,463,148,148,.01,120),'#fff6dc')
    for x,y,sc in [(228,366,1),(720,438,.75),(631,288,.51)]:
        for ox,oy,w,h in [(0,0,135,19),(-49,-14,39,26),(6,-30,47,44),(57,-13,31,22)]:
            p.polygon(s.irregular(x+ox*sc,y+oy*sc,w*sc,h*sc,.035,58),'#fff7dd')
    for x,y,z in [(597,357,1),(642,336,.61),(301,427,.8)]:
        p.polygon([(x+z*a,y+z*b) for a,b in [(-19,-6),(-6,-5),(1,0),(7,-6),(21,-11),(7,0),(1,8),(-7,-1)]],'#608799')
    for j,(y,c) in enumerate([(673,'#b2c7c4'),(716,'#91b1b1'),(761,'#99b485'),(808,'#baca70'),(855,'#759654')]):
        pts=[(x,y+58*cos((x-426)/126+j*.51)+rng.uniform(-1.3,1.3)) for x in range(901)]
        p.polygon(pts+[(900,1100),(0,1100)],c)
        p.line(pts,m.tint(c,25),3)
    for x,y,h in [(217,761,68),(248,770,51),(652,722,82),(678,715,48),(701,710,68)]:
        s.grovelet(scenery,x,y,h,'#698c6c')
    p.polygon([(0,902),(117,882),(345,903),(678,890),(900,873),(900,1100),(0,1100)],'#fdefc6')
    for i in range(124):
        x=rng.randint(124,798)
        y=rng.randint(826,873)
        p.polygon(s.irregular(x,y,3,2,.18,9),'#e7db80')


def illustrated_leaf(landscape=meadow_landscape):
    im=Image.new('RGBA',size)
    # A linen-bound stack of three offset leaves.
    for x,y,c in [(21,7,'#77523d'),(20,-1,'#3f6477'),(13,-6,'#dfb778'),(8,-4,'#fcdfaa'),(1,3,'#bf8746')]:
        s.cut(im,[frame(0,x,y)],c,4,78,22)
    s.cut(im,[frame(0)],'#fff0c4',3,90)
    d=ImageDraw.Draw(im)
    for offset,width,c in [(17,4,'#d1a364'),(27,18,'#568195'),(37,4,'#38596f'),(46,3,'#e7b969')]:
        pts=frame(offset)
        d.line(pts+[pts[0]],c,width,joint='curve')
    # A hand-printed, arched landscape with room left for a full-page illustration.
    mask=Image.new('L',size)
    ImageDraw.Draw(mask).polygon(frame(55),255)
    scenery=Image.new('RGBA',size)
    landscape(scenery)
    im.paste(scenery,mask=mask)
    # Tiny end mark and narrow typeset lines beneath the painting.
    for x in (278,622):
        d.line((x-98,952,x+98,952),'#ae763b',4)
    for x in (407,485):
        d.polygon(star(x,952,8,4),'#bc823d')
    d.polygon(star(446,952,24,4,.33),'#bf7942')
    d.polygon(star(446,951,15,4,.33),'#fdbc44')
    # A folded wing emblem on the round spine.
    for sign in [-1,1]:
        for n in range(3):
            x=445+sign*42
            m.leaf(d,x,197+n*12,(-.37+n*.21) if sign==1 else (pi+.37-n*.21),97-18*n,29,'#fff6ce',31)
    s.cut(im,[star(446,191,71)],'#aa6734',4,73)
    s.cut(im,[star(446,188,64)],'#ffdf7b',3,28)
    pts=star(446,188,54)
    for j in range(10):
        d.polygon([(446,188),pts[j],pts[(j+1)%10]],['#fff19a','#eeab34','#ffcf54','#f6b737','#ffe685'][j%5])
    for x,y,z in [(346,274,12),(522,248,8),(291,596,22),(635,528,13),(685,594,26),(249,540,10)]:
        d.polygon(star(x,y,z,4,.29),'#dcaa55')
    return im


def spread():
    save(illustrated_leaf(),'MeadowLeaf')

    # A corner rolled towards the reader. Separate layer for the small spring on contact.
    im=Image.new('RGBA',size)
    d=ImageDraw.Draw(im)
    s.cut(im,[[(630,1048),(789,872),(834,826),(836,998),(784,1046)]],'#be8b56',4,65)
    fold=[(624,1048),(642,1023),(659,958),(670,912),(691,875),(733,856),(779,849),(816,837),(835,817),
          (827,851),(783,914),(709,998),(670,1036)]
    s.cut(im,[fold],'#ffe4a4',4,130)
    d.polygon(fold[:9]+[(750,889),(688,957)],'#fff4ce')
    d.line([(625,1048),(668,1030),(723,979),(798,881),(834,823)],'#e9b361',5)
    d.line([(650,1004),(694,944),(773,871),(807,848)],'#ffeec0',8)
    # A smaller rolled dog-ear lifts from the opposite corner.
    s.cut(im,[[(73,863),(103,935),(202,1015),(241,1048),(82,1047)]],'#bb854b',3,90)
    s.cut(im,[[(72,852),(94,896),(147,911),(187,930),(212,970),(221,1014),(247,1049),
               (209,1032),(152,985),(101,921)]],'#ffe1a0',3,84)
    d.polygon([(80,871),(97,896),(150,915),(182,932),(208,970),(219,1011),(156,951)],'#fff3cb')
    d.line([(76,862),(100,910),(147,968),(208,1025),(235,1042)],'#edbd65',5)
    save(im,'PageCurl')
    im=Image.new('RGBA',size)
    d=ImageDraw.Draw(im)
    for x,sign in [(103,-1),(789,1)]:
        for k in range(15):
            a=rng.uniform(-2.8,-.45)
            length=rng.uniform(52,130)
            m.leaf(d,x+rng.uniform(-37,39),1066,a,length,length*.37,rng.choice(m.SOD[0:4]),28)
        for j in range(2):
            m.flower(d,x+sign*(14-45*j),995+22*j,23-5*j,.3+j,j==0)
    save(im,'FootLeaves')
    im=Image.new('RGBA',(128,128))
    ImageDraw.Draw(im).polygon(star(64,64,61,4,.24),'#fff0a4')
    ImageDraw.Draw(im).polygon(star(64,64,38,4,.25),'#fffcee')
    im.save(OUT/'Glimmer.png')
    y,x=np.mgrid[-1:1:384j,-1:1:384j]
    im=Image.new('RGBA',(384,384),'#fff3c5')
    im.putalpha(Image.fromarray(np.uint8(245*np.maximum(0,1-x*x-y*y)**2.4)))
    im.save(OUT/'LightWash.png')
    im=Image.new('RGBA',(384,384),'#192337')
    im.putalpha(Image.fromarray(np.uint8(255*np.clip(.23+.58*x*x+.4*y*y,0,1))))
    im.save(OUT/'Focus.png')


def score():
    rate=44100
    t=np.arange(int(rate*2.94))/rate
    audio=np.zeros_like(t)
    for onset,hz,gain in [(.025,587.33,.12),(.105,880,.09),(.31,1174.66,.06),(.58,1479.98,.048),
                         (1.61,739.99,.085),(1.69,1108.73,.06),(1.77,1479.98,.09),(1.82,2217.46,.025)]:
        v=np.maximum(t-onset,0)
        audio+=gain*(np.sin(2*pi*v*hz)+.22*np.sin(2*pi*v*hz*2.008))*np.exp(-v*4.3)*(1-np.exp(-v*143))
    noise=np.random.default_rng(745).normal(size=t.shape)
    for start,duration,level in [(0,.46,.08),(.66,1,.023),(2.16,.71,.197)]:
        v=np.clip((t-start)/duration,0,1)
        rustle=np.convolve(noise,[.25,.4,.21,.14],mode='same')-np.convolve(noise,np.ones(24)/24,mode='same')
        audio+=level*rustle*np.sin(pi*v)**2*(.72+.23*np.sin(v*27)+.08*np.sin(v*167))
    with wave.open(str(OUT/'OneMorePage.wav'),'wb') as f:
        f.setparams((1,2,rate,0,'NONE','not compressed'))
        f.writeframes(np.int16(audio*32767).tobytes())


if __name__=='__main__':
    spread()
    score()
