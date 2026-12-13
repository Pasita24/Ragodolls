"""Procedural, editable mono WAV masters for six Glacial Spear audio cues."""
from pathlib import Path
from math import sin, exp, pi, sqrt
import random
import struct
import wave

RATE=48000
AUDIO=Path(__file__).resolve().parent.parent/"Audio"
LENGTHS={"Charge":.80,"Release":.47,"Travel":.64,"Impact":.72,"IceEruption":.98,"Residual":1.42}

def ring(t,f):
    return sin(2*pi*t*f)+.32*sin(2*pi*t*f*1.47)+.18*sin(2*pi*t*f*2.12)

def tick(t,start,f):
    age=t-start
    return ring(age,f)*exp(-age*53) if age>=0 else 0

for stage,duration in LENGTHS.items():
    rng=random.Random(97+sum(map(ord,stage)))
    low=0.
    frames=bytearray()
    for i in range(int(duration*RATE)):
        t=i/RATE
        x=t/duration
        white=rng.uniform(-1,1)
        low+=.055*(white-low)
        attack=min(1,t/.009)
        gate=attack*min(1,(duration-t)/.060)
        noise=white*.38+low*.82
        if stage=="Charge":
            signal=(.15*ring(t,178+79*x)+.073*sin(2*pi*(670*t+520*t*t)))*x**.61
            signal+=.09*(tick(t,.23,1530)+tick(t,.49,2120)+tick(t,.67,2560))+.14*noise*x*x
        elif stage=="Release":
            signal=.39*sin(2*pi*(151*t-76*t*t))*exp(-t*16)+.42*noise*exp(-t*7)
            signal+=.13*ring(t,905-420*x)*exp(-t*9)
        elif stage=="Travel":
            signal=(.34*noise+.09*ring(t,203+31*sin(t*19)))*(1-x)**1.2
        elif stage=="Impact":
            signal=.48*sin(2*pi*(93*t-29*t*t))*exp(-t*11)+.41*noise*exp(-t*8)
            signal+=.18*(tick(t,.020,940)+tick(t,.074,1431)+tick(t,.143,1810))
        elif stage=="IceEruption":
            signal=.23*ring(t,130)*exp(-t*5)*(1+.48*sin(t*77))
            signal+=.13*sum(tick(t,s,f) for s,f in ((0,690),(.08,1010),(.15,1510),(.22,2120),(.34,1190),(.45,1830)))
            signal+=.25*noise*exp(-t*6)
        else:
            signal=.072*ring(t,398)*exp(-t*2.9)+.12*noise*(1-x)**1.5
            signal+=.055*(tick(t,.15,1770)+tick(t,.38,2360)+tick(t,.62,3010))
        value=int(32767*max(-.89,min(.89,signal*gate)))
        frames.extend(struct.pack("<h",value))
    with wave.open(str(AUDIO/f"SFX_GlacialSpear_{stage}.wav"),"wb") as file:
        file.setparams((1,2,RATE,0,"NONE","not compressed"))
        file.writeframes(frames)
