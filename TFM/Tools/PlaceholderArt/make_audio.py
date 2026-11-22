"""Sound effect and ambience generator for Our Liberty.

Usage: python make_audio.py <project_root>

Synthesizes mono 16-bit 22050 Hz WAV files into Assets/_Project/Audio/SFX and
Assets/_Project/Audio/Music, then reads each file back to check format, length,
peak level and (for loops) the seam.
"""

import sys
import wave
import zlib
from functools import partial
from pathlib import Path

import numpy as np

SAMPLE_RATE = 22050
SFX_PEAK_DB = -3.0
LOOP_PEAK_DB = -12.0
LOOP_SECONDS = 12.0
PEAK_TOLERANCE_DB = 0.2
MAX_SEAM_STEP = 0.02
TAU = 2 * np.pi
METAL_RATIOS = (1.0, 1.59, 2.31, 2.92, 3.87, 5.04)
BELL_PARTIALS = ((0.5, 0.6), (1.0, 1.0), (1.2, 0.5), (1.5, 0.35), (2.0, 0.45), (2.5, 0.2), (3.0, 0.12))


def timeline(seconds):
    return np.arange(round(seconds * SAMPLE_RATE)) / SAMPLE_RATE


def decay(t, time_constant):
    return np.exp(-t / time_constant)


def swell(t, sharpness=1.0):
    return np.sin(np.pi * t / t[-1]) ** sharpness


def tone(t, frequency, harmonics=(1.0,)):
    """Sine stack whose pitch may glide: frequency is a number or one value per sample."""
    phase = TAU * np.cumsum(np.broadcast_to(frequency, t.shape)) / SAMPLE_RATE
    return sum(gain * np.sin((index + 1) * phase) for index, gain in enumerate(harmonics))


def band_noise(rng, seconds, low_hz, high_hz):
    """White noise cut to a band by masking its spectrum.

    The inverse FFT is periodic over its own length, so a full-length bed loops without a seam.
    """
    count = round(seconds * SAMPLE_RATE)
    spectrum = np.fft.rfft(rng.standard_normal(count))
    frequencies = np.fft.rfftfreq(count, 1 / SAMPLE_RATE)
    rise = np.clip((frequencies - 0.7 * low_hz) / (0.3 * low_hz), 0, 1)
    fall = np.clip((1.3 * high_hz - frequencies) / (0.3 * high_hz), 0, 1)
    shaped = np.fft.irfft(spectrum * rise * fall, count)
    return shaped / np.max(np.abs(shaped))


def metal(t, base_hz, ring_seconds):
    return sum(
        np.sin(TAU * base_hz * ratio * t) * decay(t, ring_seconds / (1 + 0.6 * index)) / (index + 1)
        for index, ratio in enumerate(METAL_RATIOS))


def bell(t, base_hz, ring_seconds):
    return sum(
        gain * np.sin(TAU * base_hz * ratio * t) * decay(t, ring_seconds / (0.6 + 0.5 * ratio))
        for ratio, gain in BELL_PARTIALS)


def thump(t, low_hz, drop_hz, ring_seconds):
    return tone(t, low_hz + drop_hz * decay(t, 0.02)) * decay(t, ring_seconds)


def place(track, sound, at_seconds, gain=1.0):
    start = round(at_seconds * SAMPLE_RATE)
    end = min(start + len(sound), len(track))
    track[start:end] += gain * sound[:end - start]


def faded(signal, fade_in=0.001, fade_out=0.006):
    signal = signal.copy()
    rise, fall = round(fade_in * SAMPLE_RATE), round(fade_out * SAMPLE_RATE)
    signal[:rise] *= np.linspace(0, 1, rise)
    signal[-fall:] *= np.linspace(1, 0, fall)
    return signal


def footstep(rng, seconds, brightness_hz):
    t = timeline(seconds)
    scuff = band_noise(rng, seconds, 200, brightness_hz) * decay(t, 0.022)
    return scuff + 0.4 * thump(t, 75, 90, 0.03)


def slash(rng):
    t = timeline(0.2)
    progress = t / t[-1]
    low = band_noise(rng, 0.2, 900, 2600) * (1 - progress)
    high = band_noise(rng, 0.2, 2600, 7500) * progress
    return (low + high) * swell(t, 2)


def hit(rng):
    t = timeline(0.15)
    smack = band_noise(rng, 0.15, 200, 1800) * decay(t, 0.018)
    return np.tanh(2.2 * (0.8 * thump(t, 70, 110, 0.045) + smack))


def block(rng):
    t = timeline(0.3)
    ring = metal(t, 880, 0.09) + 0.7 * metal(t, 1310, 0.07)
    return ring + 0.6 * band_noise(rng, 0.3, 2000, 8000) * decay(t, 0.004)


def hurt(rng):
    t = timeline(0.25)
    pitch = 125 - 35 * t / t[-1]
    # Harmonics weighted around 600 Hz give the low tone a throaty, voice-like colour.
    harmonics = [np.exp(-((order * 110 - 600) / 350) ** 2) + 0.3 / order for order in range(1, 9)]
    grunt = tone(t, pitch, harmonics) * swell(t, 1.2) * (1 + 0.2 * band_noise(rng, 0.25, 20, 60))
    return 0.9 * thump(t, 60, 70, 0.05) + 0.35 * grunt


def dodge(rng):
    t = timeline(0.2)
    return band_noise(rng, 0.2, 300, 2200) * swell(t, 1.5) * (1 + 0.35 * np.sin(TAU * 45 * t))


def sweep(rng):
    t = timeline(0.3)
    progress = t / t[-1]
    body = band_noise(rng, 0.3, 120, 900)
    air = band_noise(rng, 0.3, 700, 2200) * progress
    return (body + 0.5 * air) * swell(t, 1.5)


def chime(t, frequency):
    return tone(t, frequency, (1.0, 0.4, 0.15)) * decay(t, 0.09)


def pickup(rng):
    notes = np.zeros(round(0.3 * SAMPLE_RATE))
    place(notes, chime(timeline(0.3), 987.77), 0.0)
    place(notes, chime(timeline(0.19), 1318.51), 0.11)
    return notes


def heal(rng):
    t = timeline(0.5)
    pitch = 392 * 2 ** (t / t[-1]) * (1 + 0.004 * np.sin(TAU * 6 * t))
    return tone(t, pitch, (1.0, 0.25, 0.1)) * swell(t, 0.8)


def door(rng):
    t = timeline(0.8)
    progress = t / t[-1]
    pitch = 620 + 260 * progress + 40 * np.sin(TAU * 9 * t)
    stick_slip = 0.6 + 0.4 * np.tanh(4 * np.sin(TAU * 38 * t))
    creak = tone(t, pitch, (1.0, 0.5, 0.33, 0.25, 0.2)) * stick_slip * swell(t, 0.7)
    gate = 0.3 * creak + 0.12 * band_noise(rng, 0.8, 800, 3000) * swell(t, 0.7)
    rattle = timeline(0.12)
    for index, at in enumerate((0.02, 0.17, 0.3, 0.46, 0.6)):
        place(gate, metal(rattle, rng.uniform(520, 760), 0.035), at, 0.9 - 0.1 * index)
    latch = timeline(0.12)
    place(gate, thump(latch, 70, 60, 0.04) + 0.6 * metal(latch, 430, 0.05), 0.68, 1.2)
    return gate


def lever(rng):
    track = np.zeros(round(0.5 * SAMPLE_RATE))
    tick = timeline(0.03)
    for at in (0.02, 0.08, 0.14, 0.2, 0.26):
        click = band_noise(rng, 0.03, 1800, 6000) * decay(tick, 0.007) + 0.4 * metal(tick, 2100, 0.008)
        place(track, click, at)
    clunk = timeline(0.17)
    body = thump(clunk, 70, 80, 0.05) + 0.5 * metal(clunk, 310, 0.06)
    place(track, body + 0.5 * band_noise(rng, 0.17, 200, 1500) * decay(clunk, 0.02), 0.33)
    return track


def alert(rng):
    track = np.zeros(round(0.35 * SAMPLE_RATE))
    bright = (1.0, 0.0, 0.33, 0.0, 0.2)
    first, second = timeline(0.11), timeline(0.24)
    place(track, faded(tone(first, 880, bright)), 0.0)
    place(track, faded(tone(second, 1244.51, bright) * decay(second, 0.12)), 0.11)
    return track


def defeat(rng):
    track = np.zeros(round(0.6 * SAMPLE_RATE))
    fall = timeline(0.45)
    progress = fall / fall[-1]
    place(track, tone(fall, 420 * np.exp(-1.5 * progress), (1.0, 0.0, 0.11, 0.0, 0.04)) * (1 - progress) ** 0.6, 0.0)
    thud = timeline(0.17)
    place(track, thump(thud, 55, 60, 0.06) + 0.5 * band_noise(rng, 0.17, 100, 700) * decay(thud, 0.03), 0.43, 1.2)
    return track


def ui_click(rng):
    t = timeline(0.05)
    return band_noise(rng, 0.05, 2500, 9000) * decay(t, 0.003) + 0.5 * np.sin(TAU * 1900 * t) * decay(t, 0.006)


def scan(rng):
    t = timeline(0.6)
    progress = t / t[-1]
    air = band_noise(rng, 0.6, 1500, 5000) * progress
    return (tone(t, 220 * 8 ** progress, (1.0, 0.3)) + 0.12 * air) * swell(t, 0.7)


def loop_clock():
    """Time axis and the phase of one full turn per loop; whole multiples of it stay seamless."""
    t = timeline(LOOP_SECONDS)
    return t, TAU * t / LOOP_SECONDS


def prison_ambience(rng):
    t, turn = loop_clock()
    # Whole cycles per loop; close pairs (660/663) beat slowly, and the 110-220 Hz partials keep
    # the drone audible on small speakers.
    drone = sum(gain * np.sin(cycles * turn) for cycles, gain in (
        (660, 1.0), (663, 0.8), (990, 0.6), (1320, 0.7), (1326, 0.5), (1980, 0.35), (2643, 0.18)))
    drone *= 1 + 0.25 * np.sin(2 * turn)
    rumble = band_noise(rng, LOOP_SECONDS, 80, 320)
    wind = band_noise(rng, LOOP_SECONDS, 250, 900) * (0.4 + 0.25 * np.sin(turn + 1) + 0.15 * np.sin(3 * turn))

    events = np.zeros_like(t)
    echoes = ((0.0, 1.0), (0.21, 0.4), (0.42, 0.15))
    drop = timeline(0.25)
    for at in (1.4, 3.7, 4.9, 7.8, 10.2):
        pitch = rng.uniform(950, 1350) * (2 - decay(drop, 0.012))
        for delay, gain in echoes:
            place(events, faded(tone(drop, pitch) * decay(drop, 0.035)), at + delay, 0.3 * gain)
    link = timeline(0.2)
    for at, gain in ((6.3, 0.16), (6.55, 0.12), (6.72, 0.08)):
        clink = faded(metal(link, rng.uniform(1700, 2100), 0.03))
        for delay, echo_gain in echoes:
            place(events, clink, at + delay, gain * echo_gain)
    return 0.8 * drone / np.max(np.abs(drone)) + 0.45 * rumble + 0.3 * wind + events


def quito_ambience(rng):
    t, turn = loop_clock()
    wind = band_noise(rng, LOOP_SECONDS, 300, 1400) * (0.5 + 0.3 * np.sin(turn) + 0.2 * np.sin(2 * turn + 2))
    murmur = np.zeros_like(t)
    # Each band swells at its own syllable rate (whole cycles per loop), which reads as distant voices.
    for centre_hz, syllables in zip((220, 320, 450, 600, 780, 950), (29, 37, 43, 31, 47, 41)):
        voice = band_noise(rng, LOOP_SECONDS, 0.8 * centre_hz, 1.25 * centre_hz)
        murmur += voice * (0.5 + 0.5 * np.sin(syllables * turn + rng.uniform(0, TAU))) ** 2

    events = np.zeros_like(t)
    toll = timeline(4.5)
    for at in (2.2, 6.0):
        place(events, faded(bell(toll, 392, 1.5), 0.002, 0.5), at, 0.1)
    for at in (0.9, 1.15, 3.6, 5.1, 5.3, 5.5, 8.4, 9.7, 9.95):
        chirp = timeline(rng.uniform(0.07, 0.12))
        pitch = rng.uniform(2800, 4200) * (1 + 0.35 * swell(chirp))
        place(events, tone(chirp, pitch) * swell(chirp), at, rng.uniform(0.1, 0.16))
    return 0.35 * wind + 0.18 * murmur + events


SOUNDS = (
    ("SFX/footstep_0.wav", 0.12, partial(footstep, seconds=0.12, brightness_hz=900)),
    ("SFX/footstep_1.wav", 0.15, partial(footstep, seconds=0.15, brightness_hz=1300)),
    ("SFX/footstep_2.wav", 0.18, partial(footstep, seconds=0.18, brightness_hz=700)),
    ("SFX/slash.wav", 0.2, slash),
    ("SFX/hit.wav", 0.15, hit),
    ("SFX/block.wav", 0.3, block),
    ("SFX/hurt.wav", 0.25, hurt),
    ("SFX/dodge.wav", 0.2, dodge),
    ("SFX/sweep.wav", 0.3, sweep),
    ("SFX/pickup.wav", 0.3, pickup),
    ("SFX/heal.wav", 0.5, heal),
    ("SFX/door.wav", 0.8, door),
    ("SFX/lever.wav", 0.5, lever),
    ("SFX/alert.wav", 0.35, alert),
    ("SFX/defeat.wav", 0.6, defeat),
    ("SFX/ui_click.wav", 0.05, ui_click),
    ("SFX/scan.wav", 0.6, scan),
    ("Music/amb_prison_loop.wav", LOOP_SECONDS, prison_ambience),
    ("Music/amb_quito_loop.wav", LOOP_SECONDS, quito_ambience),
)


def write_wav(path, signal):
    path.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(path), "wb") as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(SAMPLE_RATE)
        file.writeframes(np.round(signal * 32767).astype("<i2").tobytes())


def verify(path, seconds, peak_db, is_loop):
    with wave.open(str(path), "rb") as file:
        layout = (file.getnchannels(), file.getsampwidth(), file.getframerate())
        samples = np.frombuffer(file.readframes(file.getnframes()), "<i2").astype(float) / 32767
    assert layout == (1, 2, SAMPLE_RATE), f"{path.name}: format {layout}"
    assert len(samples) == round(seconds * SAMPLE_RATE), f"{path.name}: {len(samples) / SAMPLE_RATE:.3f} s"
    peak = np.max(np.abs(samples))
    measured_db = 20 * np.log10(peak)
    assert peak < 1.0, f"{path.name}: clipped"
    assert abs(measured_db - peak_db) < PEAK_TOLERANCE_DB, f"{path.name}: peak {measured_db:.2f} dBFS"
    seam = abs(samples[0] - samples[-1])
    assert not is_loop or seam < MAX_SEAM_STEP, f"{path.name}: seam step {seam:.4f}"
    seam_note = f"  seam {seam:.4f}" if is_loop else ""
    print(f"{path.parent.name}/{path.name:22} {seconds:5.2f} s  peak {measured_db:6.2f} dBFS{seam_note}")


def main():
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    project_root = Path(sys.argv[1])
    if not (project_root / "Assets").is_dir():
        sys.exit(f"{project_root} is not a Unity project root (no Assets folder)")
    audio_root = project_root / "Assets" / "_Project" / "Audio"

    for relative_path, seconds, build in SOUNDS:
        is_loop = relative_path.startswith("Music/")
        peak_db = LOOP_PEAK_DB if is_loop else SFX_PEAK_DB
        # Seeding from the file name keeps every sound reproducible and independent of the others.
        signal = build(np.random.default_rng(zlib.crc32(relative_path.encode())))
        if not is_loop:
            signal = faded(signal)
        signal = signal * (10 ** (peak_db / 20) / np.max(np.abs(signal)))
        path = audio_root / relative_path
        write_wav(path, signal)
        verify(path, seconds, peak_db, is_loop)
    print(f"wrote {len(SOUNDS)} sounds to {audio_root}")


if __name__ == "__main__":
    main()
