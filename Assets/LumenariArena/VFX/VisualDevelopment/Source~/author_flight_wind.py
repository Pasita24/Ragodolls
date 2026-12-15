"""Create a seamless, mono wind loop for the Fast Flight audio layer."""
from pathlib import Path
import wave
import numpy as np

rate, seconds = 32000, 5
rng = np.random.default_rng(704)
time = np.arange(rate * seconds) / rate
bins = np.fft.rfftfreq(len(time), 1 / rate)
noise = rng.normal(size=len(bins)) + 1j * rng.normal(size=len(bins))
band = (1 - np.exp(-(bins / 105) ** 4)) / (1 + (bins / 340) ** 1.6)
band *= np.exp(-(bins / 2650) ** 2)
wind = np.fft.irfft(noise * band, n=len(time))
gust = .82 + .12 * np.sin(2*np.pi*time/seconds*3+.6) + .06*np.sin(2*np.pi*time/seconds*7)
wind = wind * gust
samples = np.asarray(wind * (18000 / np.max(np.abs(wind))), dtype="<i2")
destination = Path(__file__).resolve().parents[1] / "SFX_Lumenari_FastFlight_Wind.wav"
with wave.open(str(destination), "wb") as output:
    output.setparams((1, 2, rate, 0, "NONE", "not compressed"))
    output.writeframes(samples.tobytes())
