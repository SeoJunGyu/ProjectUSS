"""인양소 전용 짧은 효과음. 모두 게임 밖에서 한 번 렌더링한다."""
from pathlib import Path
import wave
import numpy as np

base=Path(__file__).resolve().parents[2]/'Assets/AfterRiver/Resources/FirstShift'
sr=44100
rng=np.random.default_rng(904)
def render(name, duration, tones, air=None):
    t=np.arange(int(sr*duration))/sr
    a=np.zeros_like(t)
    for offset,freq,amp,attack,decay in tones:
        u=np.maximum(0,t-offset)
        a+=amp*np.sin(2*np.pi*freq*u)*(1-np.exp(-u/attack))*np.exp(-u/decay)
    if air is not None:
        noise=rng.normal(size=len(t))
        def color(n):
            w=np.hanning(n)
            return np.convolve(noise,w/np.linalg.norm(w),mode='same')
        a+=air(t,color)
    for d,gain in [(.038,.17),(.068,-.11),(.123,.088),(.185,.052)]:
        k=int(sr*d)
        a[k:]+=a[:-k]*gain
    a*=np.clip(t/.002,0,1)*np.clip((duration-t)/.12,0,1)
    a=np.tanh(a*.86)
    with wave.open(str(base/(name+'.wav')),'wb') as f:
        f.setparams((1,2,sr,0,'NONE','NONE'))
        f.writeframes((a/max(abs(a))*28500).astype('<i2').tobytes())

def metal(start,pitch,volume,length):
    return [(start,pitch*r,volume*v,.003,length/d) for r,v,d in
            [(1,1,1),(1.009,.4,1.4),(2.13,.4,1.3),(2.78,.26,2),(4.37,.18,3),(6.29,.1,4)]]
render('LastBell',4.2,metal(0,82,.8,1.68)+metal(.03,122,.24,1.4),lambda t,c:c(130)*.19*np.exp(-t/.105))
render('ForgeStrike',1.12,metal(.02,533,.48,.24)+[(0,128,.87,.002,.059),(.033,221,.38,.004,.086)],
       lambda t,c:(c(17)*.42+c(3)*.26)*np.exp(-t/.035))
render('Appointment',3.35,metal(0,196,.43,.9)+metal(.19,293.66,.28,.95)+metal(.46,392,.27,.85)+[(0,69,.84,.008,.21)])
render('Blade',1.56,metal(.142,815,.19,.25)+[(.16,72,.89,.003,.19),(.16,130,.46,.002,.08)],
       lambda t,c:(c(40)*.29+c(6)*.1)*np.exp(-((t-.107)/.056)**2)+c(7)*.24*np.exp(-((t-.155)/.012)**2))
render('EscapeWind',1.68,[],lambda t,c:(c(200)*.36+c(51)*.13+c(13)*.035)*np.exp(-((t-.38)/.35)**2)
       +c(90)*.12*np.exp(-((t-.87)/.31)**2)+np.sin(2*np.pi*(421*t-108*t*t))*.072*np.exp(-((t-.56)/.33)**2))
