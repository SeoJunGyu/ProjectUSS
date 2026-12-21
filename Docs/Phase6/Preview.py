"""게임의 트랙 시작 간격만 6초로 고정한 음량 전환 예시."""
from pathlib import Path
import wave
import numpy as np

here = Path(__file__).resolve().parent
base = here.parents[1]/'Assets/AfterRiver'
rate = 32000
duration = 1.8
mix = np.zeros((24*rate,2))

def curve(t):
    x = np.clip(t,0,1)
    return x*x*(3-2*x)*np.pi/2

for i, (name, gain) in enumerate([('TitleMotion/HarborSong',.39), ('Resources/FirstShift/Judgment',.29),
                                ('TitleMotion/CrossingSong',.36), ('Resources/FirstShift/MarketSong',.31)]):
    dest = mix[i*6*rate:i*6*rate+int((6+duration)*rate)]
    with wave.open(str(base/(name+'.wav')),'rb') as f:
        assert f.getframerate() == rate and f.getnchannels() == 2
        samples = np.frombuffer(f.readframes(len(dest)),'<i2').reshape(-1,2)
    time = np.arange(len(dest))/rate
    ramp = np.sin(curve((time/duration-.12)/.88))
    ramp *= np.cos(curve((time-6)/(duration*.88))) if i<3 else np.cos(curve((time-5)/1))
    dest += samples*(ramp*gain)[:,None]
with wave.open(str(here/'SceneThemes.wav'),'wb') as f:
    f.setparams((2,2,rate,0,'NONE','NONE'))
    f.writeframes((mix*min(2.5,32000/abs(mix).max())).astype('<i2').tobytes())
