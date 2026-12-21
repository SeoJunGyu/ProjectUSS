"""입항 6초와 환경음 20초를 별도 파일로 출력한다."""

from pathlib import Path
import sys

output_dir = Path(sys.argv[1] if len(sys.argv) > 1 else "Motion4")
output_dir.mkdir(parents=True, exist_ok=True)
import numpy as np, wave

sr = 44100
rng = np.random.default_rng(918)
tau = 2 * np.pi


def start(n):
    global t, mix, f
    t = np.arange(n * sr) / sr
    f = np.fft.rfftfreq(len(t), 1 / sr)
    mix = np.zeros((len(t), 2))


def noise(c, w):
    a = np.fft.irfft(
        (rng.normal(size=len(f)) + 1j * rng.normal(size=len(f)))
        * np.exp(-0.5 * ((f - c) / w) ** 2)
    )
    return a / a.std()


def add(a, p=0):
    mix[:, 0] += a * np.sqrt(0.5 - 0.48 * p)
    mix[:, 1] += a * np.sqrt(0.5 + 0.48 * p)


def sine(h):
    return np.sin(tau * h * t)


def env(x, attack, decay):
    u = np.maximum(0, t - x)
    return (1 - np.exp(-u / attack)) * np.exp(-u / decay)


def save(name, peak):
    z = mix * peak / np.abs(mix).max()
    pcm = np.round(z * 32767).astype("<i2")
    print(
        name,
        "peak",
        np.abs(pcm).max(),
        "rms",
        round(20 * np.log10(np.mean(z**2) ** 0.5), 2),
        "seam",
        pcm[-1] - pcm[0],
    )
    with wave.open(str(output_dir / (name + ".wav")), "wb") as out:
        out.setparams((2, 2, sr, 0, "NONE", "NONE"))
        out.writeframes(pcm.tobytes())


# 좌우의 바람과 물소리, 낮은 지속음을 겹쳐 20초 단위로 반복한다.
start(20)
for side in [-0.8, 0.8]:
    gust = (
        0.55
        + 0.24 * sine(0.2)
        + 0.12 * np.sin(tau * 0.45 * t + 1)
        + 0.09 * sine(0.1 * side / 0.8)
    )
    add(
        (noise(185, 77) * 0.24 + noise(450, 125) * 0.084 + noise(2050, 430) * 0.015)
        * gust,
        side,
    )
    add(noise(3300, 920) * 0.026 * gust**3 * (1 + 0.24 * sine(6.1)), side)
    for j in range(13):
        x = (t - j * 20 / 13 - rng.uniform(0, 0.46)) % 20
        add(
            (noise(620, 245) * 0.052 + noise(1400, 620) * 0.023)
            * (1 - np.exp(-x / 0.09))
            * np.exp(-x / 0.42),
            side,
        )
river = mix.copy()
for h, amp, k in [
    (73.4, 0.16, 0.1),
    (73.65, 0.075, 0.15),
    (109.95, 0.087, 0.05),
    (146.8, 0.051, 0.15),
    (155.55, 0.026, 0.1),
    (220.05, 0.03, 0.2),
    (293.7, 0.024, 0.05),
]:
    add(amp * sine(h) * (0.63 + 0.35 * np.sin(tau * k * t + h)), rng.uniform(-0.5, 0.5))
for x in [7.7, 14.25]:
    u = (t - x) % 20
    add(
        0.038
        * np.sin(tau * 440 * u + 4 * np.sin(tau * 1.3 * u))
        * np.exp(-(((u - 1.25) / 0.56) ** 2)),
        0.55 if x < 10 else -0.6,
    )
save("NightRiver", 0.31)

# 원래 합산 음량을 기준으로 환경음과 음악을 각각 저장한다.
theme = mix - river
gain = 0.31 / np.abs(mix).max()
for name, track in [("RiverWind", river), ("RiverTheme", theme)]:
    mix = track
    save(name, gain * np.abs(track).max())
# 종, 네 번의 노 젓기, 제목 효과는 한 번만 재생한다.
start(6)


def bell(x, h, a, d, p):
    for m, v in [
        (1, 1),
        (1.006, 0.42),
        (1.488, 0.48),
        (2.005, 0.29),
        (2.71, 0.14),
        (3.99, 0.09),
        (5.31, 0.04),
    ]:
        add(a * v * np.sin(tau * (t - x) * h * m) * env(x, 0.024, d / np.sqrt(m)), p)


# EpicWizard의 현장 녹음 네 개를 아틀라스의 물살 구간에 맞춘다.
# 원본과 CC0 출처는 같은 폴더의 Paddle 및 상위 README에 있다.
def play_stroke(clip_id, contact, pan, level):
    path = Path(__file__).parent / "Paddle" / f"{clip_id}.wav"
    with wave.open(str(path), "rb") as clip:
        if (clip.getframerate(), clip.getnchannels(), clip.getsampwidth()) != (sr, 1, 2):
            raise ValueError(f"패들 음원 형식을 확인하세요. {path}")
        samples = np.frombuffer(clip.readframes(clip.getnframes()), "<i2") / 32768.0

    # 수면 아래의 울림만 줄이고, 입수와 물방울이 떨어지는 원래 리듬은 유지한다.
    freq = np.fft.rfftfreq(len(samples), 1 / sr)
    highpass = 1 / np.sqrt(1 + (275 / np.maximum(freq, 1)) ** 6)
    # 기포가 강조된 테이크만 중역을 더 줄여서 물이 흩어지는 꼬리를 남긴다.
    bubble_cut = {316598: 0.60, 316588: 0.24, 316595: 0.48, 316589: 0.12}[clip_id]
    surface = 1 - bubble_cut * np.exp(-0.5 * ((freq - 840) / 450) ** 2)
    surface *= 1 + 0.65 * freq**2 / (freq**2 + 1900**2)
    clean = np.fft.irfft(np.fft.rfft(samples) * highpass * surface, n=len(samples))
    seconds = np.arange(len(clean)) / sr
    clean *= np.sin(np.clip(seconds / 0.026, 0, 1) * np.pi / 2) ** 2
    clean *= np.clip((seconds[-1] - seconds) / 0.14, 0, 1)
    body = np.sqrt(np.mean(clean[: int(0.72 * sr)] ** 2))
    clean *= level / max(body, 1e-6)

    # 배가 움직이는 동안 물살은 선미 쪽으로 조금씩 뒤처진다.
    start = round(contact * sr)
    end = start + len(clean)
    position = pan - 0.09 * np.minimum(seconds, 1)
    mix[start:end, 0] += clean * np.sqrt(0.5 - 0.48 * position)
    mix[start:end, 1] += clean * np.sqrt(0.5 + 0.48 * position)


bell(0.14, 146.83, 0.097, 2, -0.28)
bell(0.46, 293.66, 0.026, 1.6, -0.64)

# 화면 밖, 첫 등장, 화면 중앙, 정박 직전의 짧은 마지막 동작
play_stroke(316598, 0.08, -0.81, 0.034)
play_stroke(316588, 1.29, -0.58, 0.082)
play_stroke(316595, 2.53, -0.25, 0.086)
play_stroke(316589, 3.91, 0.04, 0.068)

bell(4.75, 587.33, 0.043, 0.47, 0.26)
bell(5.24, 880, 0.024, 0.26, -0.35)
mix *= np.clip((6 - t) / 0.52, 0, 1)[:, None]
save("Crossing", 0.58)
