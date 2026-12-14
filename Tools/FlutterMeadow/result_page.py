"""초원 결과 엽서. 프로젝트 루트에서 python -B Tools/FlutterMeadow/result_page.py 실행."""
from pathlib import Path
from math import sin, cos, pi, hypot
from random import Random
import numpy as np
from PIL import Image, ImageDraw, ImageColor, ImageChops, ImageFilter, ImageFont
from meadow import paper, rgb, tint, noise1

OUT=Path('Assets/_WingIt/Art/UI/Menus/MeadowPost')
OUT.mkdir(exist_ok=True,parents=True)
INK='#49244e'
GOLD='#ffbf38'
MILK='#ffefcf'
MAUVE='#975784'
R=Random(64219)
tau=2*pi


def art(w,h,c=None):
    return Image.new('RGBA',(w,h),c)


def grain(im,level=.72):
    return Image.blend(im,paper(im,734+im.width),level)


def save(name,im,level=.72):
    grain(im,level).save(OUT/(name+'.png'),compress_level=6)


def star(x,y,r,n=5,k=.51):
    return [(x+r*sin(i*pi/n)*(k if i%2 else 1),y-r*cos(i*pi/n)*(k if i%2 else 1)) for i in range(2*n)]


def disc(x,y,r):
    return x-r,y-r,x+r,y+r


def path(d,pts,colour,width,closed=False):
    d.line(pts+([pts[0],pts[1]] if closed else []),fill=colour,width=width,joint='curve')


def jitter(pts,f,step=5):
    out=[]
    for (x,y),(u,v) in zip(pts,pts[1:]):
        n=max(1,round(hypot(u-x,v-y)/step))
        out.extend((x+(u-x)*j/n+R.uniform(-f,f),y+(v-y)*j/n+R.uniform(-f,f)) for j in range(n))
    return out+[pts[-1]]


def typepiece(text,font,w,h,c,stroke=0):
    face=ImageFont.truetype('C:/Windows/Fonts/'+font+'.ttf',240)
    bounds=face.getbbox(text,stroke_width=stroke)
    mask=Image.new('L',(bounds[2]-bounds[0]+12,bounds[3]-bounds[1]+12))
    ImageDraw.Draw(mask).text((6-bounds[0],6-bounds[1]),text,font=face,fill=255,stroke_width=stroke)
    mask=mask.crop(mask.getbbox()).resize((w,h),Image.Resampling.LANCZOS)
    im=art(w,h,c)
    im.putalpha(mask)
    return im


def stamp(im,item,x,y,angle=0):
    if angle:item=item.rotate(angle,resample=Image.Resampling.BICUBIC,expand=True)
    im.alpha_composite(item,(round(x-item.width*.5),round(y-item.height*.5)))


def embossed(im,alpha,x,y,soft,colour,strength):
    a=alpha.filter(ImageFilter.GaussianBlur(soft))
    lay=art(*a.size,colour)
    lay.putalpha(a.point(lambda t:t*strength/255))
    im.alpha_composite(lay,(x,y))


def stock():
    w,h=2048,1280
    im=art(w,h)
    mask=Image.new('L',(w,h))
    pts=[]
    for (x,y),(a,b) in [((83,38),(w-86,38)),((w-38,83),(w-38,h-83)),
                        ((w-83,h-38),(83,h-38)),((38,h-83),(38,83))]:
        n=round(hypot(a-x,b-y))
        field=noise1(R,n,81,8)+noise1(R,n,18,4)+noise1(R,n,4,1.8)+noise1(R,n,1,.91)
        pts+=[(x+(a-x)*i/n+(f if a==x else 0),y+(b-y)*i/n+(f if b==y else 0)) for i,f in enumerate(field)]
        cx=a if x!=a else w-83 if x>w*.5 else 83
        cy=b if y!=b else h-83 if y>h*.5 else 83
        start=(-.5 if b<83 else 0 if a>w-83 else .5 if b>h-83 else 1)*pi
        pts.extend([(cx+cos(t)*R.uniform(41,47),cy+sin(t)*R.uniform(41,47)) for t in np.linspace(start,start+pi/2,45)])
    ImageDraw.Draw(mask).polygon(pts,255)
    edge=mask.filter(ImageFilter.GaussianBlur(26))
    sheet=art(w,h,'#ffeac8')
    sheet.paste('#d39155',mask=ImageChops.invert(edge).point(lambda t:t*.42))
    d=ImageDraw.Draw(sheet)
    for i in range(11000):
        x,y=R.randrange(w),R.randrange(h)
        k=R.choice([1,1,1,2,3])
        d.line((x,y,x+k,y+R.choice([-1,1])),'#e9c79c' if i%3==0 else '#fff3d7',1)
    sheet.putalpha(mask)
    embossed(im,mask,5,11,10,'#210e30',155)
    embossed(im,mask,0,5,2,'#9e6948',245)
    embossed(im,mask,-1,-2,.6,'#fff4c9',246)
    im.alpha_composite(grain(sheet,.68))
    im.save(OUT/'Ivory.png')
    save('Plum',art(768,480,'#4f2953'),.92)


def heading():
    im=art(1260,605)
    for text,w,h,x,y in [('STAGE',945,262,534,150),('CLEAR!',1091,269,699,440)]:
        line=typepiece(text,'georgiaz',w,h,INK,2)
        embossed(im,line.getchannel('A'),x-w//2+1,y-h//2+9,2,'#b97652',119)
        stamp(im,line,x,y)
    save('Heading',im,1.05)
    im=art(592,172)
    stamp(im,typepiece('Wing it!','georgiaz',417,130,INK,4),224,86)
    d=ImageDraw.Draw(im)
    pts=star(514,84,67,5,.57)
    d.polygon(pts,GOLD)
    path(d,pts,INK,10,True)
    save('Signature',im)
    im=art(1230,745)
    d=ImageDraw.Draw(im)
    for x,y,u,v,w in [(188,267,66,208,15),(202,217,97,104,17),(152,331,24,316,17),
                     (135,383,69,403,12),(169,422,106,456,13),(240,458,177,510,10),
                     (940,138,980,53,13),(1004,153,1096,53,16),(1061,178,1165,133,13),
                     (965,519,1044,561,10),(906,541,999,641,16),(846,583,874,642,13),
                     (768,600,771,697,17),(701,621,680,706,12),(593,625,571,692,17),
                     (533,623,501,659,10)]:
        t=hypot(u-x,v-y);dx,dy=(u-x)/t,(v-y)/t
        tip=[(x,y),(u+dy*w/2,v-dx*w/2),(u-dy*w/2,v+dx*w/2)]
        d.polygon(tip,'#e89e2f')
        d.ellipse(disc(u,v,w/2),'#b0573c')
        d.polygon([(x,y),(u+dy*w/2,v-dx*w/2),(u,v)],'#ffc331')
    save('Rays',im)


def mail():
    im=art(806,340)
    d=ImageDraw.Draw(im)
    for j in range(3):
        path(d,[(x,92+j*51-22*sin((x-10)/62)+R.uniform(-1,1)) for x in range(20,590,2)],INK,8)
    st=art(344,344)
    dd=ImageDraw.Draw(st)
    pts=[]
    for i in range(4):
        for x in range(301):
            y=6*sin(x*pi/25)**2
            pts.append([(x+22,22+y),(322-y,x+22),(322-x,322-y),(22+y,322-x)][i])
    dd.polygon(pts,MILK)
    path(dd,pts,INK,7,True)
    dd.rectangle((56,56,288,288),'#c695b7',INK,6)
    dd.rectangle((67,67,277,277),None,'#ebc7cc',2)
    pts=star(173,172,104,5,.56)
    dd.polygon(pts,'#ffc355')
    path(dd,pts,INK,7,True)
    stamp(im,st.resize((279,279),Image.Resampling.LANCZOS),620,166,-16)
    save('Postmark',im)
    im=art(680,350)
    d=ImageDraw.Draw(im)
    for x,y,k in [(300,145,1),(550,273,.48),(85,262,.35)]:
        pts=[(x-199*k,y)]
        for a,b,q in [(-146,0,39),(-89,-18,55),(-3,-44,89),(83,-15,51),(141,-1,37)]:
            pts.extend((x+k*(a+q*cos(t)),y+k*(b+q*sin(t))) for t in np.linspace(pi,2*pi,48))
        pts+=[(x+195*k,y),(x+161*k,y+7*k),(x-191*k,y+6*k)]
        mask=Image.new('L',im.size)
        md=ImageDraw.Draw(mask)
        for a,b,q in [(-146,0,39),(-89,-18,55),(-3,-44,89),(83,-15,51),(141,-1,37)]:
            md.ellipse(disc(x+a*k,y+b*k,q*k),255)
        md.rectangle((x-198*k,y+1,x+197*k,y+150*k),0)
        md.rectangle((x-197*k,y-3,x+195*k,y+3),255)
        im.paste('#9d668e',mask=mask.filter(ImageFilter.MaxFilter(9)))
        im.paste('#f6d9cd',mask=mask)
    for x,y,a,w in [(479,52,-.46,54),(168,205,.37,30)]:
        shape=[(x+(t-.5)*w*2*cos(a)-b*w*sin(a),y+(t-.5)*w*2*sin(a)+b*w*cos(a)) for t,b in [(0,.1),(.33,-.1),(.7,-.18),(1,-.45),(.88,.03),(.6,.29),(.26,.28)]]
        d.polygon(shape,'#d9a8ca')
        path(d,shape,INK,4,True)
    save('SkyInk',im)

def panel():
    im=art(1120,1040)
    d=ImageDraw.Draw(im)
    for a,w,c in [(12,7,INK),(44,4,'#a4648d')]:
        pts=[(a,107),(107,a),(510,a),(560,a+28),(608,a),(1016,a),(1120-a,107),
             (1120-a,491),(1109-a,520),(1120-a,550),(1120-a,936),(1012,1040-a),
             (100,1040-a),(a,940),(a,550),(a+11,520),(a,491)]
        if a==12:d.polygon(pts,'#ffedcc88')
        path(d,jitter(pts+[pts[0]],1.2),c,w)
    for x in (112,1008):
        for y in (107,933):d.polygon(star(x,y,21,4,.32),'#b87855')
    for a,b in [(89,528),(592,1031)]:path(d,jitter([(a,602),(b,602)],1.2),INK,6)
    d.polygon(star(560,602,22,4,.39),'#cf813c')
    save('Frame',im,.45)
    im=art(430,152)
    stamp(im,typepiece('RANK','georgiaz',378,103,INK,1),210,75)
    d=ImageDraw.Draw(im)
    path(d,[(35,139),(223,133),(399,140)],'#b66667',5)
    save('RankTitle',im)
    im=art(240,54)
    d=ImageDraw.Draw(im)
    for x in range(12,235,30):
        d.ellipse(disc(x,27+R.uniform(-2,2),R.uniform(4,6)),INK)
    save('Leader',im)
    im=art(192,192)
    d=ImageDraw.Draw(im)
    d.rounded_rectangle((66,4,125,22),7,INK)
    d.rectangle((86,19,106,42),INK)
    path(d,[(146,51),(161,33)],INK,15)
    path(d,[(150,21),(174,44)],INK,12)
    d.ellipse(disc(96,110,78),INK)
    d.ellipse(disc(96,110,62),'#ffeece')
    for i in range(12):
        a=tau*i/12
        path(d,[(96+54*cos(a),110+54*sin(a)),(96+45*cos(a),110+45*sin(a))],INK,6)
    path(d,[(95,69),(95,111),(125,87)],INK,10)
    d.ellipse(disc(96,110,11),INK)
    save('Timepiece',im)
    im=art(192,192)
    d=ImageDraw.Draw(im)
    pts=[(96+5.5*16*sin(t)**3,87-5.4*(13*cos(t)-5*cos(2*t)-2*cos(3*t)-cos(4*t))) for t in np.linspace(0,tau,192)]
    d.polygon(pts,INK)
    d.arc((26,41,89,114),185,260,'#ac6d8d',7)
    save('Heart',im)
    with Image.open(OUT.parents[2]/'Items/PaperQuill/QuillPickup.png') as atlas:
        feather=atlas.crop((960,atlas.height-192,1152,atlas.height))
        im=art(192,192,INK)
        im.putalpha(feather.getchannel('A'))
        d=ImageDraw.Draw(im)
        path(d,[(x,178-(x-21)*1.31+.0025*(x-21)**2) for x in range(32,151)],'#ffebc9',7)
        save('QuillMark',im)
    im=art(148,148)
    d=ImageDraw.Draw(im)
    d.polygon(star(74,74,72,4,.23),'#e9a024')
    d.polygon(star(74,74,49,4,.2),'#fff2a9')
    save('Spark',im)
    im=art(1352,92)
    d=ImageDraw.Draw(im)
    for x,w in [(4,403),(463,394),(896,434)]:
        path(d,[(x+j,58-31*sin(pi*j/w)+R.uniform(-1.,1.)) for j in range(w)],'#935779',5)
    save('Footline',im)


def medals():
    colors=[
       ('C','#918692','#615565','#b6acb6','#fff2d7','#c9c1bd'),
       ('B','#ac674c','#673c32','#c88b65','#ffe4af','#e6ae7a'),
       ('A','#913f5b','#562240','#c58ecb','#ffebbd','#e09a96'),
       ('S','#4e236b','#32173f','#9563b7','#ffd56b','#b3679e')]
    for letter,wax,rim,ribbon,foil,gloss in colors:
        im=art(620,756)
        x,y=310,298
        for sign in [-1,1]:
            def tail(u,v):return x+sign*u,v
            pts=[tail(61,432),tail(200,423),tail(264,681),tail(165,644),tail(104,727),tail(34,513)]
            d=ImageDraw.Draw(im)
            d.polygon([(u,v+9) for u,v in pts],'#8049386c')
            d.polygon(pts,ribbon)
            d.polygon([pts[0],pts[1],tail(238,566),tail(152,606),tail(79,608)],tint(ribbon,-28))
            d.polygon([pts[3],tail(118,560),tail(70,509),pts[4]],tint(ribbon,-12))
            path(d,pts,rim,13,True)
            for u,v,b,e in [(93,687,52,528),(235,639,192,500)]:
                path(d,[tail(u+9,v),tail(b+11,e)],foil if letter=='S' else tint(ribbon,33),4)
        n=16 if letter!='S' else 18
        def loop(radius,extra=0,offset=0):
            pts=[]
            for a in np.linspace(0,tau,860):
                t=radius+extra*(.56*sin(n*a+.7)+.5*sin(3*a+.4)+.24*sin(6*a))+R.uniform(-1,1)
                pts.append((x+t*cos(a),y+t*.954*sin(a)+offset))
            return pts
        perimeter=loop(264,14)
        alpha=Image.new('L',im.size)
        ImageDraw.Draw(alpha).polygon(perimeter,255)
        embossed(im,alpha,2,17,9,'#451a29',122)
        d=ImageDraw.Draw(im)
        d.polygon([(u,v+12) for u,v in perimeter],rim)
        d.polygon(perimeter,wax)
        path(d,perimeter,rim,13,True)
        for start,span in [(3.23,.96),(4.34,.31),(5.06,.62),(.45,.32)]:
            t=np.linspace(start,start+span,110)
            cloud=[(x+242*cos(a),y+226*sin(a)) for a in t]+[(x+(242-12*sin((a-start)*pi/span))*cos(a),y+(226-10*sin((a-start)*pi/span))*sin(a)) for a in t[::-1]]
            d.polygon(cloud,gloss)
        d.ellipse(disc(x,y+1,210),tint(rim,8))
        d.ellipse(disc(x,y-1,202),wax,foil,7 if letter!='S' else 10)
        if letter=='S':
            for i in range(72):
                a=tau*i/72
                if abs(sin(a))>.72:d.ellipse(disc(x+171*cos(a),y+171*sin(a),2.8),foil)
            for sign in [-1,1]:
                for i in range(5):
                    a=-.52+i*.213
                    u=x+sign*145*cos(a)
                    v=y+152*sin(a)
                    shape=[(u,v+33),(u+sign*13,v+7),(u+sign*12,v-18),(u-sign*15,v-35),(u-sign*12,v-5)]
                    d.polygon(shape,foil)
                path(d,[(x+sign*145*cos(a),y+152*sin(a)) for a in np.linspace(-.67,.62,30)],foil,6)
            d.polygon(star(x,y-130,34,4,.4),foil)
            d.polygon(star(x,y+135,19,4,.4),foil)
        height=171 if letter=='S' else 182
        width={'C':177,'B':180,'A':214,'S':152}[letter]
        glyph=typepiece(letter,'georgiab',width,height,foil,0)
        embossed(im,glyph.getchannel('A').filter(ImageFilter.MaxFilter(11)),x-width//2,y-height//2+10,3,rim,245)
        stamp(im,glyph,x,y+3)
        save('Seal'+letter,im,.9)


def press():
    import wave
    rate=44100
    t=np.arange(int(.24*rate))/rate
    noise=np.random.default_rng(152).normal(size=len(t))
    thud=.53*np.sin(tau*(164*t-234*t*t))*np.exp(-31*t)
    rustle=np.convolve(noise,np.hanning(15)/7,mode='same')
    audio=thud+rustle*(.52*np.exp(-84*t)+.13*np.exp(-((t-.045)/.022)**2))
    audio*=np.minimum(1,t*750)*np.minimum(1,(.24-t)*65)
    with wave.open(str(OUT/'SealPress.wav'),'wb') as wav:
        wav.setparams((1,2,rate,0,'NONE','not compressed'))
        wav.writeframes((audio.clip(-1,1)*32767).astype('<i2').tobytes())


if __name__=='__main__':
    stock()
    heading()
    mail()
    panel()
    medals()
    press()
