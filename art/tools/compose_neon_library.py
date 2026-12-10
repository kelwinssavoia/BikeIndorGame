"""Render the two constant-tempo masters for the Circuito Neon music library."""
import numpy as np
from compose_neon import encode, section, rate, tau

encode("BoulevardClub",np.concatenate([section(128,1),section(128,3)]))

# Glassy electric piano, walking bass and a swung rim pattern, in D minor.
bpm=120
beat=60/bpm
pcm=np.zeros((round(64*beat*rate),2))
rng=np.random.default_rng(34)

def event(start, duration, voice, pan=0):
    i=round(start*beat*rate)
    n=min(round(duration*beat*rate),len(pcm)-i)
    t=np.arange(n)/rate
    env=np.minimum(1,t*180)*np.minimum(1,(n-np.arange(n))/(.012*rate))
    pcm[i:i+n]+=((voice(t)*env)[:,None]*np.array([1-pan,1+pan]))

def keys(midi):
    f=440*2**((midi-69)/12)
    return lambda t: np.exp(-t*3)*(np.sin(tau*f*t+.85*np.exp(-t*7)*np.sin(tau*f*2*t))+.2*np.sin(tau*f*1.003*t))

for i in range(64):
    root=[50,46,53,48][i//8%4]
    event(i,.7,lambda t:.49*np.exp(-t*16)*np.sin(tau*(48*t+1.6*(1-np.exp(-t*48)))))
    event(i+.64,.26,lambda t:.13*np.exp(-t*57)*rng.uniform(-1,1,len(t)),.3)
    if i%2:
        event(i,.4,lambda t:.21*np.exp(-t*34)*(np.sin(tau*t*212)+rng.uniform(-1,1,len(t))))
    bass=root-12+[0,0,7,10][i%4]
    event(i,.78,lambda t:.36*keys(bass)(t))
    if i%4 in (0,3):
        for k in [0,3 if root==50 else 4,7,14]:
            event(i+.14,1.45,lambda t:.116*keys(root+k+12)(t),-.25)
    if i%2==0:
        key=root+24+[0,7,5,2,7,10,5,3][i//2%8]
        event(i+.64,1.1,lambda t:.16*keys(key)(t),.24)
encode("Afterhours",pcm)
