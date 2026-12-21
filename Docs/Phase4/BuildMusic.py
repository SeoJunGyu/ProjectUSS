"""Underworld gate: modal percussion and bowed low strings. Offline synthesis, no runtime DSP."""
from pathlib import Path
import wave, numpy as np
root=Path(__file__).resolve().parents[2]/'Assets/AfterRiver'
rng=np.random.default_rng(732)
sr=32000
tau=2*np.pi
def save(path,y,peak):
 assert np.isfinite(y).all() and np.abs(y).max()>0
 y=y*peak/np.abs(y).max()
 with wave.open(str(root/path),'wb') as f:
  f.setparams((y.shape[1],2,sr,0,'NONE','NONE'))
  f.writeframes((y*32767).astype('<i2').tobytes())
 print(path,round(len(y)/sr,2),round(20*np.log10(np.mean(y**2)**.5),2))
def score(active):
 duration=48 if active else 60
 n=sr*duration
 mix=np.zeros((n,2))
 beat=duration/64
 def add(a,t,p,g):
  offset=round(t*beat*sr)%n
  v=a[:,None]*np.sqrt([1-p,1+p])*g
  m=min(len(v),n-offset)
  mix[offset:offset+m]+=v[:m]
  if m<len(v):mix[:len(v)-m]+=v[m:]
 def sine(t,f):return np.sin(t*tau*f)
 def drum(t0,g,p,base):
  t=np.arange(sr)/sr
  a=np.sin(tau*(base*t+1.38*(1-np.exp(-t*24))))*.91
  a+=.25*sine(t,base*1.53)+.15*sine(t,base*2.17)
  a=a*np.exp(-6*t)+.17*rng.standard_normal(len(t))*np.exp(-118*t)
  add(a*(1-np.exp(-t*630)),t0,p,g)
 def bell(t0,f,g,p):
  t=np.arange(sr*7)/sr
  a=sum(np.sin(tau*(f*k*t)+.023*np.sin(29*t))*np.exp(-t*(.71+k*.23))*vol for k,vol in [(1,.8),(1.009,.35),(2.073,.36),(2.71,.15),(4.132,.09)])
  add(a*(1-np.exp(-t*75))*np.minimum(1,7-t),t0,p,g)
 def string(t0,f,g,p,length):
  t=np.arange(round(sr*beat*length))/sr
  phase=tau*(f*t+.021*np.sin(t*26)-.004*f*(1-np.exp(-1.8*t)))
  a=sum(np.sin(phase*k*(1+k*.00018))*(1/k**1.45) for k in range(1,9))
  a+=.36*np.sin(phase*1.008)+.12*np.sin(phase*2.007)
  a*=np.maximum(0,np.sin(np.pi*t/t[-1]))**1.6
  add(a,t0,p,g)
 for j in range(8):
  at=j*8
  string(at-2,73.416,.32,-.26,13)
  string(at-1,[110,116.54,110,77.78,110,87.31,77.78,69.3][j],.235,.41,10)
  if j%2==0:bell(at,146.83 if not j else 155.56,.36,.16)
  if j in (1,3,6):string(at,311.13,.074,-.37,6)
  drum(at,.77,-.11,61)
  drum(at+.73,.27,.22,83)
  if active:
   for k,g in [(2.5,.38),(4,.55),(5.5,.25),(6.75,.42)]:
    drum(at+k,g,.15,83 if k!=4 else 61)
   for k,f in [(0,146.83),(1.5,155.56),(3,110),(4,146.83),(6,116.54)]:
    t=np.arange(sr*2)/sr
    a=sum(sine(t,f*m*(1+.00028*m*m))*np.exp(-t*(2.86+.77*m))/(m**1.18) for m in range(1,8))
    add(a*(1-np.exp(-t*420)),at+k,-.33,.25)
  else:drum(at+5.5,.32,.19,76)
  if j%3==2:bell(at+3,293.66,.11,.6)
 dry=mix.copy()
 for ms,g in [(72,.12),(144,.105),(228,.087),(341,.067),(453,.061),(582,.049),(805,.041),(1130,.034)]:
  mix+=g*np.roll(dry[:,::-1],round(ms*sr/1000),axis=0)
 save('TitleMotion/'+('CrossingSong' if active else 'HarborSong')+'.wav',np.tanh(mix),.66)
for active in [True,False]:score(active)
for i,f in enumerate([238,262,219]):
 t=np.arange(round(.048*sr))/sr
 # Dry brush against a wooden tablet
 a=rng.normal(size=len(t))
 z=np.convolve(a,np.ones(12)/12,'same')*np.exp(-99*t)+.28*np.sin(tau*f*t)*np.exp(-91*t)
 z=z*(1-np.exp(-t*2600))*np.minimum(1,(.048-t)*240)
 save('Resources/FirstShift/Brush'+str(i)+'.wav',z[:,None],.52)
