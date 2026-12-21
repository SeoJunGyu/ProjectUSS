"""Original scene loops. Generate with NumPy before Unity imports the assets."""
from pathlib import Path
import numpy as np
import wave

base = Path(__file__).resolve().parents[2] / "Assets/AfterRiver"
sr = 32000
rng = np.random.default_rng(93602)
pi = np.pi
tau = 2*pi


def compose(track, beat, length):
    y = np.zeros((int(round(sr*beat*length)), 2))

    def put(pos, z, volume, pan=0):
        i = round(pos*beat*sr) % len(y)
        z[-160:] *= np.linspace(1, 0, 160)
        stereo = z[:, None] * np.sqrt([1-pan, 1+pan]) * volume
        n = min(len(z), len(y)-i)
        y[i:i+n] += stereo[:n]
        y[:len(z)-n] += stereo[n:]

    def gong(pos, hz, amp, pan):
        t = np.arange(sr*10)/sr
        z = sum(np.sin(tau*(hz*k*t + .03*np.sin(t*11))) * a * np.exp(-t*(.32+k*.117))
                for k,a in [(1,.86),(1.014,.38),(1.48,.31),(2.38,.32),(3.015,.15),(4.54,.12),(5.986,.055),(8.79,.04)])
        put(pos, z*(1-np.exp(-t*31)), amp, pan)

    def wood(pos, amp, pitch):
        t = np.arange(sr//4)/sr
        z = sum(np.sin(tau*t*pitch*k)*np.exp(-t*decay)*a for k,a,decay in [(1,.7,21),(1.54,.49,43),(2.71,.4,85)])
        z += rng.standard_normal(len(t))*.34*np.exp(-230*t)
        put(pos, z*(1-np.exp(-t*1300)), amp, .24)

    def skin(pos, amp, hz):
        t = np.arange(sr)/sr
        z = np.sin(tau*(hz*t + .93*(1-np.exp(-30*t)))) * np.exp(-t*7)
        z += np.sin(tau*t*hz*1.63)*.38*np.exp(-t*12)
        z += rng.normal(size=len(t))*.25*np.exp(-t*89)
        put(pos, z*(1-np.exp(-t*670)), amp, -.08)

    def pluck(pos, note, amp, pan, bend=0):
        t = np.arange(sr*2)/sr
        hz = 440 * 2**((note-69)/12)
        phase = tau*hz*(t + .00016*(1-np.exp(-t*90)) + bend*.038*np.maximum(t-.16,0)**1.3)
        z = sum(np.sin(k*phase*(1+.00022*k*k)) * np.sin(1.18*k) * np.exp(-(2.32+.63*k)*t) / k**.82 for k in range(1,11))
        z += .11*rng.normal(size=len(t))*np.exp(-t*130)
        put(pos,z*(1-np.exp(-t*450)),amp,pan)

    if track == 'Judgment':
        # Isolated strokes, hollow metal resonance and slowly beating subharmonics.
        for j, note in enumerate([55,58.27,55,51.91]):
            t = np.arange(sr*14)/sr
            z = sum(a*np.sin(tau*f*t) for f,a in [(note,1),(note*1.013,.4),(note*2.01,.32),(note*2.96,.18),(note*4.17,.06)])
            put(j*8-4,z*np.sin(pi*t/14)**2,.19,(-1)**j*.17)
        for at,f,g in [(0,82.41,.56),(9.8,116.54,.24),(16.8,77.78,.49),(27.2,164.81,.13)]:
            gong(at,f,g,-.21 if f>100 else .21)
        # Two struck tones announce the officer. A bent, breathy reed trails each answer.
        for at, pitch in [(.66,246.94), (2.26,233.08), (13.15,174.61), (18.65,246.94), (22.2,233.08)]:
            gong(at,pitch,.26 if at<3 else .165,.26)
        reeds = np.random.default_rng(93602)
        for at, pitch, pan in [(2.6,349.23,-.25),(10.55,329.63,.27),(19.35,349.23,-.29),(27.7,261.63,.2)]:
            t = np.arange(sr*4)/sr
            env = np.sin(pi*t/4)**1.45
            wind = np.convolve(reeds.normal(size=len(t)),np.ones(31)/31,mode='same')
            phase = tau*(pitch*t-.0043*pitch*t*t-.09*np.sin(23*t)+.005*wind)
            reed = np.sin(phase) + .27*np.sin(2*phase) + .105*np.sin(3*phase)
            put(at, (reed*(1+.52*wind)+.62*wind)*env,.108,pan)
        for at in [2.7, 12.5, 20, 24.6, 25.15, 31.1]:
            skin(at,.35,49)
    elif track == 'CrossingSong':
        # Eight bars of three-beat groups. The low line answers the upper plucks.
        for j, root in enumerate([38,38,41,36,38,43,41,36]):
            at = j*12
            for k,g in [(0,.82),(2,.23),(3,.49),(5.5,.24),(7,.62),(9,.54),(11,.32)]:
                skin(at+k,g,71 if k in (0,7) else 115)
            for k in [1.5,4,6,7.5,10.5]:
                wood(at+k,.19,348 if k==6 else 276)
            for k,d in [(0,0),(3,7),(6,0),(8,12),(10,7)]:
                pluck(at+k,root+d,.52,-.33)
            for k,n in enumerate([[62,65,69,67,65,62],[57,60,62,65,60,57],[65,69,72,69,67,65],[60,62,65,60,57,55]][j%4]):
                if j>=4 and k==1: continue
                pluck(at+[.5,2,3.5,5,7.5,9.5][k],n,.31 if k%2==0 else .22,.31,k==5)
            if j in (3,7): gong(at+9,110,.16,-.1)
    else:
        for j, root in enumerate([45,43,41,40,45,48,43,40]):
            at = j*8
            for k in [0,1.75,3,4,5.75,7]:
                wood(at+k,.36 if k%4==0 else .18,420 if k%4 else 310)
            for k,d in [(0,0),(2.5,7),(4,12),(6,7)]:
                pluck(at+k,root+d,.5,-.2)
            for k,n in enumerate([[64,62,60,57],[60,62,55,57],[60,57,53,55],[55,52,57,52]][j%4]):
                pluck(at+[.7,2,4.7,5.3][k],n+12,.22,.42)
    dry = y.copy()
    for ms, gain in [(45,.109),(93,.09),(151,.071),(225,.053),(363,.039),(607,.022)]:
        y += gain*np.roll(dry[:,::-1],round(ms*sr/1000),axis=0)
    y = np.tanh(y*1.21)
    y *= min(.7/np.abs(y).max(), .108/np.sqrt(np.mean(y*y)))
    folder = 'TitleMotion' if track == 'CrossingSong' else 'Resources/FirstShift'
    with wave.open(str(base/folder/(track+'.wav')), 'wb') as file:
        file.setparams((2,2,sr,0,'NONE','NONE'))
        file.writeframes((y*32767).astype('<i2').tobytes())
    print(track, len(y)/sr, 's RMS', round(np.sqrt(np.mean(y*y)),4), 'loop seam', np.max(abs(y[0]-y[-1])))

compose('Judgment', 1, 32)
compose('CrossingSong', .4, 96)
compose('MarketSong', .46, 64)
