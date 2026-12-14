"""Flutter Meadow • layered cut paper. Python 3, Pillow, NumPy.
From the Unity project root run python Tools/FlutterMeadow/meadow.py, then run
unity command script eval --file Tools/FlutterMeadow/Apply.cs with Stage 1-1 open.
The optional output directory renders a proof without touching the project.
"""
from pathlib import Path
from math import sin, cos, pi, ceil
from random import Random
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops, ImageColor

# Stage 1-1 grid columns: first cell, runs of (width, tile count up from BASE).
# Keep gameplay placements in sync when changing the route.
BASE, CELL, PPU, PAD = -13, 96, 128, 40
GRASS_WRAP = 2 * CELL  # Two grid cells (1.5 units). Leave taller cliff faces exposed.
ROUTE = [
    ('Meadow', -46, [(26, 7)]),
    ('Ascent', -17, [(12, 7), (4, 9), (5, 11)]),
    ('Grove', 13, [(4, 11), (45, 7)]),
]
# Soft afternoon light from upper left, deeper cool greens beneath the turf.
SOD = ['#385b38','#608239','#8eac40','#b8cd4f','#ebed89']
EARTH = ['#de9959','#c57746','#ac5d3b','#924833','#773c31','#663533']
BLOOM = '#fff4ca'
SEED = 713
out = Path(sys.argv[1]) if len(sys.argv)>1 else Path('Assets/_WingIt/Art/Environment/FlutterMeadow')


def rgb(c):
    return ImageColor.getrgb(c) if isinstance(c,str) else c


def tint(c, k):
    return tuple(max(0,min(255,int(x+k))) for x in rgb(c))


def shift(layer, dx, dy):
    moved = Image.new(layer.mode,layer.size)
    moved.paste(layer,(dx,dy))
    return moved


def shadow(im, alpha, dx=2, dy=5, blur=4, strength=140, color='#502336'):
    a = shift(alpha,dx,dy).filter(ImageFilter.GaussianBlur(blur))
    im.paste(rgb(color)+(255,),mask=a.point(lambda p:p*strength/255))


def cut(im, mask, color, lip=2, shade=16):
    # Colour the thickness of each paper edge, then catch light on the upper lip.
    shadow(im,mask,3,7,6,100)
    shadow(im,mask,1,3,2,92)
    im.paste(tint(color,-shade)+(255,),mask=shift(mask,0,lip))
    im.paste(rgb(color)+(255,),mask=mask)
    glow = ImageChops.subtract(mask,shift(mask,1,lip))
    im.paste(tint(color,34)+(255,),mask=glow)


def paper(im, seed):
    # Multiscale, directional paper grain and short pulp fibres; no imported textures.
    w,h=im.size
    rng=np.random.default_rng(seed)
    field=np.zeros((h,w),np.float32)
    for sx,sy,amplitude in [(95,68,4.8),(39,31,3.8),(18,11,3.6),(8,5,4.3),
                            (4,3,4.7),(2,2,5.2),(1,1,6.0)]:
        noise=rng.normal(0,amplitude,(h//sy+1,w//sx+1)).astype('f')
        field+=np.asarray(Image.fromarray(noise).resize(im.size,Image.Resampling.BICUBIC))
    fibre=Image.new('L',im.size,128)
    d=ImageDraw.Draw(fibre)
    r=Random(seed)
    for _ in range(w*h//75):
        x,y=r.randrange(w),r.randrange(h)
        a=r.random()*pi
        ln=r.uniform(2,13)
        d.line((x,y,x+cos(a)*ln,y+sin(a)*ln*.67),r.randrange(104,155),r.choice([1,1,2]))
    field+=np.asarray(fibre,dtype='f')-128
    pixels=np.array(im)
    for i,amp in enumerate([1,.92,.78]):
        pixels[:,:,i]=np.clip(pixels[:,:,i]+field*amp*.78,0,255)
    return Image.fromarray(pixels)


def noise1(r,n,period,amp):
    return np.interp(np.arange(n),np.arange(0,n+period,period),
                     [r.uniform(-amp,amp) for _ in range(ceil(n/period)+1)])


def leaf(d,x,y,a,ln,wide,c,fold=20):
    # Folded lanceolate leaf. Angle measured clockwise from the right.
    def pt(t,b):
        return (x+cos(a)*ln*t-sin(a)*wide*b,y+sin(a)*ln*t+cos(a)*wide*b)
    bend=.1*wide/ln
    top=[pt(0,0),pt(.12,-.32),pt(.3,-.48),pt(.5,-.5),pt(.77,-.32),pt(1,bend)]
    bottom=[pt(.73,.23),pt(.5,.44),pt(.32,.43),pt(.12,.28)]
    d.polygon(top+bottom,fill=tint(c,-fold//2))
    d.polygon(top+[pt(.52,-.06)],fill=tint(c,fold//2))
    if ln>19:
        d.line((pt(0,0),pt(.55,-.06),pt(.82,0)),tint(c,fold+10),max(1,int(ln/28)))


def flower(d,x,y,rad,phase,cream):
    for i in range(5):
        a=phase+i*2*pi/5
        c=BLOOM if cream else '#ffc442'
        u,v=x+rad*.62*cos(a),y+rad*.62*sin(a)
        z=rad*.43
        d.ellipse((u-z,v-z,u+z,v+z),tint(c,8*sin(a)))
    z=rad*.36
    d.ellipse((x-z,y-z,x+z,y+z),'#efa532' if cream else '#ce6825')
    d.ellipse((x-z*.6,y-z*.7,x+z*.2,y+z*.1),'#ffe576')


def soil(size, heights, r):
    w,h=size
    # Layered torn contours continue through risers, with no per-tile restarts.
    im=Image.new('RGBA',size,EARTH[-1])
    base=h-PAD-7*CELL
    for i in range(5,-4,-1):
        depth=base+183+i*138
        rough=noise1(r,w,6,2)+noise1(r,w,2,1.1)+noise1(r,w,48,7)
        phase=r.uniform(0,6)
        xs=np.arange(w)
        wave=25*np.sin(xs/141+phase)+14*np.sin(xs/73+phase*3)+37*np.sin(xs/328+1.3)
        ys=depth+rough+wave
        if ys.max()<0:
            continue
        mask=Image.new('L',size)
        ImageDraw.Draw(mask).polygon([(0,-1),*enumerate(ys),(w,-1)],255)
        color=EARTH[i] if i>=0 else ['#d1844a','#e0a261','#c67742'][-i-1]
        cut(im,mask,color,3,18)
    # Light torn scraps and small, folded flecks embedded in the paper.
    d=ImageDraw.Draw(im)
    for _ in range(w*h//12500):
        x=r.randrange(PAD,w-PAD)
        y=r.randrange(int(heights[x])+80,h-PAD)
        c=im.getpixel((x,y))[:3]
        for j in range(r.choice([1,1,2,3])):
            u,v=x+r.uniform(-26,26),y+r.uniform(-14,14)
            k=r.uniform(4,17)
            a=r.uniform(-.72,.4)
            def pt(dx,dy):
                return (u+k*(dx*cos(a)-dy*sin(a)),v+k*(dx*sin(a)+dy*cos(a)))
            poly=[pt(-1,0),pt(-.48,-.5),pt(.25,-.43),pt(.85,-.1),pt(.39,.34),pt(-.37,.41)]
            value=r.choice([-26,-18,17,30])
            d.polygon(poly,tint(c,value))
            d.polygon([*poly[:3],pt(.05,-.12)],tint(c,value+20))
    # Soft darkening below the walking edge.
    dist=np.arange(h)[:,None]-heights
    shade=105*np.exp(-np.maximum(dist-84,0)/40)
    im.paste((88,40,27,255),mask=Image.fromarray(shade.astype('uint8')))
    return im


def turf_edges(w,r):
    edges=[]
    for band,(depth,swell,span) in enumerate([(87,15,45),(68,14,47),(46,12,60),(24,6,82)]):
        line=noise1(r,w,4,1.5)+noise1(r,w,50,6)+noise1(r,w,145,12)
        x=0
        while x<w:
            length=r.randint(span//2,int(span*1.7))
            t=np.arange(min(length,w-x))/length
            line[x:x+length]+=r.uniform(.45,1.18)*swell*(np.maximum(0,1-(t*2-1)**2)**.59-.55)
            x+=length
        edges.append(depth+line*(1-band*.1))
    return edges


def grass_wall(d,x,top,bottom,band,side):
    # Join the horizontal cuts before shading, so no cut edge crosses the fold.
    r=Random(SEED+x+101*band)
    n=bottom-top+1
    width=(77,58,38,18)[band]
    rough=noise1(r,n,4,1.5)+noise1(r,n,30,5)+noise1(r,n,63,5)
    line=width+rough
    i=0
    while i<n:
        span=r.randint(20,58)
        t=np.arange(min(span,n-i))/span
        line[i:i+span]+=r.uniform(4,14)*(np.sqrt(4*t*(1-t))-.6)
        i+=span
    # Soften the turn underneath the lower lip.
    radius=min(width//2,19)
    t=np.linspace(0,1,radius)
    line[-radius:]-=radius*(1-np.sqrt(1-t*t))
    d.polygon([(x,top),*((x+side*v,top+i) for i,v in enumerate(line)),(x,bottom)],255)


def turf(im,runs,r):
    left=runs[0][0]
    y=min(a for _,_,a in runs)
    w=runs[-1][1]-left
    h=max(a for _,_,a in runs)-y+198
    patch=Image.new('RGBA',(w,h))
    caps=[(a-left,b-left,z-y+36,turf_edges(b-a,r)) for a,b,z in runs]
    joins=[]
    for a,b in zip(caps,caps[1:]):
        if a[2]==b[2]:
            continue
        low,high=(a,b) if a[2]>b[2] else (b,a)
        side=1 if low is a else -1
        joins.append((a[1] if side==1 else a[1]-1,side,low,high))
    for band in range(4):
        mask=Image.new('L',patch.size)
        d=ImageDraw.Draw(mask)
        for l,b,start,edges in caps:
            line=edges[band]+start
            d.polygon([(l,start),*enumerate(line,l),(b,start)],255)
        for x,side,low,high in joins:
            end=low[2]+int(low[3][band][-1 if side==1 else 0])
            grass_wall(d,x,high[2],end,band,side)
        cut(patch,mask,SOD[band],2,19)
    # Flat bright folded edge pinned to the collision plane.
    d=ImageDraw.Draw(patch)
    mask=Image.new('L',patch.size)
    clip=ImageDraw.Draw(mask)
    for l,b,start,_ in caps:
        d.rectangle((l,start,b-1,start+6),SOD[-1])
        d.line((l,start,b-1,start),'#fffbba',2)
        clip.rounded_rectangle((l,start,b-1,h+62),radius=10,fill=255)
    for x,side,low,high in joins:
        clip.rectangle((x-12,low[2],x+12,h),255)
        d.line((x,high[2]+6,x,low[2]+5),SOD[3],4)
    alpha=ImageChops.multiply(patch.getchannel('A'),mask)
    patch.putalpha(alpha)
    im.alpha_composite(patch,(left,y-36))


def vine(d,x,y,direction,ln,r):
    end=x+direction*ln*r.uniform(.12,.46)
    ph=r.uniform(0,6)
    def p(t):
        return (x+(end-x)*t+12*sin(5*t+ph),y+ln*t)
    d.line([p(t/30) for t in range(31)],'#405530',width=4,joint='curve')
    green=['#557d38','#658b36','#769537','#95ae3e','#b2c84f']
    n=max(3,round(ln/23))
    for i in range(n+1):
        t=i/n
        u,v=p(t)
        sign=(-1)**i*direction
        a=pi/2+sign*r.uniform(.52,1.21)
        length=r.uniform(37,52)*(1-.55*t)
        leaf(d,u,v,a,length,length*.72,r.choice(green[1:4] if t<.55 else green[:3]),27)
    leaf(d,*p(1),pi/2+.12,21,13,green[3])


def garden(im,segments,r):
    sprigs=Image.new('RGBA',im.size)
    d=ImageDraw.Draw(sprigs)
    for (_,x,a),(_,_,b) in zip(segments,segments[1:]):
        if not 0<abs(a-b)<=GRASS_WRAP:
            continue
        # Independent stream keeps existing flowers and vines in place.
        rng=Random(SEED+x)
        side=1 if a>b else -1
        foot=max(a,b)
        for depth,offset in [(-.25,24),(.22,42),(.34,17)]:
            u=x+side*(offset+rng.randint(-6,6))
            v=foot+abs(a-b)*depth+rng.randint(-7,7)
            for angle in (.44,1.2,2.12):
                length=rng.uniform(16,32)
                leaf(d,u,v,pi/2+side*(angle-pi/2+rng.uniform(-.2,.2)),
                     length,length*.55,rng.choice(SOD[1:4]))
    for l,b,y in segments:
        # Punctuate the sod with individual low leaflets and grass at irregular intervals.
        x=l+50
        while x<b-52:
            for k in range(r.randint(2,6)):
                u,v=x+r.uniform(-33,33),y+r.uniform(20,57)
                leaf(d,u,v,r.uniform(.43,2.8),r.uniform(10,24),r.uniform(6,13),
                     r.choice(['#72993b','#9fb93b','#c5d954','#aecb4b']),12)
            x+=r.randint(86,260)
        x=l+68
        while x<b-45:
            for k in range(r.randint(3,6)):
                leaf(d,x+r.uniform(-11,11),y+8,r.uniform(-2.85,-.26),r.uniform(12,30),
                     r.uniform(6,11),r.choice(SOD[1:4]))
            x+=r.randint(195,445)
        # Longer drapes frame the walls, shorter clusters tucked along level stretches.
        # A wall on the next run leaves an inside corner. No hanging vine there.
        anchors=[(l+13,1),(b-15,-1)]
        x=l+r.randint(230,490)
        while x<b-200:
            anchors.append((x,r.choice([-1,1])))
            x+=r.randint(460,840)
        for idx,(x,sgn) in enumerate(anchors):
            edge=idx<2
            if (idx==1 and any(a==b and high<y for a,_,high in segments)
                or idx==0 and any(last==l and high<y for _,last,high in segments)):
                continue
            long_drape=edge and ((idx==0 and l==PAD) or r.random()<.45)
            if long_drape or r.random()<.39:
                vine(d,x+sgn*9,y+49,sgn,r.uniform(116,209) if long_drape else r.uniform(71,120),r)
                if long_drape:
                    vine(d,x+sgn*50,y+54,sgn,r.uniform(56,98),r)
            for j in range(r.choice([2,3,4]) if edge else 2):
                u,v=x+sgn*(21+44*j),y+r.randrange(30,50)
                for k in range(6):
                    a=.03+k*.56+r.uniform(-.18,.18)
                    ln=r.uniform(23,50)
                    leaf(d,u,v,a,ln,ln*r.uniform(.38,.7),r.choice(SOD[1:4]))
                if j==1 and r.random()<.57:
                    cream=r.random()<.63
                    flower(d,u,v+10,r.randint(10,16),r.random()*pi,cream)
                    if r.random()<.61:
                        flower(d,u+sgn*24,v+r.randint(9,27),8,0,not cream)
    shadow(im,sprigs.getchannel('A'),3,6,4,138,'#361c23')
    shadow(im,sprigs.getchannel('A'),1,2,1.3,104,'#392417')
    im.alpha_composite(sprigs)


def render(runs,index):
    w=sum(n for n,_ in runs)*CELL+2*PAD
    h=max(a for _,a in runs)*CELL+2*PAD
    r=Random(SEED+index)
    heights=np.full(w,h)
    segments=[]
    x=PAD
    mask=Image.new('L',(w,h))
    d=ImageDraw.Draw(mask)
    for n,high in runs:
        right=x+n*CELL
        y=h-PAD-high*CELL
        segments.append((x,right,y))
        heights[x:right]=y
        d.rounded_rectangle((x,y,right-1,h-PAD-1),radius=10,fill=255)
        if x>PAD:
            lower=max(y,segments[-2][2])
            d.rectangle((x-12,lower,x+12,h-PAD-1),255)
        x=right
    im=soil((w,h),heights,r)
    for dx,dy,radius,strength in [(15,0,13,90),(6,0,2,50),(-8,0,6,52)]:
        inside=shift(mask,dx,dy).filter(ImageFilter.GaussianBlur(radius))
        alpha=ImageChops.subtract(mask,inside).point(lambda a:a*strength/255)
        im.paste((99,41,25,255) if dx>0 else (255,224,149,255),mask=alpha)
    # Generate a continuous grass silhouette only across short, adjoining rises.
    group=[]
    for segment in segments:
        if group and abs(segment[2]-group[-1][2])>GRASS_WRAP:
            turf(im,group,r)
            group=[]
        group.append(segment)
    turf(im,group,r)
    im.putalpha(mask)
    garden(im,segments,r)
    im=paper(im,SEED*3+index)
    return im


def main():
    out.mkdir(exist_ok=True,parents=True)
    manifest=[f'grid {BASE} {CELL} {PPU}']
    for index,(name,start,runs) in enumerate(ROUTE):
        surface=render(runs,index)
        width=sum(n for n,_ in runs)
        pos=start
        for n,height in runs:
            manifest.append(f'run {pos} {n} {height}')
            pos+=n
        # Slice at exact cell boundaries with two shared texels for bilinear filtering.
        count=ceil(width/14)
        for j in range(count):
            x0=0 if j==0 else PAD+round(width*j/count)*CELL-1
            x1=surface.width if j==count-1 else PAD+round(width*(j+1)/count)*CELL+1
            piece=surface.crop((x0,0,x1,surface.height))
            top=max(0,piece.getbbox()[1]-3)
            piece=piece.crop((0,top,piece.width,piece.height))
            stem=f'{name}_{j+1:02d}'
            piece.save(out/(stem+'.png'),compress_level=6)
            manifest.append(f'art {stem} {start*CELL+x0-PAD} {BASE*CELL-PAD}')
            print(stem,piece.size,flush=True)
    path=(out if len(sys.argv)>1 else Path('Temp'))/'FlutterMeadow.txt'
    path.parent.mkdir(exist_ok=True)
    path.write_text('\n'.join(manifest)+'\n',encoding='ascii')


if __name__=='__main__':
    main()
