"""삼도천의 연쇄 인양, 물결과 승진 교지에 쓰는 전용 원샷."""
from pathlib import Path
import numpy as np
import wave

root = Path(__file__).resolve().parents[2] / 'Assets/AfterRiver/Resources/FirstShift'
rate = 44100
rng = np.random.default_rng(824)
def sound(name, seconds, make):
    t=np.arange(round(rate*seconds))/rate
    def noise(n):
        win=np.hanning(n)
        return np.convolve(rng.normal(size=len(t)),win/np.linalg.norm(win),'same')
    def strike(freq, start, decay, attack=.004):
        u=np.maximum(0,t-start)
        return np.sin(np.pi*2*freq*u)*np.exp(-u/decay)*(1-np.exp(-u/attack))
    a=make(t,noise,strike)
    for dt,volume in ((.052,.20),(.096,-.11),(.165,.13),(.288,.08)):
        k=int(dt*rate)
        a[k:]+=a[:-k]*volume
    a=np.tanh(a*.8)*np.clip((seconds-t)/.14,0,1)*np.clip(t/.004,0,1)
    with wave.open(str(root/(name+'.wav')),'wb') as f:
        f.setparams((1,2,rate,0,'NONE','NONE'))
        f.writeframes((a/np.max(np.abs(a))*28400).astype('<i2').tobytes())

# 낮은 북 위에 징의 비정수 배음과 소리의 맥놀이를 겹친다.
for index,key in enumerate((146.83,196,220,293.66)):
    def bell(t,n,s):
        a=s(72,0,.14)+.4*s(112,0,.08)+n(58)*.22*np.exp(-t/.04)
        for freq,g in [(1,.58),(1.012,.29),(2.08,.17),(3.31,.12),(5.4,.06)]:
            a+=g*s(key*freq,.024,.53/freq**.5)
        a+=s(key*1.5,.165,.22)*.36
        if index==3:a+=.36*s(587,.269,.49)+.2*s(878,.306,.31)
        return a+n(260)*.14*np.sin(np.minimum(1,t/.7)*np.pi)
    sound('Call'+str(index),1.45,bell)
def tide(t,n,s):
    a=(n(112)*.033+n(19)*.012)*np.exp(-((t-.22)/.16)**2)
    for j in range(17):
        u=np.maximum(0,t-rng.uniform(.02,.31))
        a+=.105*np.sin(2*np.pi*u*(rng.uniform(480,1540)+3400*u))*np.exp(-u/.024)
    with wave.open(str(root/'Gather.wav'),'rb') as f:
        water=np.frombuffer(f.readframes(f.getnframes()),'<i2')/32768.
    a+=.49*np.interp(t*.79*rate,np.arange(len(water)),water,right=0)
    return a
sound('RiverRise',.73,tide)
def edict(t,n,s):
    air=n(272)*.25+n(38)*.042
    a=air*np.exp(-((t-.28)/.23)**2)+s(62,.41,.27)*.7+s(88,.48,1.06,.24)*.38
    a+=(n(8)*.018+n(39)*.034)*np.exp(-((t-.96)/.39)**4)*(1+.42*n(711))
    a+=.21*s(184.8,.52,.78,.38)+.15*s(185.9,.57,.84,.38)
    a+=s(96,1.48,.26)+s(145,1.48,.63)*.54+s(313,1.51,.67)*.29
    return a
sound('Decree',3.2,edict)
