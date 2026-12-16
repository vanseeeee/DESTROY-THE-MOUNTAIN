"""Rebuild original seamless game loops with Python, NumPy, SciPy and ffmpeg."""
import subprocess
from pathlib import Path
import numpy as np
from scipy.signal import butter, sosfilt, fftconvolve

root = Path(__file__).resolve().parents[1] / "Assets/Resources/Audio"
root.mkdir(exist_ok=True, parents=True)
rng = np.random.default_rng(413)
sr = 24000
tau = np.pi * 2


def time(seconds):
    return np.arange(round(sr * seconds)) / sr


def band(t, low, high):
    # Warm up filters, then crossfade the extra tail back into the beginning.
    extra = sr // 2
    x = sosfilt(butter(3, [low, high], fs=sr, btype="bandpass", output="sos"),
                rng.normal(size=len(t) + 2 * extra))[extra:]
    n = min(extra, len(t) // 2)
    x[:n] += (x[len(t):len(t)+n] - x[:n]) * np.linspace(1, 0, n)
    return x[:len(t)] / x.std()


def put(mix, start, wave, pan):
    pos = round(start * sr) % len(mix)
    for channel, gain in enumerate(np.sqrt([1-pan, 1+pan])):
        end = min(len(mix)-pos, len(wave))
        mix[pos:pos+end, channel] += wave[:end]*gain
        mix[:len(wave)-end, channel] += wave[end:]*gain


def room(mix, seconds, gain):
    t = time(seconds)
    for ch in range(2):
        impulse = band(t, 230, 4700)*np.exp(-7*t/seconds)*(1-np.exp(-65*t))
        impulse *= gain / np.linalg.norm(impulse)
        tail = fftconvolve(mix[:, ch], impulse)
        mix[:, ch] += tail[:len(mix)]
        mix[:len(tail)-len(mix), ch] += tail[len(mix):]


def save(name, mix, rms):
    mix -= mix.mean(axis=0)
    mix *= min(rms / np.sqrt(np.mean(mix**2)), .88 / abs(mix).max())
    subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-f", "f32le", "-ar", str(sr),
                    "-ac", str(mix.shape[1]), "-i", "-", "-c:a", "libvorbis", "-q:a", "6",
                    str(root / (name+".ogg"))], input=mix.astype("<f4").tobytes(), check=True)


def landscape():
    for scene, length in [("Meadow", 32), ("Dusk", 28), ("Hollow", 31)]:
        t = time(length)
        cave = scene == "Hollow"
        wind = band(t, 48 if cave else 105, 166 if cave else 475)
        swell = .7 + .2*np.sin(tau*t*3/length) + .1*np.cos(tau*t*7/length)
        mix = np.stack([(wind + .48*band(t, 230, 1050))*swell +
                        (.04 if cave else .25)*band(t, 950, 5600)*swell**2
                        for _ in range(2)], axis=1)
        if cave:
            for start in [1.4, 3.2, 3.43, 7.7, 12, 16, 16.8, 24.7, 28]:
                u = time(.34)
                f = rng.uniform(580, 1120)
                drop = np.sin(tau*f*(u-.008*(1-np.exp(-53*u))))
                put(mix, start, 4*drop*np.exp(-24*u)*(1-np.exp(-1100*u)), rng.uniform(-.78,.78))
            room(mix, 2.6, .82)
        elif scene == "Meadow":
            for start, base, pan in [(2, 2150, -.62), (8, 1590, .54), (19, 2010, .22), (26, 1760, -.49)]:
                for i, step in enumerate([1, 1.17, .94, 1.08]):
                    u = time(.19)
                    phase = tau*base*step*(u+.0016*np.sin(u*48+i)+.19*u*u)
                    put(mix, start+i*.26, 1.26*np.sin(phase)*np.sin(np.pi*u/.19)**2, pan)
        else:
            for start in np.arange(.3, length, .83):
                u = time(.34)
                chirp = np.sin(tau*rng.uniform(2920, 3310)*u)*np.sin(tau*11*u)**6
                put(mix, start, .76*chirp*np.sin(np.pi*u/.34)**2, rng.uniform(-.85,.85))
        save(scene, mix, .105)


def melody():
    for geode in [False, True]:
        mix = np.zeros((sr*(39 if geode else 96), 2))
        chords = [(38, 45, 54, 57, 64), (35, 42, 50, 57, 62),
                  (31, 38, 47, 54, 57), (33, 40, 50, 52, 59)]
        if geode:
            events = [(at, note, .55) for at, note in zip(
                [1, 1.7, 4, 9.2, 13, 14.5, 21, 22.3, 26, 33], [81, 85, 76, 78, 73, 81, 76, 78, 69, 74])]
        else:
            events = []
            for bar in range(16):
                chord = chords[bar % 4]
                events += [(bar*6 + i*.12, note, .3 if i < 2 else .21) for i, note in enumerate(chord)]
                if bar%4 != 3:
                    for j, at in enumerate([1.5, 2.25, 3.75, 4.5]):
                        note = chord[2+((j+bar//4)%3)] + 12
                        events.append((bar*6+at, note, .27 if j%2 else .44))
        for at, note, amplitude in events:
            f = 440*2**((note-69)/12)
            u = time(9)
            wave = np.zeros_like(u)
            partials = [1, 2.71, 4.16] if geode else [1, 2.001, 3.009, 4.021]
            for i, ratio in enumerate(partials):
                wave += (.30**i)*np.sin(tau*f*ratio*u)*np.exp(-u*(.74+.78*i))
            wave += .24*np.sin(tau*(f+.37)*u)*np.exp(-.96*u)
            wave *= (1-np.exp(-u*(115 if note>60 else 5)))*np.minimum(1, 9-u)
            put(mix, at, amplitude*wave, rng.uniform(-.5,.5))
        room(mix, 4.2, .75 if geode else .46)
        save("Geode" if geode else "Ridgeline", mix, .08)


def crawler():
    t = time(6)
    phase = tau*51*t + .31*np.sin(tau*2*t)
    engine = sum(np.sin(phase*i+.33*i*i)/i**1.25 for i in range(1, 12))
    engine += .23*np.sin(phase*6+.51*np.sin(tau*4*t))
    engine += (.16*band(t, 90, 720)+.043*band(t, 1500, 3800))*(1+.58*np.sin(phase/3))
    save("Crawler", engine[:, None], .19)


if __name__ == "__main__":
    landscape()
    melody()
    crawler()
