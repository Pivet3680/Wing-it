"""종이 골짜기. 프로젝트 루트에서 python -B Tools/FlutterMeadow/scenery.py [출력 폴더]."""
from pathlib import Path
from random import Random
from math import sin, cos, atan2, pi, hypot, exp
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops
from meadow import rgb, tint, paper, leaf, flower, noise1, shift, SOD, ROUTE, CELL, PPU

out=Path(sys.argv[1]) if len(sys.argv)>1 else Path('Assets/_WingIt/Art/Environment/PaperValley')
out.mkdir(exist_ok=True,parents=True)
r=Random()
TAU=2*pi


def canvas(w,h,seed):
    r.seed(seed)
    return Image.new('RGBA',(w,h))


def save(im,name,grain=1,shrink=1):
    textured=paper(im,sum(map(ord,name))*67)
    if grain!=1:
        textured=Image.blend(im,textured,grain)
    if shrink!=1:
        textured=textured.resize(tuple(round(v/shrink) for v in im.size),Image.Resampling.LANCZOS)
    textured.save(out/(name+'.png'),compress_level=5)


def mix(a,b,t):
    return tuple(round(x+(y-x)*t) for x,y in zip(rgb(a),rgb(b)))


def irregular(x,y,w,h,rough=.04,n=70,phase=0):
    a=r.random()*6
    pts=[]
    for i in range(n):
        t=i*TAU/n
        q=1+rough*(.69*sin(t*3+a)+.52*sin(t*5-a)+r.uniform(-.42,.42))
        u,v=q*cos(t)*w,q*sin(t)*h
        pts.append((x+u*cos(phase)-v*sin(phase),y+v*cos(phase)+u*sin(phase)))
    return pts


def cut(im,polys,color,depth=2,strength=92,edge=24):
    # Limit shadow blurs to the footprint of the cutout. Let paper thickness catch sunlight.
    xx,yy=zip(*(p for poly in polys for p in poly))
    a,b=int(min(xx))-depth*7,int(min(yy))-depth*6
    size=(int(max(xx))-a+depth*9,int(max(yy))-b+depth*10)
    mask=Image.new('L',size)
    pen=ImageDraw.Draw(mask)
    for points in polys:
        pen.polygon([(x-a,y-b) for x,y in points],255)
    tile=Image.new('RGBA',size)
    if strength:
        for off,blur,opacity in [(2.6,2,strength*.76),(.95,.74,strength)]:
            s=shift(mask,depth//2,round(off*depth)).filter(ImageFilter.GaussianBlur(blur*depth))
            tile.paste((55,34,38,255),mask=s.point(lambda x:x*opacity/255))
    tile.paste(tint(color,-edge)+(255,),mask=shift(mask,0,depth))
    tile.paste(rgb(color)+(255,),mask=mask)
    tile.paste(tint(color,edge)+(255,),mask=ImageChops.subtract(mask,shift(mask,depth//2,depth)))
    im.alpha_composite(tile,(a,b))


def sky():
    w,h=3000,840
    im=canvas(w,h,20)
    x,y=np.meshgrid(np.linspace(-45,30,w,dtype='f'),np.linspace(9,-12,h,dtype='f'))
    day=np.clip((x+35)/25,0,1)
    day=day**2*(3-2*day)
    t=np.clip((y+3.65)/10,0,1)
    beam=np.exp(-((x+31)**2+(y-1.56)**2)/32)
    sky=np.zeros((h,w,3),np.uint8)
    for i,(a,b,c,d,g) in enumerate(zip(rgb('#ffedc4'),rgb('#ffd99d'),rgb('#e2f2e7'),rgb('#5eafe8'),rgb('#fff0bf'))):
        v=(a+(b-a)*t)*(1-day)+(c+(d-c)*t)*day
        sky[:,:,i]=np.clip(v+(g-v)*beam,0,255)
    im.paste(Image.fromarray(sky))
    pen=ImageDraw.Draw(im)
    for radius,color in [(56,'#ffeba3'),(53,'#ffd880'),(49,'#fffce3')]:
        pen.polygon(irregular(560,288,radius,radius,.008,110),color)
    save(im,'ApricotSky',.44)
    for k,(w,h,lobes) in enumerate([
        (780,305,[(118,178,85,50),(235,155,100,94),(360,158,95,65),(487,151,123,114),(621,183,102,63)]),
        (650,169,[(92,100,54,20),(190,83,80,42),(297,76,103,62),(423,96,82,38),(530,102,74,20)]),
        (880,365,[(160,244,115,65),(300,201,124,130),(447,154,130,134),(612,219,126,102),(758,268,80,38)]),
        (810,232,[(111,138,78,37),(246,108,104,85),(368,118,93,50),(512,127,111,67),(654,140,90,34)])]):
        im=canvas(w,h,100+k)
        base=h*.78
        for j,c in enumerate(['#f0cfaa','#ffe5bd','#fff6de']):
            shapes=[irregular(w*.5,base-j*h*.066,w*(.48-j*.023),h*.10,.08,120)]
            shapes+=[irregular(x,y+(2-j)*h*.082,rx,ry,.028,90) for x,y,rx,ry in lobes]
            cut(im,shapes,c,2,34 if j else 12,13)
        save(im,'Cloud'+str(k),.75,2)


# Panoramas are authored in the initial world coordinates of their own parallax layer.
def ridge(im,top,ppu,left,height,color,depth=1,shadow=50,rough=1.1):
    xs=np.arange(im.width)
    ys=np.array([(height-top(left+i/ppu))*ppu for i in xs])
    ys+=noise1(r,len(xs),3,rough)+noise1(r,len(xs),14,rough*1.4)
    pts=[(-25,ys[0])]+list(zip(xs.tolist(),ys.tolist()))+[(im.width+25,ys[-1]),(im.width+25,im.height+12),(-25,im.height+12)]
    cut(im,[pts],color,depth,shadow,14)
    return ys


def mountains():
    im=canvas(3840,480,312)
    for j,(peaks,c,lit) in enumerate([
        ([(-44,2.9,6),(-36,2,3),(-27,1.25,4),(-16,2.86,4.5),(-7,1.1,5),(5,2.6,6),(21,2.15,6),(35,2.35,5),(46,1,7)],'#bfd2d8','#d7ded8'),
        ([(-40,1.2,6),(-32,.48,4.5),(-21,1.2,4),(-9,.53,3.6),(.4,1.45,4),(11,.6,4),(15,1.45,4.1),(27,.64,4),(39,1.65,5)],'#91b6cb','#adcada')]):
        base=-2.7-j*.5
        def line(x):
            return max((base+(y-base)*exp(-abs((x-u)/w)**1.62) for u,y,w in peaks))+.078*sin(1.8*x)+.045*sin(3*x)-.59
        ys=ridge(im,line,40,-45,4,c,1,23 if j else 0,.72)
        d=ImageDraw.Draw(im)
        for u,y,w in peaks:
            i=int((u+45)*40)
            if i>=im.width:continue
            start=max(0,i-int(w*36))
            crest=[(q,ys[q]+1) for q in range(start,i+1)]
            d.polygon(crest+[(i-11,ys[i]+27),(i-8,ys[i]+32),(i-w*17,ys[i]+93),
                             (i-w*12,ys[i]+88),(start+21,ys[start]+42)],mix(c,lit,.72))
    ridge(im,lambda x:-1.9+.72*sin(.42*x)+.12*sin(1.45*x),40,-45,4,'#82acb9',1,28)
    # Thin horizontal veils of light at the foot of the range.
    fog=Image.new('RGBA',im.size,'#fff1cb')
    alpha=Image.new('L',im.size)
    for y in range(480):
        ImageDraw.Draw(alpha).line((0,y,3839,y),int(110*exp(-((y-259)/94)**2)))
    im.paste(fog,mask=ImageChops.multiply(alpha,im.getchannel('A')))
    d=ImageDraw.Draw(im)
    for cx,cy,s in [(-26.3,1.16,1),(-25.68,1.39,.72),(-25.15,1.26,.51),
                    (-10.25,2,.91),(-9.55,2.24,.64),(8.5,2.24,.84),(9.25,1.95,1.1)]:
        x,y=(cx+45)*40,(4-cy)*40
        d.polygon([(x+s*a,y+s*b) for a,b in [(-12,-5),(-4,-4),(0,0),(5,-5),(12,-6),(5,-2),(0,4),(-5,-1)]],'#788d97')
    save(im,'FoldedRange',.57)

def village(im,x,y,unit,kind):
    # Architecture as tiny layered slips of limestone and blue slate.
    d=ImageDraw.Draw(im)
    def shape(c,*pts):
        d.polygon([(x+unit*a,y+unit*b) for a,b in pts],c)
    def block(u,v,w,h,c):
        shape(c,(u,v),(u+w,v),(u+w,v+h),(u,v+h))
    def tower(u,v,w,h,roof,flag=False):
        a,b=u-w/2,u+w/2
        block(a,v-h,w,h,'#f8e6bd')
        block(u+w*.07,v-h,w*.43,h,'#c3b9ab')
        block(a,v-h,w,4,'#a79c98')
        shape('#6593a6',(a-4,v-h),(u,v-h-roof),(b+4,v-h))
        shape('#477393',(u,v-h-roof),(b+4,v-h),(u+3,v-h))
        for i in range(1 if h<45 else 2):
            block(u-4,v-h+9+i*17,4,8,'#788b98')
        if flag:
            t=v-h-roof
            block(u-1,t-19,2,22,'#6b778b')
            shape('#d8754f',(u,t-20),(u+23,t-15),(u,t-10))
    def cottage(u,v,w):
        block(u,v-w*.52,w,w*.57,'#ffe2ac')
        block(u+w*.4,v-w*.52,w*.6,w*.57,'#dbab87')
        block(u+w*.75,v-w*.95,w*.1,w*.4,'#af8065')
        shape('#c67550',(u-w*.04,v-w*.49),(u+w*.2,v-w*.89),(u+w*.8,v-w*.89),(u+w*1.04,v-w*.49))
        shape('#faedcc',(u,v-w*.5),(u+w*.2,v-w*.85),(u+w*.4,v-w*.5))
        block(u+w*.13,v-w*.29,w*.13,w*.34,'#8d8274')
        block(u+w*.61,v-w*.34,w*.13,w*.13,'#faedc8')
    if kind=='mill':
        cottage(39,2,34)
        cottage(-85,9,24)
        shape('#fff2ce',(-22,0),(-13,-64),(13,-64),(22,0))
        shape('#d5b792',(4,0),(2,-64),(13,-64),(22,0))
        block(-10,-26,7,10,'#807a71')
        shape('#bb6847',(-21,-58),(0,-83),(21,-58))
        shape('#924f40',(0,-83),(21,-58),(5,-58))
        for i in range(4):
            a=.57+i*pi/2
            def blade(l,b):
                return cos(a)*l-sin(a)*b,-58+sin(a)*l+cos(a)*b
            shape('#967055',blade(0,-1.6),blade(57,-1.6),blade(57,1.6),blade(0,1.6))
            shape('#fff1ca',blade(13,1),blade(57,1),blade(57,11),blade(13,7))
        d.ellipse((x-unit*4,y-62*unit,x+4*unit,y-54*unit),'#ac704a')
    else:
        tower(-23,-10,18,66,27)
        tower(14,-9,23,78,43,True)
        tower(-5,0,32,64,35,True)
        block(-47,-33,94,42,'#eed6ad')
        for i in range(8):
            block(-47+i*12,-38,7,8,'#eed6ad')
        tower(-48,7,22,52,31,True)
        tower(45,8,20,55,32)
        shape('#778897',(-9,4),(-9,-17),(-4,-23),(4,-23),(9,-17),(9,4))
        for i in [-27,-17,20,30]:
            block(i,-24,4,8,'#8d9695')


def grovelet(im,x,y,h,c):
    d=ImageDraw.Draw(im)
    w=h*r.uniform(.16,.37)
    d.polygon([(x-w*.15,y),(x,y-h*.61),(x+w*.17,y)],'#998068')
    d.polygon(irregular(x,y-h*.57,w,h*.44,.085,34),c)
    d.polygon(irregular(x-w*.26,y-h*.71,w*.72,h*.3,.08,34),tint(c,16))


def hills():
    im=canvas(3840,520,875)
    d=ImageDraw.Draw(im)
    land=lambda x:-2.7+.62*sin(.39*x+.3)+.17*sin(x)+1.68*exp(-((x+22.4)/4.3)**2)
    for cx in [-41,-34.5,-26,-20.6,-15,-10,-2,4,11,19,23,32,38,46]:
        for k in range(r.randint(3,8)):
            u=cx+r.uniform(-1.7,1.7)
            grovelet(im,(u+45)*40,(3-land(u))*40+3,r.uniform(17,53),r.choice(['#75999a','#8cab85','#8aa775']))
    village(im,(-22.4+45)*40,(3-land(-22.4))*40+4,.77,'mill')
    ridge(im,land,40,-45,3,'#99b590',1,25)
    for j,(c,level,angle) in enumerate([('#c4c677',-3.06,.38),('#8db070',-3.75,.53),('#cfce72',-4.39,.36),('#a5bb62',-4.98,.53),('#e2c468',-5.93,.28),('#92ab56',-6.8,.51)]):
        def contour(x):
            return level+.62*cos(x*angle+j*1.6)+.17*sin(x*.76+j)
        ys=ridge(im,contour,40,-45,3,c,2,53)
        for i in range(0,3800,3):
            if r.random()>.37:continue
            y=ys[i]+r.uniform(5,34)
            d.polygon([(i,y),(i+6,y-1),(i+10,y+1),(i+2,y+2)],tint(c,r.choice([-13,16,29])))
        for i in range(24):
            a=r.randint(10,3690)
            d.polygon([(t,ys[t]+2) for t in range(a,a+98,4)]+[(a+38,ys[a+38]+6)],tint(c,20))
    save(im,'OrchardFields',.61)

    im=canvas(900,544,956)
    def crest(x):
        return -1.18-.115*x*x+.05*sin(2*x)
    village(im,450,(3.5-crest(0))*60+4,1.23,'keep')
    for u,h in [(-1.46,49),(-1.9,37),(-2.34,70),(1.65,38),(2,68),(2.5,42),(2.9,58)]:
        grovelet(im,450+60*u,60*(3.5-crest(u))+8,h,'#729580')
    ridge(im,crest,60,-7.5,3.5,'#8fb486',2,35)
    trail=[]
    for i in range(133):
        t=i/132
        trail.append((450+sin(t*8.2)*t**.7*133,60*(3.5-crest(0))+t*226,7+39*t))
    ImageDraw.Draw(im).polygon([(x-w,y) for x,y,w in trail]+[(x+w,y) for x,y,w in reversed(trail)],'#f1d898')
    save(im,'HilltopKeep',.88)

def bough(im,x,y,rx,ry,c,detail=True,sh=88):
    # Individual hand-cut scallops and sparse contrasting folded leaves.
    petals=[irregular(x,y,rx*.82,ry*.78,.048,100)]
    n=r.randint(9,13)
    for i in range(n):
        a=(i+r.uniform(-.1,.1))*TAU/n
        k=r.uniform(.23,.4)
        petals.append(irregular(x+.7*rx*cos(a),y+.68*ry*sin(a),k*rx,k*ry*1.12,.068,round(24+rx/5)))
    depth=max(1,min(4,round(rx*.023)))
    cut(im,petals,c,depth,sh,23 if detail else 13)
    if not detail:return
    d=ImageDraw.Draw(im)
    for i in range(int(rx*.15)):
        u,v=r.uniform(-.76,.76),r.uniform(-.75,.63)
        if u*u+v*v>.61:continue
        a=r.uniform(.12,3)
        k=r.uniform(.038,.096)*rx
        d.polygon(irregular(x+u*rx,y+v*ry,k,k*.55,.13,9,a),tint(c,r.choice([-14,-10,16,24])))
    for i in range(2 if rx>=90 else 1):
        a=r.uniform(.35,2.84)
        u=x+.69*rx*cos(a)
        v=y+.72*ry*sin(a)
        for j in range(3):
            length=rx*r.uniform(.22,.34)
            leaf(d,u,v,a+(j-1)*.88,length,length*.44,tint(c,(-5,19,6)[j]),21)


def woodland():
    # Soft middle-distance paper silhouettes separated from the playable plane by mist.
    im=canvas(2320,440,780)
    d=ImageDraw.Draw(im)
    for j,x in enumerate([180,366,656,934,1150,1560,1630,1920,2090,2240]):
        h=[184,136,212,173,260,182,129,225,192,136][j]
        y=383+r.randrange(-15,10)
        d.polygon([(x-h*.1,y),(x-h*.02,y-.66*h),(x+h*.075,y)],'#a5ab8a')
        for a,b in [(-.1,-.56),(.14,-.6),(0,-.78)]:
            bough(im,x+h*a,y+h*b,h*.26,h*.235,r.choice(['#83aa99','#95b59c','#95b9a3']),False,32)
    for x,y,k in [(6,396,247),(495,394,306),(831,404,220),(1315,393,341),(1774,409,213),(2160,412,318)]:
        for sign in [-1,1]:
            d.polygon([(x-k*.09,y),(x+sign*.02*k,y-.28*k),(x+sign*.33*k,y-.62*k),(x+sign*.06*k,y-.43*k),(x+k*.04,y-.75*k),(x+k*.09,y)],'#a68966')
        for a,b,c in [(-.22,-.46,'#58877a'),(.22,-.52,'#648c78'),(-.16,-.62,'#79a073'),(.07,-.74,'#97b276'),(-.08,-.79,'#b3c471')]:
            bough(im,x+a*k,y+b*k,k*.26,k*.212,c,False,35)
    for j in range(2):
        for x in range(18,2400,86):
            y=373+j*47+r.randrange(-20,20)
            bough(im,x,y,r.randrange(62,112),r.randrange(40,85),r.choice(['#789954','#779e71','#94ae62','#97ad58']) if j else '#7aa485',False,30)
    # Fade the fragmented bottom into the underlying fields near the chasm.
    mask=Image.new('L',im.size)
    for x in range(im.width):
        ImageDraw.Draw(mask).line((x,0,x,439),int(255*min(1,x/195)))
    fade=Image.new('L',im.size,255)
    for y in range(390,440):
        ImageDraw.Draw(fade).line((0,y,2319,y),int(255*(439-y)/49))
    mask=ImageChops.multiply(mask,fade)
    im.putalpha(ImageChops.multiply(im.getchannel('A'),mask))
    save(im,'LindenWood',.74)
    for j in range(3):
        im=canvas(700,198,3485+j)
        for i in range(2):
            for x in range(100+i*20,650,88):
                y=110+i*50+19*cos(x*.014+j*2.1)
                bough(im,x,y,r.randint(57,91),r.randint(42,76),r.choice(['#729666','#6d8d58','#85a353']) if i else r.choice(['#94ad68','#aabc6a','#abbd64']),False,55)
        # Fade a hedge into its field even when the cliff edge is visible.
        soft=Image.new('L',im.size)
        for x in range(700):
            ImageDraw.Draw(soft).line((x,0,x,198),int(255*min(1,x/54,(699-x)/54)))
        fade=Image.new('L',im.size,255)
        for y in range(110,198):
            ImageDraw.Draw(fade).line((0,y,700,y),int(255*(197-y)/87))
        im.putalpha(ImageChops.multiply(im.getchannel('A'),ImageChops.multiply(soft,fade)))
        save(im,'Hedgerow'+str(j),.76)


def branch(im,path,widths,base,light,shadow):
    # Broad facets follow the cambium rather than a repeating bark pattern.
    def side(k):
        pts=[]
        for i,(x,y) in enumerate(path):
            a,b=path[max(i-1,0)]
            c,d=path[min(i+1,len(path)-1)]
            theta=atan2(d-b,c-a)+pi/2
            v=widths[i]*(k if type(k)!=list else k[i])
            pts.append((x+v*cos(theta),y+v*sin(theta)))
        return pts
    d=ImageDraw.Draw(im)
    d.polygon(side(-1)+side(1)[::-1],base)
    d.polygon(side(-1)+side([r.uniform(-.93,-.12) for _ in widths])[::-1],light)
    d.polygon(side(1)+side([r.uniform(.13,.91) for _ in widths])[::-1],shadow)
    for j in range(6):
        z=r.uniform(-.87,.9)
        i=r.randint(0,len(path)-3)
        end=r.randint(i+3,len(path))
        d.polygon(side(z)[i:end]+side([z+r.uniform(-.1,.1) for _ in widths])[i+1:end-1][::-1],
                  tint(light if z<-.47 else shadow if z>.52 else base,r.choice([-20,18])))
    d.line(side(-1),tint(light,17),2)


def tree(kind):
    im=canvas(1024,1000,511+kind)
    gold=kind==1
    small=kind>=2
    cp=(['#305c41','#487b42','#7f9c37','#babc3b','#e5bc39','#ffd451','#ffe887'] if gold else
        ['#2b5744','#3f723f','#638b38','#8cac39','#b4c74b','#d1d757','#f0eb8e'])
    # Back leaves frame openings around the fork.
    for x,y,w,h,j in [(276,505,173,115,0),(714,473,192,128,0),(500,415,283,163,1)]:
        bough(im,x,y,w,h,cp[j])
    bark=('#ac6235','#d99049','#80462e') if not gold else ('#b96d36','#df9845','#884627')
    branch(im,[(520,754),(467,622),(358,547),(269,497),(165,393)],[53,44,38,24,5],*bark)
    branch(im,[(357,561),(329,477),(347,328)],[32,19,7],*bark)
    branch(im,[(492,715),(564,605),(656,540),(773,475),(864,387)],[39,46,34,22,7],*bark)
    branch(im,[(639,558),(669,420),(713,363)],[26,19,8],*bark)
    branch(im,[(525,995),(507,898),(486,751),(513,594),(466,449),(511,214)],
           [171,88,72,61,32,9] if not small else [121,57,45,34,20,7],*bark)
    d=ImageDraw.Draw(im)
    for i in range(1 if gold or small else 2):
        x,y=(488,833) if i==0 else (538,706)
        for w,c in [(19,bark[1]),(15,bark[2]),(10,bark[0]),(6,bark[2])]:
            d.polygon(irregular(x,y,w,1.73*w,.065,26,.19),c)
    if not small:
        branch(im,[(577,992),(543,904),(530,793)],[50,25,2],*bark)
        branch(im,[(378,988),(432,945),(465,880)],[28,22,1],*bark)
    for i in range(6):
        x=r.choice([405,595,626,347] if not small else [462,555,568,431])
        leaf(d,x,980,r.uniform(-2.7,-.45),r.uniform(51,113),29,r.choice(SOD[1:4]))
    clusters=[(798,408,174,102,1),(160,436,117,86,2),(297,398,150,104,2),(596,350,197,138,2),
              (759,284,143,114,3),(448,351,178,133,3),(202,335,127,90,4),(573,237,152,105,4),
              (365,218,157,114,4),(470,130,122,96,5),(313,191,79,59,5)]
    if gold:
        clusters=[(168,395,124,100,1),(311,335,136,124,2),(521,381,164,100,2),(685,389,153,121,2),
                  (827,332,143,120,3),(728,215,141,97,4),(569,238,174,141,4),(190,287,122,94,4),
                  (334,239,181,117,5),(457,122,148,93,5),(384,94,87,62,6)]
    elif small:
        clusters=[(816,410,136,100,2),(210,427,172,117,3),(552,380,169,127,2),(743,286,149,117,3),
                  (365,336,171,117,4),(576,214,157,124,4),(425,137,138,97,5)]
    for x,y,w,h,j in clusters:
        bough(im,x,y,w,h,tint(cp[j],r.randrange(-6,6)))
    if kind in (1,3):
        im=im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    save(im,['Oak','HoneyOak','Sapling','Pear'][kind],1,2 if small else 1.25)


def frame():
    for j in range(2):
        im=canvas(1300,312,169+j)
        x=128
        while x<=1180:
            y=47+58*sin(x*.007+1.2+j*3)+26*cos(x*.019)
            bough(im,x,y,116,98,r.choice(['#375235','#355337','#2c4d39']))
            if y>54:
                d=ImageDraw.Draw(im)
                a=.43*sin(x*.1)
                d.line([(x,y+58),(x+22*a,y+125),(x+68*a,y+161)],'#31432b',6)
                for k in range(5):
                    tilt=1.63-a+(-1)**k*(1.18-k*.116)
                    leaf(d,x+(14+9*k)*a,y+74+20*k,tilt,84-k*6,38-k,'#405e32' if k%2 else '#547037',24)
            x+=r.randint(105,176)
        for x in range(160,1200,174):
            bough(im,x,5,129,r.randint(66,121),r.choice(['#547333','#46632e','#4d712f']))
        save(im,'Arbour'+str(j))
    im=canvas(408,1232,817)
    branch(im,[(201,1280),(232,998),(201,670),(265,380),(190,165),(212,-70)],[219,152,113,125,134,145],'#643d31','#87502f','#452f29')
    ImageDraw.Draw(im).line([(112+59*cos(i*.34),48+i*44) for i in range(21)],'#52642b',8)
    for i in range(20):
        x=112+59*cos(i*.34)
        y=48+i*44
        leaf(ImageDraw.Draw(im),x,y,1.58+(-1)**i*.9,r.randint(38,86),35,r.choice(['#436030','#577332','#374c31']))
    save(im,'IvyTrunk')

def undergrowth():
    for j in range(3):
        im=canvas(416,212,422+j)
        for k,(x,y,w,h,c) in enumerate([(122,137,98,59,0),(299,144,88,55,0),(198,97,103,68,1),
                                      (109,117,74,50,2),(287,114,61,39,1),(201,74,71,44,2)]):
            bough(im,x+r.randrange(-23,24),y+r.randrange(-14,13),w,h,tint(SOD[c],j*5))
        for i in range(7):
            x=r.randrange(68,350)
            for direction in [-1,1]:
                leaf(ImageDraw.Draw(im),x,182,-1.6+direction*.81,r.uniform(32,66),23,r.choice(SOD[:3]))
        save(im,'Thicket'+str(j))
    for j in range(6):
        im=canvas(332,212,354+j)
        d=ImageDraw.Draw(im)
        d.polygon([(50,187),(83,158),(266,155),(288,187),(180,195)],SOD[0])
        for i in range(18):
            x=r.randrange(65,266)
            a=-1.57+(x-165)*.009+r.uniform(-.57,.57)
            leaf(d,x,179+r.randrange(-12,9),a,r.uniform(53,101),r.uniform(21,42),r.choice(SOD[:3]),31)
        if j>=2:
            blooms=[(144,54,37,True),(218,97,25,False),(83,98,19,True)] if j==2 else (
                [(201,46,32,False),(113,74,21,False)] if j==3 else
                [(163,54,47,False)] if j==4 else [(94,81,24,True),(178,72,22,True),(254,119,16,True)])
            for x,y,rad,cream in blooms:
                d.line((x+17,171,x+4,y+39,x,y),'#547332',7)
                leaf(d,x+5,y+46,-2.8,49,22,SOD[2])
                leaf(d,x+9,y+68,-.66,61,26,SOD[3])
                phase=r.uniform(0,2)
                for k in range(5):
                    a=phase+k*TAU/5
                    d.polygon(irregular(x+.64*rad*cos(a),y+4+.64*rad*sin(a),rad*.45,rad*.45,.09,29),'#ac702d')
                flower(d,x,y,rad,phase,cream)
        for i in range(9):
            x=r.randrange(79,254)
            leaf(d,x,183+r.randrange(-8,7),r.uniform(-2.93,-.19),r.uniform(28,63),r.uniform(17,30),r.choice(SOD[1:4]))
        save(im,['Blades','Sprig','Chamomile','Buttercups','SunCup','Daisies'][j],1,1.6)


def woodwork():
    im=canvas(356,322,587)
    d=ImageDraw.Draw(im)
    branch(im,[(179,312),(180,182),(171,18)],[25,22,19],'#a46038','#d5914e','#7c432b')
    cut(im,[[(17,43),(233,30),(258,28),(337,91),(261,154),(174,157),(133,152),(116,159),
              (24,165),(32,127),(22,129),(27,105)]],'#c37d43',5,90)
    for i in range(20):
        x=r.randint(42,212)
        y=r.randint(47,145)
        d.polygon([(x,y),(x+32,y-5),(x+r.randint(33,65),y-3),(x+20,y+3)],r.choice(['#b86f3f','#d18c4a']))
    cut(im,[[(68,91),(212,85),(211,61),(268,92),(214,132),(213,106),(70,113)]],'#ffeda9',2,78)
    for x in [47,292]:
        d.polygon(irregular(x,99,6,7),'#845333')
    save(im,'Wayfinder',1,1.5)
    im=canvas(94,256,264)
    branch(im,[(47,248),(48,132),(43,37)],[32,30,32],'#b06a39','#df9e56','#864933')
    d=ImageDraw.Draw(im)
    d.polygon([(11,38),(38,6),(76,35),(45,51)],'#f0be78')
    d.polygon([(43,49),(76,35),(38,6)],'#ce8b4e')
    d.polygon(irregular(44,124,10,11),'#743d2d')
    d.polygon(irregular(41,120,6,6),'#efbd72')
    save(im,'Picket',1,1.45)
    im=canvas(284,83,72)
    cut(im,[[(8,8),(119,13),(274,8),(270,64),(126,68),(10,57)]],'#b57542',4,74)
    ImageDraw.Draw(im).polygon([(9,17),(264,20),(133,26)],'#df9f53')
    save(im,'Rail',1,1.5)

    for j in range(2):
        im=canvas(420,246,364+j)
        d=ImageDraw.Draw(im)
        if j==0:
            cut(im,[[(28,214),(104,151),(127,49),(302,52),(309,131),(387,219)]],'#a65c33',4)
            for i in range(8):
                x=128+22*i
                u=x+(x-194)*.67
                d.polygon([(x,58),(x+13,67),(x+6,132),(u+22,210),(u,212),(x-8,135)],
                          ['#dc974c','#bb703e','#ce8447','#924b30'][i%4])
            x,y,rx,ry=214,52,94,34
        else:
            cut(im,[[(78,86),(352,75),(383,184),(83,207)]],'#a25c35',5)
            for i in range(5):
                y=86+i*22
                d.polygon([(91,y),(182,y+7),(343,y-11),(361,y+1),(190,y+17),(84,y+13)],tint('#b96d38',26-i*12))
            x,y,rx,ry=82,146,49,64
        for k in range(8):
            t=1-k*.13
            d.polygon(irregular(x,y,rx*t,ry*t,.058),('#82422a' if k==0 else '#eeb66a' if k%2 else '#cd8044'))
        for i in range(20):
            u=r.choice([r.randrange(65,157),r.randrange(277,355)])
            leaf(d,u,211,r.uniform(-3,-.15),r.uniform(28,73),21,r.choice(SOD[:3]))
        if j:
            for i in range(14):
                d.polygon(irregular(204+i*9,81+5*sin(i),19,12,.18,26),r.choice(SOD[1:3]))
        save(im,'Log' if j else 'Stump')
    im=canvas(336,199,457)
    d=ImageDraw.Draw(im)
    for x,y,u,c in [(202,169,1.46,'#988674'),(98,171,1,'#9f9285'),(258,179,.69,'#877c72')]:
        def face(k,*points):
            d.polygon([(x+u*a,y+u*b) for a,b in points],tint(c,k))
        face(-16,(-67,0),(-58,-53),(-24,-87),(23,-90),(56,-59),(67,-9),(22,0))
        face(19,(-67,0),(-58,-53),(-24,-87),(23,-90),(45,-53),(-14,-19))
        face(45,(-58,-53),(-24,-87),(23,-90),(8,-62))
        face(0,(8,-62),(45,-53),(-14,-19))
    for i in range(12):
        leaf(d,r.randrange(78,250),171,r.uniform(-2.88,-.29),r.uniform(26,55),18,r.choice(SOD[1:4]))
    save(im,'RiverStones',1,1.42)


def ravine():
    # Backing paper behind the three cutouts, visible below the play field on a fall.
    scale=48
    unit=round(scale*CELL/PPU)
    start=ROUTE[0][1]
    end=ROUTE[-1][1]+sum(n for n,_ in ROUTE[-1][2])
    im=canvas((end-start)*unit,204,567)
    im.paste('#552928',(0,0,*im.size))
    for j,c in enumerate(['#462326','#382027','#301e22']):
        ridge(im,lambda x:-1.08-j*1.15+.19*sin(x*1.44+3*j)+.12*cos(x*3.4+j),scale,0,0,c,1,78,.77)
    mask=Image.new('L',im.size)
    d=ImageDraw.Draw(im)
    for _,column,runs in ROUTE:
        left=(column-start)*unit
        right=left+sum(n for n,_ in runs)*unit-1
        ImageDraw.Draw(mask).rectangle((left,0,right,im.height),255)
        d.line((left,0,left,im.height),'#613329',2)
        d.line((right,0,right,im.height),'#92553a',2)
        for _ in range((right-left)//6):
            x,y=r.randrange(left,right),r.randrange(im.height)
            d.polygon(irregular(x,y,r.uniform(2,6),r.uniform(1,3),.14,7,-.29),tint(im.getpixel((x,y))[:3],r.choice([-12,14])))
    # An uneven overlap conceals the exposed straight bottom edge of the existing sprite.
    xs=np.arange(im.width)
    edge=5.5+2.7*np.sin(xs/41)+1.8*np.cos(xs/19)+noise1(r,im.width,3,1.2)
    ImageDraw.Draw(mask).polygon([(0,0),*enumerate(edge),(im.width,0)],0)
    im.putalpha(mask)
    save(im,'Ravine',.84)


if __name__=='__main__':
    sky()
    mountains()
    hills()
    woodland()
    for index in range(4):
        tree(index)
    frame()
    undergrowth()
    woodwork()
    ravine()
