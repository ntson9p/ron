"""Compile deterministic 3-D cumulus density fields into light, extinction and shadow data.
Run python tools/weather.py with NumPy and SciPy. All dimensions are in volume cells.
"""
from pathlib import Path
import gzip, struct
import numpy as np
from scipy.ndimage import zoom, gaussian_filter, shift
from math import cos,sin

width,depth,height=384,216,136
shape=(height,depth,width)
Y,Z,X=np.ogrid[:height,:depth,:width]
Y,Z,X=[(v-(n-1)*.5).astype('f') for v,n in zip((Y,Z,X),shape)]
def project(seed):
    rng=np.random.default_rng(seed*83+415)
    def noise(scale):
        grid=rng.standard_normal(tuple(round(x/scale)+1 for x in shape),dtype='f')
        return zoom(grid,np.divide(shape,grid.shape),order=1,prefilter=False)
    # Scattered convective lobes and their smaller satellites.
    mass=np.full(shape,-1000,'f')
    def puff(x,z,y,w,d,h):
        nonlocal mass
        field=1-((X-x)/w)**2-((Z-z)/d)**2-((Y-y)/h)**2
        np.maximum(mass,field*min(w,h,d)*.5,out=mass)
    for i in range(6):
        x=(i-2.5)*45+rng.uniform(-8,8)
        z=rng.uniform(-24,24)
        r=rng.uniform(24,42)*(1.17 if 1<=i<=4 else .84)
        h=r*(rng.uniform(.62,1.17) if seed%3 else .63)
        puff(x,z,h-36,r*1.36,r*1.25,h)
        for j in range(8):
            a=j*2.4
            v=r*rng.uniform(.26,.69)
            puff(x+cos(a)*r,z+sin(a)*r,h*rng.uniform(.16,1.4)-31,v*1.2,v,v*.88)
    for j in range(38):
        x=rng.uniform(-159,159)
        z=rng.uniform(-78,78)
        r=rng.uniform(4,16)
        puff(x,z,-34+r,r*1.65,r,r*.66)
    for period,weight in [(37,5.9),(19,4.55),(10,3.6),(5,2.55),(2.5,1.69),(1.4,.92)]:
        mass+=weight*noise(period)
    # Edge taper keeps billows inside the sampling volume.
    mass=np.clip((mass+1.25)*.083,0,1)
    for coord,side in ((X,width),(Z,depth),(Y,height)):
        mass*=np.clip((side/2-abs(coord)-2)/14,0,1)
    mass*=np.clip((Y+51)/20,0,1)
    # Project parallel sunlight and integrate attenuated in-scattering down through the field.
    illum=np.zeros_like(mass)
    light=np.zeros((depth,width),'f')
    skylight=light.copy()
    ground=light.copy()
    for iy in range(height-1,-1,-1):
        layer=mass[iy]
        light=shift(light,(.185,-.98),order=1,prefilter=False)
        illum[iy]=.46*np.exp(-light*.104)+.24*np.exp(-light*.021)+.3*np.exp(-skylight*.082)
        light+=layer
        skylight+=layer
        alt=iy-(height-1)*.5
        ground+=shift(layer,(.185*alt,-.98*alt),order=1,prefilter=False)
    shadow=gaussian_filter(1-np.exp(-ground*.095),5.7)
    # The view ray is identical to Godot's fixed camera, integrated back to front.
    scatter=np.zeros((depth,width),'f')
    opacity=scatter.copy()
    for iz in range(depth):
        offset=(iz-(depth-1)*.5)*sin(.59)
        y=(height-1)*.5+(offset-Z[0,:,0])/cos(.59)
        a=np.clip(y.astype(int),0,height-2)
        u=np.clip(y-a,0,1)[:,None]
        def sample(field):return field[a,iz]*(1-u)+field[a+1,iz]*u
        absorb=1-np.exp(-.112*sample(mass))
        scatter+=(sample(illum)-scatter)*absorb
        opacity+=(1-opacity)*absorb
    light=np.clip(scatter/np.maximum(.0001,opacity),0,1)
    print('Cloud',seed,'mean coverage',round(float(opacity.mean()),3),flush=True)
    return (np.clip(np.stack([light,opacity,shadow],axis=-1),0,1)*255+.5).astype('uint8')
if __name__=='__main__':
    target=Path(__file__).resolve().parents[1]/'assets/tide/weather.dat'
    with gzip.GzipFile(str(target),'wb',compresslevel=6,mtime=0) as f:
        f.write(struct.pack('<iii',width,depth,6))
        for i in range(6):f.write(project(i).tobytes())
