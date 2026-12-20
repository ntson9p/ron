"""Rebuild original terrain albedo, tactical map and particle atlases. Requires NumPy and Pillow."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
import numpy as np
from math import sin, cos, pi

OUT=Path(__file__).resolve().parent.parent / 'assets'
rng=np.random.default_rng(71)
N=2048
def noise(n, size=N):
    a=rng.normal(size=(n,n)).astype('f')
    return np.asarray(Image.fromarray(a).resize((size,size),Image.Resampling.BICUBIC))

def river(z):
    return .16*z+4*np.cos(.09*z)+2*np.sin(.055*z)
def width(z):
    return 4.35+.62*np.cos(.215*z)+.43*np.sin(.47*z)
def uv(x,z):
    return (int((x+88)*N/176),int((z+88)*N/176))

def terrain():
    z,x=np.mgrid[-88:88:complex(N),-88:88:complex(N)].astype('f')
    a,b,c,d=noise(16),noise(52),noise(180),noise(750)
    grit=rng.standard_normal((N,N),dtype=np.float32)
    land=Image.new('RGB',(N,N))
    def put(rgb):
        nonlocal land
        land=Image.fromarray(np.clip(rgb,0,255).astype('uint8'))
    def mix(rgb,color,amt):
        return rgb+(np.array(color,dtype='f')-rgb)*np.clip(amt,0,1)[:,:,None]
    # Broken fields of wild grass, sand and heather.
    meadow=.34+.22*a+.13*b+.09*c+.05*d
    rgb=mix(np.array([82,124,76],dtype='f'),[192,178,90],meadow)
    rgb=mix(rgb,[63,108,80],.23-.2*b+.1*d)
    rgb=mix(rgb,[178,142,83],np.maximum(0,b+.35*c+.14*d-1.1)*.35)
    bank=np.abs(x-river(z))-width(z)+c*.16+d*.08
    rgb=mix(rgb,[66,115,70],1-bank*.27)
    rgb=mix(rgb,[198,174,123],1.55-bank*.99)
    rgb=mix(rgb,[108,113,90],.44-bank*1.3)
    lane=Image.new('L',(N,N))
    tracks=Image.new('L',(N,N))
    for f in (-1,1):
        roads=[[(17,-83),(19,-54),(25,-37),(29,-21),(33,-10),(30,0),(23,13),(28,26),(39,44),(26,90)],
               [(3,0),(18,0),(31,0),(48,6),(67,4),(89,13)],
               [(0,-29),(20,-29),(25,-31),(39,-28),(48,-21),(59,-18),(86,-44)],
               [(0,29),(16,29),(25,25),(43,31),(62,43),(90,31)],
               [(43,-28),(46,-17),(41,-8),(47,6),(39,16),(42,30)],
               [(15,0),(14,-13),(15,-24),(19,-29)],
               [(14,0),(16,14),(18,29)]]
        for road in roads:
            for lyr,wid in [(lane,42),(tracks,19)]:
                p=[uv(f*i,j) for i,j in road]
                ImageDraw.Draw(lyr).line(p,fill=255,width=wid,joint='curve')
    mask=np.asarray(lane.filter(ImageFilter.GaussianBlur(9)))/255.
    paths=(mask-.23+.09*c+.052*d+.05*grit)*1.6*np.clip(bank,0,1)
    rgb=mix(rgb,[189,156,102],paths)
    line=np.asarray(tracks.filter(ImageFilter.GaussianBlur(2)))/255.
    rgb+=((.34-np.abs(.5-line))*37*mask+6*a+6*c+6*d+8*grit)[:,:,None].astype('f')
    put(rgb)
    brush=ImageDraw.Draw(land,'RGBA')
    for i in range(142000):
        u,v=rng.integers(3,N-4,size=2)
        if paths[v,u]>.65 or bank[v,u]<.5:
            col=(254,234,186,110) if i%3 else (69,59,39,70)
            brush.line((u,v,u+int(i%4),v+1),fill=col)
        else:
            brush.line((u,v,u+int(i%3)-1,v-2-i%2),fill=(32,65,40,52))
            brush.line((u+1,v,u+2,v-2),fill=(243,235,147,78))
            if i%19==0: brush.ellipse((u,v,u+1,v+1),fill=(255,231,133,202))
    land.save(OUT/'meadow.png',compress_level=3)
    mini=mix(np.asarray(land).astype('f'),[48,123,140],.8-bank)
    Image.fromarray(np.clip(mini,0,255).astype('uint8')).resize((320,320),Image.Resampling.LANCZOS).save(OUT/'chart.png')

def effects():
    # Three reusable film strips, 16 frames per row, generated from seeded 3D-looking billows.
    s=128
    sheet=Image.new('RGBA',(8*s,8*s))
    y,x=np.mgrid[-1:1:complex(s),-1:1:complex(s)]
    for kind in range(4):
        points=rng.random((23,5))
        a=noise(15,s)*.05+noise(42,s)*.018
        for f in range(16):
            t=f/16
            h=np.zeros((s,s))
            for i,(angle,r,spread,speed,off) in enumerate(points):
                angle=angle*2*pi
                dist=(.12+.5*t**.55)*r
                px=x-dist*cos(angle)
                py=y-dist*sin(angle)*(.6 if kind==1 else 1)+(.22*t if kind==0 else 0)
                rad=(.10+.22*spread)*(.32+1.08*t**.45)
                q=1-(np.sqrt(px**2+py**2)+np.roll(a,int(t*speed*20),axis=0))/rad
                h=np.maximum(h,q+off*.08)
            shade=np.clip(.45+np.gradient(h,axis=0)*2.8+h*.48-y*.29,0,1)
            alpha=np.clip(h*3.6,0,1)*(1-t**2.2)
            color=np.zeros((s,s,3))
            if kind in (0,1):
                color[:]=[49,49,51] if kind==0 else [138,103,66]
                color+=shade[:,:,None]*([124,119,107] if kind==0 else [107,114,109])
                alpha*=.8
            if kind==2:
                heat=np.clip(h+1.12-t*2,0,1)
                color[:,:,0]=57+198*np.clip(heat*2.7,0,1)
                color[:,:,1]=41+192*heat**1.6
                color[:,:,2]=35+122*heat**4
            if kind==3:
                r=np.sqrt(x*x+y*y)
                color[:]=[255,251,231]
                alpha=np.exp(-r*r*5)*(1-t)**2+np.exp(-((r-t*.92)*30)**2)*(1-t)
            rgba=np.dstack((color,np.clip(alpha*255,0,255)))
            sheet.paste(Image.fromarray(rgba.astype('uint8')),(f%8*s,(kind*2+f//8)*s))
    sheet.save(OUT/'bursts.png')
    r=np.clip(1-(x*x+y*y),0,1)
    Image.fromarray(np.dstack((r*0+12,r*0+24,r*0+26,187*r**1.65)).astype('uint8')).save(OUT/'shade.png')

if __name__=='__main__':
    terrain()
    effects()
