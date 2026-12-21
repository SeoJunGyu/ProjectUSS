"""납부 도장. 나무 타격 원음에 낮은 울림과 짧은 실내 반사를 겹친다."""
from pathlib import Path
import wave
import numpy as np

root = Path(__file__).resolve().parents[2]/'Assets/AfterRiver/Resources/FirstShift'
with wave.open(str(root/'TaxSeal.wav'), 'rb') as f:
    assert f.getnchannels() == 1 and f.getsampwidth() == 2
    rate = f.getframerate()
    wood = np.frombuffer(f.readframes(f.getnframes()), '<i2') / 32768.
wood = wood[np.argmax(abs(wood) > .03 * max(abs(wood))):]
wood /= max(abs(wood))
t = np.arange(int(rate*.87))/rate
rng = np.random.default_rng(516)
def knock(base, fall, time, decay):
    phase = base*t + fall*time*(1-np.exp(-t/time))
    return np.sin(2*np.pi*phase)*np.exp(-t/decay)
hit = .84*knock(67, 97, .026, .136) + .43*knock(131, 78, .018, .084)
hit += .19*knock(219, 88, .009, .064) + .1*knock(298, 24, .012, .043)
hit *= 1-np.exp(-t/.002)
hit += .63*np.interp(t*rate*.79,np.arange(len(wood)),wood,right=0)
noise = rng.normal(size=len(t))
def blur(n):
    w = np.hanning(n)
    return np.convolve(noise,w/w.sum(),mode='same')
hit += (blur(20)-blur(210))*(1.38*np.exp(-t/.032) + .14*np.exp(-t/.19))
sound = hit.copy()
for delay, amp in [(.016,.16),(.033,-.12),(.049,.09),(.076,.067),(.112,-.05),(.156,.033)]:
    n = int(delay*rate)
    sound[n:] += amp*hit[:-n]
sound = np.tanh(sound*1.19)*np.minimum(1,t/.0009)*np.clip((.87-t)/.08,0,1)
with wave.open(str(root/'JudgmentStamp.wav'),'wb') as f:
    f.setparams((1,2,rate,0,'NONE','NONE'))
    f.writeframes((sound*.93*32767/max(abs(sound))).astype('<i2').tobytes())
