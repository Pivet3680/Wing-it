"""Stage 1-1 월드 공간의 빛, 잎그늘 및 공기층을 만든다. 원화는 읽거나 수정하지 않는다."""
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

out = Path(__file__).resolve().parents[2]/"Assets/_WingIt/Art/Environment/MeadowLight"
out.mkdir(parents=True, exist_ok=True)
W, H = 2048, 512
rng = np.random.default_rng(817)
x = np.linspace(-43, 53, W, dtype='f')[None, :]
y = np.linspace(12, -12, H, dtype='f')[:, None]


def smooth(a, b, t):
    u = np.clip((t-a)/(b-a), 0, 1)
    return u*u*(3-2*u)


def bell(t):
    return np.exp(-t*t)


def noise(w, h):
    n = Image.fromarray(rng.normal(size=(h, w)).astype('f'))
    return np.array(n.resize((W,H), Image.Resampling.BICUBIC))


def leaves():
    mask = Image.new('L', (W,H))
    d = ImageDraw.Draw(mask)
    for _ in range(580):
        cx,cy = rng.uniform(0,W),rng.uniform(0,H)
        for _ in range(rng.integers(5,16)):
            a,b = cx+rng.normal()*14,cy+rng.normal()*7
            r = rng.uniform(2,10)
            d.ellipse((a-r,b-r*.51,a+r,b+r*.51),int(rng.uniform(115,255)))
    soft = np.asarray(mask.filter(ImageFilter.GaussianBlur(1.6)))/255
    return np.clip(soft*1.23+noise(194,64)*.08,0,1)


# 햇살은 왼쪽 위에서 들어오고 나무 뒤로 오른쪽에 그늘이 길어진다.
u = x+.48*(y+4.7)
shade = np.clip(.39*bell((u+1.6)/1.5)+.42*bell((u-15.2)/1.7)+
                .9*bell((u-20.6)/4.55)+.67*bell((u-25.6)/2.1)+
                .94*bell((u-39)/4.9),0,1)
woods = smooth(9,17,x)
patch = leaves()
air = noise(42,10)
sun = np.clip(.79+.115*np.sin(u*1.1)+.048*air-.15*shade,0,1)
dapple = np.clip(shade*(.32+.49*patch+.16*noise(86,34))+.06*patch,0,1)
sun *= 1-.20*woods*smooth(2,4,y)
# 종이 단면과 잔디 밑의 그늘
top = np.select([x < -4.121,x < -1.121,x < 12.379],[-4.70,-3.20,-1.70],default=-4.70)
depth = top-y
# 인물 높이에서는 반사광이 닿고 표면 가까이에 잎그늘이 모인다.
bounce = smooth(.04,.96,-depth)
sun = sun*(1-.75*bounce)+.66*bounce
dapple *= 1-.83*bounce
holes = smooth(.35,.76,patch) * shade * bell((depth-.13)/.85)
dapple *= 1-.92*holes
sun = np.clip(sun+.42*holes,0,1)
ao = .34*smooth(.22,3.85,depth)+.17*bell((depth-.45)/.16)
for wall in [-4.121,-1.121]:
    z = -3.20 if wall < -3 else -1.70
    ao += .32*bell((x-wall+.145)/.24)*smooth(z-.08,z-.32,y)*smooth(z-1.98,z-1.43,y)
# 말뚝, 울타리, 깃발, 식생, 나무뿌리에 밀착된 그림자
anchors = [(-33.55,.35),(-33.2,.28),(-32.5,.3),(-31.8,.18),(-30.9,.18),
           (-30,.18),(-29.1,.18),(-23.65,.43),(-19.2,.25),(-18.4,.38),
           (-11.1,.24),(-10.2,.73),(-6.52,.32),(-4.7,.32),(-2.4,.7),
           (1.38,.23),(10.8,.23),(13.8,.58),(14.7,.81),(17.5,.95),
           (18.9,1.24),(20,.47),(21,.45),(22.4,.43),(24.1,.9),(27.4,.38),
           (30.8,.27),(34.9,1),(35.8,.7),(37.2,1),(38.6,.95),(42.1,1.3)]
for ax, width in anchors:
    z = float(top[0,np.abs(x[0]-ax).argmin()])
    stamp = slice(max(0,int((ax-3*width+43)*W/96)), int((ax+4*width+43)*W/96))
    dx = x[:,stamp]-ax
    ao[:,stamp] += .53*bell(dx/width)*bell((y-z+.023)/.108)
    ao[:,stamp] += .23*bell((dx-width*.94)/(width*1.6))*bell((y-z+.072)/.14)
ao = np.clip(ao,0,.78)
mask = np.stack([sun,ao,dapple],axis=2)
Image.fromarray(np.uint8(mask*255)).save(out/'Canopy.png')

# 원경의 대기색
def rgba(name,rgb,opacity,scale=1):
    a = np.clip(opacity,0,1)
    img = np.empty((H,W,4),dtype='f')
    img[:,:,:3] = rgb
    img[:,:,3] = a*255
    im = Image.fromarray(np.uint8(np.clip(img,0,255)))
    if scale>1:
        im = im.resize((W//scale,H//scale),Image.Resampling.LANCZOS)
    im.save(out/(name+'.png'))


mist = (.098+.113*woods)*bell((y+2.15)/4.3)*(.92+.06*air)
haze = np.array([255,232,175]) + smooth(-20,8,x)[:,:,None]*np.array([-75,3,70])
rgba('Distance',haze,mist,2)

# 나무 층 앞의 부드러운 빛줄기. 능선 위쪽에서는 부드럽게 사라진다.
light = .13*bell((u+29)/5.8)+.065*bell((u+9)/4.6)
for center, width, strength in [(-30,1.3,.104),(-26,.45,.069),(-11,1.3,.088),
        (-3.5,.7,.054),(12.4,1.15,.12),(15.7,.56,.08),(18.4,.89,.238),
        (21.6,.45,.148),(24.2,.88,.178),(29.8,1.34,.12),(34.0,.66,.10),(40,1.3,.12)]:
    v = (u-center)/(width*np.clip(.9-y*.058,.38,1.22))
    light += strength*(.43*bell(v)+.49*bell(v*2.15)+.55*bell((v-1.21)*4)+.33*bell((v+.92)*8))
light *= (.95+.06*air)*smooth(-5.6,-1.9,y)*smooth(9,3.1,y)
light += .115*bell((x+34)/6)*bell((y-4.6)/5.2)
light += .069*woods*bell((u-20.5)/6.7)*bell((y-1.85)/3.7)
# 수관 아래의 푸른 반그늘
under = woods*(.225*bell((y+3.6)/2.15)+.073*bell((y+.9)/3))*shade
alpha = light+under*(1-light)
rgb = (light[:,:,None]*[255,238,162]+(under*(1-light))[:,:,None]*[38,72,94])/np.maximum(alpha[:,:,None],.00001)
rgba('Sunbeams',rgb,alpha)

def soft_sprite(name,w,h,color,falloff):
    v,hz = np.mgrid[-1:1:h*1j,-1:1:w*1j]
    im = np.zeros((h,w,4),np.uint8)
    im[:,:,:3] = color
    im[:,:,3] = np.uint8(255*np.clip(falloff(hz,v),0,1))
    Image.fromarray(im).save(out/(name+'.png'))


soft_sprite('Contact',192,48,[40,26,48],lambda x,y:
            .75*bell((x+.1)*2.3)*bell(y*2.9)+.31*bell((x-.13)*1.87)*bell(y*1.9))
soft_sprite('Pollen',48,48,[255,248,186],lambda x,y:
            .97*bell(x*3.12)*bell(y*3.12)+.30*bell(x*1.85)*bell(y*1.85))