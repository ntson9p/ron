"""Bake translucent gas fields for the naval impact shader. Run with NumPy and SciPy."""
from pathlib import Path
import gzip
import numpy as np
from scipy.ndimage import zoom, gaussian_filter

N = 192
rng = np.random.default_rng(18304)
def field(n):
    return zoom(rng.standard_normal((n,n,n), dtype=np.float32), (96/n,N/n,N/n),order=1)
def puff():
    z,y,x=np.ogrid[-1:1:96j,-1:1:complex(N),-1:1:complex(N)]
    z,y,x=(v.astype('f') for v in (z,y,x))
    # Distort the surface of overlapping rising lobes, then integrate the gas
    # along camera rays. Sunlight reaches the volume from the upper right.
    r2=x*x+y*y+z*z
    edge=.57-np.sqrt(r2)
    for i in range(23):
        u=rng.uniform(0,6.2832)
        d=rng.uniform(.26,.55)
        a,b,c=d*np.cos(u),d*np.sin(u),rng.uniform(-.28,.4)
        edge=np.maximum(edge,rng.uniform(.23,.34)-np.sqrt((x-a)**2+(y-b)**2+(z-c)**2))
    n=field(7)*.074
    soot=field(6)*.42
    for k,w in ((13,.072),(25,.044),(49,.03),(95,.016),(149,.007)):
        f=field(k)
        n+=w*(.46-np.abs(f))
        soot+=w*4*f
    rho=np.clip((edge+n)*7,0,1)*np.clip((.94-r2)*5,0,1)
    alpha=1-np.exp(-rho*.39)
    sun=np.zeros((N,N),'f')
    light=sun.copy()
    emission=sun.copy()
    depth=sun.copy()
    for i in reversed(range(96)):
        sun=np.roll(sun,(1,-2),(0,1))
        sun[:1]=0
        sun[:,-2:]=0
        sun+=rho[i]*.22
        vis=alpha[i]*np.exp(-depth)
        light+=vis*np.exp(-sun)
        emission+=vis*(.76+.42*soot[i]+n[i]*2-.55*r2[i])
        depth+=rho[i]*.39
    a=1-np.exp(-depth)
    heating=gaussian_filter(a,9)
    return np.stack((light/(.001+a),emission/(.001+a),heating,a),-1)

if __name__=='__main__':
    texture=np.concatenate([puff() for _ in range(6)],axis=0)
    out=Path(__file__).resolve().parents[1]/'assets/tide/billows.dat'
    out.write_bytes(gzip.compress((255*np.clip(texture,0,1)).astype('u1').tobytes(),mtime=0))
    print(out, out.stat().st_size)
