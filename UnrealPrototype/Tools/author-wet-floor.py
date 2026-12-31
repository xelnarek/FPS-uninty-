"""Generate one deterministic arena-space wetness mask; no external dependencies."""
from pathlib import Path
import math
import random
import struct
import zlib

SIZE = 1024
RADIUS = 36.0
UV_SCALE = .27
UV_CENTER = 12.0
SEED = 81731
COUNT = 44


def smooth(a, b, x):
    t = min(1.0, max(0.0, (x-a)/(b-a)))
    return t*t*(3-2*t)


def mask():
    """UV0 range [2.28,21.72] maps to the mask [0,1], with no repeat."""
    rnd = random.Random(SEED)
    pixels = bytearray(SIZE*SIZE)
    meter_per_pixel = 2*RADIUS/SIZE
    for _ in range(COUNT):
        angle = rnd.uniform(0, 2*math.pi)
        radius = rnd.uniform(.08, .88)**.5*30
        x,y = radius*math.cos(angle),radius*math.sin(angle)
        major,minor = rnd.uniform(1.8,4.2),rnd.uniform(.8,2.1)
        rotation = rnd.uniform(0,2*math.pi)
        cosr,sinr = math.cos(rotation),math.sin(rotation)
        phases = [rnd.uniform(0,2*math.pi) for _ in range(3)]
        bound = 1.38*major
        lo_x=max(0,int((x-bound+RADIUS)/meter_per_pixel))
        hi_x=min(SIZE,int((x+bound+RADIUS)/meter_per_pixel)+1)
        lo_y=max(0,int((y-bound+RADIUS)/meter_per_pixel))
        hi_y=min(SIZE,int((y+bound+RADIUS)/meter_per_pixel)+1)
        for py in range(lo_y,hi_y):
            dy=(py+.5)*meter_per_pixel-RADIUS-y
            for px in range(lo_x,hi_x):
                dx=(px+.5)*meter_per_pixel-RADIUS-x
                wx,wy=dx+x,dy+y
                edge=1-smooth(31.5,34.0,math.hypot(wx,wy))
                if edge<=0: continue
                u=(cosr*dx+sinr*dy)/major
                v=(-sinr*dx+cosr*dy)/minor
                theta=math.atan2(v,u)
                # Several low-frequency lobes prevent repeated circular decal edges.
                shape=1+.13*math.cos(3*theta+phases[0])+.07*math.sin(5*theta+phases[1])+.05*math.cos(9*theta+phases[2])
                d=math.hypot(u,v)/shape
                # Damp halo blends into dry stone, center reaches water-film response.
                wet=(1-smooth(.62,1.12,d))*edge
                idx=py*SIZE+px
                pixels[idx]=max(pixels[idx],round(wet*255))
    return bytes(pixels)


def png(data):
    def chunk(tag, b):
        return struct.pack('>I',len(b))+tag+b+struct.pack('>I',zlib.crc32(tag+b)&0xffffffff)
    # RGB rather than a palette: supported by UE PNG importer. All channels equal.
    scanlines=b''.join(b'\0'+bytes(c for v in data[y*SIZE:(y+1)*SIZE] for c in (v,v,v)) for y in range(SIZE))
    return b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',SIZE,SIZE,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(scanlines,9))+chunk(b'IEND',b'')


if __name__ == '__main__':
    dest=Path(__file__).resolve().parents[1]/'SourceAssets/WetFloor/AbyssWetness.png'
    dest.write_bytes(png(mask()))
    print(dest, dest.stat().st_size)
