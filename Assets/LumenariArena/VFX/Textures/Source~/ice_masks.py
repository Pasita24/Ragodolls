"""Small editable mask source for Ice Bolt. Python standard library only."""
import math
import struct
import zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SIZE = 128

def saturate(value):
    return min(1, max(0, value))

def smoke(x, y):
    clouds = ((-.28,.06,.52),(.16,.28,.37),(.25,-.24,.42),(-.14,-.33,.36),(.04,.03,.49))
    lobes = [math.exp(-3.4*((x-a)**2+(y-b)**2)/w**2) for a,b,w in clouds]
    grain = .73+.14*math.sin(x*18+y*12)+.09*math.cos(y*29-x*11)+.04*math.cos(x*47+y*32)
    return saturate(max(lobes)*.68+sum(lobes)*.28)*grain*saturate((1-math.hypot(x,y))*4)

def glow(x, y):
    return saturate(1-math.hypot(x,y))**2.4

def glint(x, y):
    spikes=max(saturate(1-abs(y)*16)*saturate(1-abs(x)),
               saturate(1-abs(x)*19)*saturate(1-abs(y))**1.4)
    return max(spikes*.85,saturate(1-math.hypot(x,y)*3)**2)

def trail(x,y):
    width=.13+.74*saturate((x+1)*.53)
    return saturate(1-abs(y)/width)**1.3*saturate((x+1)*3)*saturate((1-x)*5)

def ring(x,y):
    angle=math.atan2(y,x)
    radial=math.hypot(x,y)
    edge=.72+.025*math.sin(angle*13)+.018*math.sin(angle*7)
    return saturate(1-abs(radial-edge)*19)*(.65+.35*math.cos(angle*5)**2)

def noise(x,y):
    return .5+.21*math.sin(9*x+11*y)*math.cos(13*y-5*x)+.17*math.sin(x*22+y*34)+.09*math.cos(45*x-21*y)

def write(name, function, noise_only=False):
    def chunk(kind,data):
        return struct.pack(">I",len(data))+kind+data+struct.pack(">I",zlib.crc32(kind+data))
    rows=bytearray()
    for j in range(SIZE):
        rows.append(0)
        for i in range(SIZE):
            v=round(saturate(function(2*i/(SIZE-1)-1,2*j/(SIZE-1)-1))*255)
            rows.extend((v,v,v,255) if noise_only else (255,255,255,v))
    header=struct.pack(">IIBBBBB",SIZE,SIZE,8,6,0,0,0)
    (ROOT/(name+".png")).write_bytes(b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",header)+chunk(b"IDAT",zlib.compress(rows,9))+chunk(b"IEND",b""))

for name,shape in (("T_Ice_ColdVapor",smoke),("T_Ice_Falloff",glow),
                   ("T_Ice_Stretch",trail),("T_Ice_Glint",glint),("T_Ice_Ring",ring),("T_Ice_FlowNoise",noise)):
    write(name,shape,shape is noise)
