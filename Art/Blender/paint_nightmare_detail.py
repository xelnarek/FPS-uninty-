"""Original detail atlas: fissured ivory, bruised flesh, obsidian chitin.
Shared linear normal and R-metal/G-AO/A-smoothness maps. No borrowed art.
"""
import math,re,uuid
from pathlib import Path
import numpy as np
from PIL import Image
root=Path(__file__).resolve().parents[2];out=root/'Assets/Resources/NightmareArt';templates=out.parent/'BlenderEnemies'
N=512
y,x=np.mgrid[0:N,0:N].astype(float)/N
u=(x*3)%1; v=1-y; band=np.minimum(2,(x*3).astype(int))
# Long keratin growth, branching fissures, marrow veins and pores.
warp=.025*np.sin(2*math.pi*(5*u+3*v))+.018*np.sin(2*math.pi*(9*u-7*v))
veins=np.exp(-((np.sin(2*math.pi*(3.2*u+1.6*v+warp*5)))/.115)**2)
branch=np.exp(-((np.sin(2*math.pi*(9*u-4*v+warp*8)))/.095)**2)*(.5+.5*np.cos(2*math.pi*(3*u+2*v)))
pores=np.maximum(0,np.cos(2*math.pi*(39*u+21*v+warp*9))*np.cos(2*math.pi*(25*u-34*v)))**9
ridges=.5+.5*np.sin(2*math.pi*(8*v+.17*np.sin(2*math.pi*5*u)))
grain=.5+.5*np.sin(2*math.pi*(51*u+67*v))*np.cos(2*math.pi*(73*u-45*v))
fissure=np.clip(.81*veins+.42*branch+.24*pores,0,1)
pal=np.array([[.70,.57,.40],[.38,.075,.075],[.24,.19,.22]])[band]
edge=np.array([[.90,.77,.57],[.60,.19,.11],[.47,.38,.30]])[band]
dark=np.array([[.22,.065,.044],[.09,.016,.030],[.07,.037,.045]])[band]
color=pal*(.76+.18*ridges+.14*grain)[...,None]
color=color*(1-fissure[...,None]*.87)+dark*fissure[...,None]*.87
wear=np.clip((1-fissure)*np.maximum(0,ridges-.69)*1.5,0,.4)
color=color*(1-wear[...,None])+edge*wear[...,None]
h=.19*ridges-.24*fissure-.10*pores+.024*grain
dx=np.gradient(h,axis=1)*7;dy=np.gradient(h,axis=0)*7
normal=np.stack((-dx,dy,np.ones_like(h)),axis=2);normal/=np.linalg.norm(normal,axis=2)[...,None]
metal=np.clip(np.array([.02,.01,.25])[band]+.10*wear-.13*fissure,0,1)
ao=np.clip(.97-.48*fissure-.15*pores,.35,1)
smooth=np.clip(np.array([.31,.53,.42])[band]+.17*wear-.15*fissure,.14,.72)
packed=np.stack((metal,ao,np.zeros_like(ao),smooth),2)
for name,data,template in [('DetailAlbedo.png',color,'SpiderPlating.jpg.meta'),('DetailNormal.png',normal*.5+.5,'SpiderNormal.png.meta'),('DetailPacked.png',packed,'SpiderPacked.png.meta')]:
    Image.fromarray(np.uint8(np.clip(data,0,1)*255+.5)).save(out/name,optimize=True)
    t=(templates/template).read_text();g=uuid.uuid5(uuid.NAMESPACE_URL,'ember/nightmare-160/'+name).hex
    t=re.sub(r'^guid: [0-9a-f]{32}$','guid: '+g,t,flags=re.M)
    t=re.sub(r'maxTextureSize: \d+','maxTextureSize: 512',t)
    (out/(name+'.meta')).write_text(t)
print('Nightmare detail atlas generated, 3 x 512²')
