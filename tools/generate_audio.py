"""
Synthesizes all 13 seamless Ogg Vorbis audio files for The Lost Heritage:
  - 5 looping Borneo Sape / museum ambience tracks (Assets/_Project/Resources/Audio/Music/)
  - 8 tactile museum Foley & feedback SFX (Assets/_Project/Resources/Audio/SFX/)
Uses numpy, scipy, wave, and imageio_ffmpeg's bundled ffmpeg to encode Ogg Vorbis (.ogg).
"""
import math
import os
import subprocess
import tempfile
import wave
import numpy as np
from scipy.signal import butter, filtfilt, lfilter
import imageio_ffmpeg

SR = 44100
FFMPEG = imageio_ffmpeg.get_ffmpeg_exe()

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
AUDIO_DIR = os.path.join(ROOT, "TheLostHeritage", "Assets", "_Project", "Resources", "Audio")
MUSIC_DIR = os.path.join(AUDIO_DIR, "Music")
SFX_DIR = os.path.join(AUDIO_DIR, "SFX")


def midi_to_hz(m):
    return 440.0 * (2.0 ** ((m - 69) / 12.0))


def save_ogg(samples, out_path, q="5"):
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    # Normalize safely to -1.5 dBFS peak to avoid clipping
    peak = np.max(np.abs(samples))
    if peak > 0.0001:
        samples = samples / peak * 0.84
    pcm = np.clip(samples * 32767.0, -32767, 32767).astype(np.int16)
    with tempfile.NamedTemporaryFile(suffix=".wav", delete=False) as tf:
        wav_path = tf.name
    try:
        with wave.open(wav_path, "wb") as wf:
            wf.setnchannels(2 if pcm.ndim == 2 else 1)
            wf.setsampwidth(2)
            wf.setframerate(SR)
            wf.writeframes(pcm.tobytes())
        cmd = [FFMPEG, "-y", "-loglevel", "error", "-i", wav_path, "-c:a", "libvorbis", "-q:a", str(q), out_path]
        subprocess.run(cmd, check=True)
    finally:
        if os.path.exists(wav_path):
            os.remove(wav_path)


def sape_pluck(freq, dur, velocity=0.7, warmth=0.6):
    """Karplus-Strong inspired acoustic Borneo Sape lute pluck with warm body resonance."""
    n = int(SR * dur)
    delay = max(2, int(round(SR / freq)))
    rng = np.random.default_rng(int(freq * 100) + n)
    # Warm filtered pluck excitation
    burst = rng.standard_normal(delay)
    b, a = butter(2, min(0.45, (1800 + 2200 * (1.0 - warmth)) / (SR / 2)))
    burst = lfilter(b, a, burst)
    buf = np.zeros(n + delay, dtype=np.float64)
    buf[:delay] = burst
    decay = 0.9965 - 0.002 * warmth
    for i in range(delay, n + delay):
        buf[i] = decay * 0.5 * (buf[i - delay] + buf[i - delay + 1])
    sig = buf[delay:n + delay]
    # Add soft woody fundamental reinforcement for clear pitch
    t = np.arange(n) / SR
    env = np.exp(-t * (2.6 + 1.4 * warmth)) * (1.0 - np.exp(-t * 220.0))
    body = 0.35 * np.sin(2 * np.pi * freq * t) * env + 0.12 * np.sin(4 * np.pi * freq * t) * np.exp(-t * 4.5)
    out = (sig * 0.65 + body) * velocity
    # Smooth fade out last 20 ms
    fade = min(n, int(0.02 * SR))
    out[-fade:] *= np.linspace(1.0, 0.0, fade)
    return out


def bamboo_hit(freq, dur=0.18, velocity=0.5):
    n = int(SR * dur)
    t = np.arange(n) / SR
    sig = (
        np.sin(2 * np.pi * freq * t) * np.exp(-t * 26.0)
        + 0.45 * np.sin(2 * np.pi * freq * 2.76 * t) * np.exp(-t * 48.0)
        + 0.2 * np.sin(2 * np.pi * freq * 5.4 * t) * np.exp(-t * 85.0)
    )
    return sig * velocity


def hand_drum(freq=92.0, dur=0.28, velocity=0.65):
    n = int(SR * dur)
    t = np.arange(n) / SR
    pitch_env = freq * (1.0 + 0.45 * np.exp(-t * 35.0))
    phase = 2 * np.pi * np.cumsum(pitch_env) / SR
    body = np.sin(phase) * np.exp(-t * 14.0)
    rng = np.random.default_rng(int(freq * 10))
    slap = rng.standard_normal(n) * np.exp(-t * 80.0) * 0.18
    b, a = butter(2, 900.0 / (SR / 2))
    slap = lfilter(b, a, slap)
    return (body + slap) * velocity


def chime_note(freq, dur=1.4, velocity=0.45):
    n = int(SR * dur)
    t = np.arange(n) / SR
    att = 1.0 - np.exp(-t * 180.0)
    sig = (
        np.sin(2 * np.pi * freq * t) * np.exp(-t * 2.4)
        + 0.35 * np.sin(2 * np.pi * freq * 2.0 * t) * np.exp(-t * 4.2)
        + 0.14 * np.sin(2 * np.pi * freq * 3.01 * t) * np.exp(-t * 6.5)
    )
    return sig * att * velocity


def make_loop_stereo(duration_s, builder_fn):
    """Builds a seamless stereo loop by wrapping tail spillover cleanly back to the start."""
    n = int(round(SR * duration_s))
    left = np.zeros(n, dtype=np.float64)
    right = np.zeros(n, dtype=np.float64)

    def add(sig, start_s, pan=0.0):
        idx = int(round(start_s * SR))
        gl = math.cos((pan + 1.0) * math.pi / 4.0)
        gr = math.sin((pan + 1.0) * math.pi / 4.0)
        m = len(sig)
        # Wrap seamlessly around loop boundary
        pos = idx % n
        end = pos + m
        if end <= n:
            left[pos:end] += sig * gl
            right[pos:end] += sig * gr
        else:
            first = n - pos
            left[pos:n] += sig[:first] * gl
            right[pos:n] += sig[:first] * gr
            rem = m - first
            if rem <= n:
                left[:rem] += sig[first:] * gl
                right[:rem] += sig[first:] * gr
            else:
                left[:] += sig[first:first + n] * gl
                right[:] += sig[first:first + n] * gr

    builder_fn(n, add)

    # Gentle stereo warmth reverb via short feedback-free comb reflections wrapped around loop
    for delay_ms, gain in [(37, 0.16), (61, 0.12), (89, 0.08)]:
        shift = int(SR * delay_ms / 1000.0)
        left_r = np.roll(right, shift) * gain
        right_r = np.roll(left, shift) * gain
        left = left + left_r
        right = right + right_r

    stereo = np.stack([left, right], axis=1)
    return stereo


def generate_music():
    # 1. menu.ogg — 80 BPM, 8 bars (24s) warm D major pentatonic Sape + pad + bamboo
    beat = 60.0 / 80.0
    bars = 12
    dur = bars * 4 * beat

    def build_menu(n, add):
        t = np.arange(n) / SR
        # Warm D5-A4-D3 drone pad (exact integer cycles for seamless loop)
        for hz, amp in [(midi_to_hz(50), 0.12), (midi_to_hz(57), 0.08), (midi_to_hz(62), 0.05)]:
            cycles = round(hz * dur)
            exact_hz = cycles / dur
            lfo = 0.85 + 0.15 * np.sin(2 * np.pi * (2.0 / dur) * t)
            pad = np.sin(2 * np.pi * exact_hz * t) * amp * lfo
            add(pad, 0.0, pan=0.0)
        # Sape drone bass pattern (D3, A2)
        for bar in range(bars):
            base = bar * 4 * beat
            for step, note in [(0.0, 50), (1.5, 57), (2.0, 50), (3.0, 57)]:
                add(sape_pluck(midi_to_hz(note), 1.6, 0.34, 0.7), base + step * beat, pan=-0.25)
        # Melodic Borneo Sape phrases (D major pentatonic: D4=62, E4=64, F#4=66, A4=69, B4=71, D5=74)
        phrases = [
            [(0, 62), (0.5, 66), (1.0, 69), (2.0, 74), (2.5, 71), (3.0, 69)],
            [(0, 66), (1.0, 64), (1.5, 62), (2.5, 66), (3.0, 64)],
            [(0, 69), (0.5, 71), (1.0, 74), (2.0, 76), (2.5, 74), (3.0, 71)],
            [(0, 69), (1.0, 66), (2.0, 64), (3.0, 62)],
        ]
        for bar in range(bars):
            base = bar * 4 * beat
            for step, note in phrases[bar % len(phrases)]:
                add(sape_pluck(midi_to_hz(note), 1.4, 0.55, 0.45), base + step * beat, pan=0.22)
            # Soft bamboo percussion on off-beats
            if bar % 2 == 0:
                add(bamboo_hit(520.0, 0.15, 0.18), base + 1.0 * beat, pan=-0.4)
                add(bamboo_hit(660.0, 0.15, 0.14), base + 3.5 * beat, pan=0.4)

    save_ogg(make_loop_stereo(dur, build_menu), os.path.join(MUSIC_DIR, "menu.ogg"))

    # 2. level_1.ogg — 70 BPM, 10 bars mysterious Entrance Hall at night (D Dorian / pentatonic)
    beat = 60.0 / 70.0
    bars = 10
    dur = bars * 4 * beat

    def build_l1(n, add):
        t = np.arange(n) / SR
        for hz, amp in [(midi_to_hz(45), 0.13), (midi_to_hz(52), 0.08)]:
            exact_hz = round(hz * dur) / dur
            lfo = 0.8 + 0.2 * np.sin(2 * np.pi * (1.0 / dur) * t)
            add(np.sin(2 * np.pi * exact_hz * t) * amp * lfo, 0.0, 0.0)
        melody = [
            [(0.0, 62), (1.0, 65), (2.0, 69), (3.0, 67)],
            [(0.0, 65), (1.5, 62), (2.5, 60), (3.5, 62)],
            [(0.0, 69), (1.0, 72), (2.0, 69), (3.0, 65)],
            [(0.0, 64), (1.0, 62), (2.5, 57)],
            [(0.0, 62), (0.75, 64), (1.5, 67), (2.5, 65), (3.25, 62)],
        ]
        for bar in range(bars):
            base = bar * 4 * beat
            add(sape_pluck(midi_to_hz(50), 2.2, 0.30, 0.8), base, pan=-0.3)
            add(sape_pluck(midi_to_hz(57), 1.8, 0.22, 0.75), base + 2.0 * beat, pan=-0.2)
            for step, note in melody[bar % len(melody)]:
                add(sape_pluck(midi_to_hz(note), 1.7, 0.48, 0.55), base + step * beat, pan=0.2)
            if bar % 2 == 1:
                add(chime_note(midi_to_hz(81 if bar % 4 == 1 else 74), 1.8, 0.18), base + 2.0 * beat, pan=0.45)

    save_ogg(make_loop_stereo(dur, build_l1), os.path.join(MUSIC_DIR, "level_1.ogg"))

    # 3. level_2.ogg — 85 BPM, 12 bars gentle weaving rhythm (Textile Exhibition)
    beat = 60.0 / 85.0
    bars = 12
    dur = bars * 4 * beat

    def build_l2(n, add):
        t = np.arange(n) / SR
        for hz, amp in [(midi_to_hz(48), 0.10), (midi_to_hz(55), 0.07)]:
            exact_hz = round(hz * dur) / dur
            add(np.sin(2 * np.pi * exact_hz * t) * amp, 0.0, 0.0)
        # Steady weaving ostinato in C major pentatonic (C4=60, D4=62, E4=64, G4=67, A4=69, C5=72)
        weave_l = [60, 67, 64, 67, 62, 67, 64, 60]
        top_phrases = [
            [(0, 72), (1.0, 69), (2.0, 67), (3.0, 64)],
            [(0, 69), (0.5, 72), (1.5, 74), (2.5, 72), (3.0, 69)],
            [(0, 67), (1.0, 64), (2.0, 62), (3.0, 64)],
            [(0, 72), (1.0, 74), (2.0, 76), (3.0, 72)],
        ]
        for bar in range(bars):
            base = bar * 4 * beat
            for i, note in enumerate(weave_l):
                add(sape_pluck(midi_to_hz(note), 0.85, 0.30, 0.6), base + i * 0.5 * beat, pan=-0.3)
            for step, note in top_phrases[bar % len(top_phrases)]:
                add(sape_pluck(midi_to_hz(note), 1.3, 0.50, 0.45), base + step * beat, pan=0.28)
            # Soft hand drum weaving pulse
            add(hand_drum(105.0, 0.22, 0.34), base + 0.0 * beat, pan=-0.1)
            add(hand_drum(145.0, 0.16, 0.22), base + 1.5 * beat, pan=0.15)
            add(hand_drum(105.0, 0.22, 0.28), base + 2.0 * beat, pan=-0.1)
            add(bamboo_hit(580.0, 0.14, 0.16), base + 3.0 * beat, pan=0.35)

    save_ogg(make_loop_stereo(dur, build_l2), os.path.join(MUSIC_DIR, "level_2.ogg"))

    # 4. level_3.ogg — 95 BPM, 12 bars darker determined Craft & Shield Exhibition (E minor pentatonic)
    beat = 60.0 / 95.0
    bars = 12
    dur = bars * 4 * beat

    def build_l3(n, add):
        t = np.arange(n) / SR
        for hz, amp in [(midi_to_hz(40), 0.14), (midi_to_hz(47), 0.09)]:
            exact_hz = round(hz * dur) / dur
            lfo = 0.82 + 0.18 * np.sin(2 * np.pi * (3.0 / dur) * t)
            add(np.sin(2 * np.pi * exact_hz * t) * amp * lfo, 0.0, 0.0)
        # E minor pentatonic: E4=64, G4=67, A4=69, B4=71, D5=74, E5=76
        phrases = [
            [(0.0, 64), (0.5, 67), (1.0, 71), (2.0, 69), (3.0, 67)],
            [(0.0, 64), (1.0, 62), (2.0, 64), (2.5, 67), (3.5, 69)],
            [(0.0, 71), (0.5, 74), (1.5, 71), (2.5, 69), (3.0, 67)],
            [(0.0, 69), (1.0, 67), (2.0, 64), (3.0, 59)],
        ]
        for bar in range(bars):
            base = bar * 4 * beat
            # Determined low wooden drum pulses
            for step, freq, vel in [(0.0, 78.0, 0.48), (1.0, 118.0, 0.25), (1.5, 78.0, 0.34), (2.0, 78.0, 0.42), (3.0, 130.0, 0.28), (3.5, 110.0, 0.24)]:
                add(hand_drum(freq, 0.24, vel), base + step * beat, pan=-0.15)
            add(sape_pluck(midi_to_hz(52), 1.2, 0.34, 0.7), base, pan=-0.35)
            add(sape_pluck(midi_to_hz(59), 1.0, 0.28, 0.7), base + 2.0 * beat, pan=-0.3)
            for step, note in phrases[bar % len(phrases)]:
                add(sape_pluck(midi_to_hz(note), 1.2, 0.54, 0.45), base + step * beat, pan=0.25)
            add(bamboo_hit(420.0, 0.12, 0.18), base + 2.5 * beat, pan=0.4)

    save_ogg(make_loop_stereo(dur, build_l3), os.path.join(MUSIC_DIR, "level_3.ogg"))

    # 5. ending.ogg — 100 BPM, 12 bars bright joyful sunrise victory (G major pentatonic)
    beat = 60.0 / 100.0
    bars = 12
    dur = bars * 4 * beat

    def build_ending(n, add):
        t = np.arange(n) / SR
        # Warm uplifting strings pad (G3, B3, D4)
        for hz, amp in [(midi_to_hz(55), 0.11), (midi_to_hz(59), 0.07), (midi_to_hz(62), 0.08)]:
            exact_hz = round(hz * dur) / dur
            lfo = 0.88 + 0.12 * np.sin(2 * np.pi * (2.0 / dur) * t)
            add(np.sin(2 * np.pi * exact_hz * t) * amp * lfo, 0.0, 0.0)
        # Bright G major pentatonic: G4=67, A4=69, B4=71, D5=74, E5=76, G5=79
        phrases = [
            [(0.0, 67), (0.5, 71), (1.0, 74), (2.0, 79), (2.5, 76), (3.0, 74)],
            [(0.0, 71), (0.5, 74), (1.0, 76), (2.0, 74), (3.0, 71)],
            [(0.0, 69), (0.5, 71), (1.0, 74), (2.0, 76), (2.5, 79), (3.0, 81)],
            [(0.0, 79), (1.0, 74), (2.0, 71), (3.0, 67)],
        ]
        for bar in range(bars):
            base = bar * 4 * beat
            for i, note in enumerate([55, 62, 59, 62]):
                add(sape_pluck(midi_to_hz(note), 1.1, 0.34, 0.5), base + i * beat, pan=-0.25)
            for step, note in phrases[bar % len(phrases)]:
                add(sape_pluck(midi_to_hz(note), 1.3, 0.56, 0.35), base + step * beat, pan=0.22)
            # Joyful bamboo & morning chime sparkle
            add(bamboo_hit(640.0, 0.14, 0.20), base + 1.0 * beat, pan=-0.4)
            add(bamboo_hit(780.0, 0.14, 0.18), base + 3.0 * beat, pan=0.4)
            if bar % 2 == 0:
                add(chime_note(midi_to_hz(86 if bar % 4 == 0 else 83), 1.5, 0.22), base + 0.0, pan=0.35)

    save_ogg(make_loop_stereo(dur, build_ending), os.path.join(MUSIC_DIR, "ending.ogg"))


def generate_sfx():
    # 1. tap.ogg — short soft belian wooden click (<0.15 s)
    dur = 0.12
    n = int(SR * dur)
    t = np.arange(n) / SR
    sig = (
        np.sin(2 * np.pi * 680 * t) * np.exp(-t * 58.0)
        + 0.45 * np.sin(2 * np.pi * 1580 * t) * np.exp(-t * 95.0)
    ) * (1.0 - np.exp(-t * 1400.0))
    save_ogg(sig, os.path.join(SFX_DIR, "tap.ogg"))

    # 2. page.ogg — old parchment page turn & settle (0.45 s)
    dur = 0.45
    n = int(SR * dur)
    t = np.arange(n) / SR
    rng = np.random.default_rng(101)
    noise = rng.standard_normal(n)
    b, a = butter(3, [900.0 / (SR / 2), 5200.0 / (SR / 2)], btype="band")
    rustle = filtfilt(b, a, noise)
    env = (
        0.75 * np.exp(-((t - 0.12) / 0.08) ** 2)
        + 1.0 * np.exp(-((t - 0.27) / 0.06) ** 2)
        + 0.35 * np.exp(-((t - 0.36) / 0.04) ** 2)
    )
    thump = 0.18 * np.sin(2 * np.pi * 190 * t) * np.exp(-((t - 0.33) / 0.025) ** 2)
    save_ogg(rustle * env + thump, os.path.join(SFX_DIR, "page.ogg"))

    # 3. slide.ogg — smooth wooden tile sliding on timber board (0.28 s)
    dur = 0.28
    n = int(SR * dur)
    t = np.arange(n) / SR
    rng = np.random.default_rng(202)
    noise = rng.standard_normal(n)
    b, a = butter(3, [420.0 / (SR / 2), 2100.0 / (SR / 2)], btype="band")
    scrape = filtfilt(b, a, noise) * np.sin(np.pi * np.clip(t / 0.20, 0, 1)) ** 1.4
    click_end = 0.55 * np.sin(2 * np.pi * 460 * np.maximum(0, t - 0.19)) * np.exp(-np.maximum(0, t - 0.19) * 65.0) * (t >= 0.19)
    save_ogg(scrape * 0.7 + click_end, os.path.join(SFX_DIR, "slide.ogg"))

    # 4. success.ogg — warm magical golden chime, two rising notes (0.95 s)
    dur = 0.95
    n = int(SR * dur)
    out = np.zeros(n)
    c1 = chime_note(midi_to_hz(74), 0.72, 0.75)  # D5
    c2 = chime_note(midi_to_hz(81), 0.78, 0.85)  # A5
    c3 = chime_note(midi_to_hz(86), 0.65, 0.40)  # D6 sparkle
    out[:len(c1)] += c1
    off2 = int(0.14 * SR)
    out[off2:off2 + len(c2)] += c2
    off3 = int(0.24 * SR)
    out[off3:off3 + len(c3)] += c3
    save_ogg(out, os.path.join(SFX_DIR, "success.ogg"))

    # 5. wrong.ogg — gentle soft low wooden thud (0.38 s, non-harsh)
    dur = 0.38
    n = int(SR * dur)
    t = np.arange(n) / SR
    s1 = hand_drum(165.0, 0.18, 0.7)
    s2 = hand_drum(128.0, 0.24, 0.85)
    out = np.zeros(n)
    out[:len(s1)] += s1
    off = int(0.11 * SR)
    out[off:off + len(s2)] += s2
    save_ogg(out, os.path.join(SFX_DIR, "wrong.ogg"))

    # 6. door.ogg — heavy carved stone passage door sliding slowly open + settle thump (2.4 s)
    dur = 2.4
    n = int(SR * dur)
    t = np.arange(n) / SR
    rng = np.random.default_rng(303)
    rumble = rng.standard_normal(n)
    b1, a1 = butter(3, [42.0 / (SR / 2), 210.0 / (SR / 2)], btype="band")
    low_grind = filtfilt(b1, a1, rumble)
    b2, a2 = butter(3, [260.0 / (SR / 2), 880.0 / (SR / 2)], btype="band")
    grit = filtfilt(b2, a2, rumble) * 0.25
    env = np.clip(t / 0.30, 0, 1) * np.clip((2.15 - t) / 0.35, 0, 1)
    mod = 0.8 + 0.2 * np.sin(2 * np.pi * 4.5 * t)
    settle_t = np.maximum(0.0, t - 2.02)
    thump = (t >= 2.02) * np.sin(2 * np.pi * 62.0 * settle_t) * np.exp(-settle_t * 11.0) * 0.9
    save_ogg((low_grind + grit) * env * mod + thump, os.path.join(SFX_DIR, "door.ogg"))

    # 7. tick.ogg — short dry antique wooden clock tick (0.12 s)
    dur = 0.12
    n = int(SR * dur)
    t = np.arange(n) / SR
    sig = (
        np.sin(2 * np.pi * 1150 * t) * np.exp(-t * 82.0)
        + 0.5 * np.sin(2 * np.pi * 2420 * t) * np.exp(-t * 125.0)
    ) * (1.0 - np.exp(-t * 1800.0))
    save_ogg(sig, os.path.join(SFX_DIR, "tick.ogg"))

    # 8. reward.ogg — joyful triumphant Sape & golden chimes fanfare + soft drum roll (2.5 s)
    dur = 2.5
    n = int(SR * dur)
    out = np.zeros(n)
    # Soft rising drum roll leading into fanfare
    for i in range(6):
        h = hand_drum(115.0 + i * 8, 0.16, 0.20 + i * 0.06)
        pos = int(i * 0.08 * SR)
        out[pos:pos + len(h)] += h
    # Triumphant G major Sape + golden chime arpeggio
    fanfare = [(0.45, 67), (0.65, 71), (0.85, 74), (1.10, 79)]
    for start_s, m in fanfare:
        p = sape_pluck(midi_to_hz(m), 1.2, 0.65, 0.35)
        c = chime_note(midi_to_hz(m + 12), 1.3, 0.55)
        pos = int(start_s * SR)
        m_len = min(len(p), n - pos)
        out[pos:pos + m_len] += p[:m_len]
        c_len = min(len(c), n - pos)
        out[pos:pos + c_len] += c[:c_len]
    # Final warm chord shimmer
    for m in [67, 71, 74, 79]:
        c = chime_note(midi_to_hz(m), 1.25, 0.32)
        pos = int(1.10 * SR)
        c_len = min(len(c), n - pos)
        out[pos:pos + c_len] += c[:c_len]
    fade = int(0.15 * SR)
    out[-fade:] *= np.linspace(1.0, 0.0, fade)
    save_ogg(out, os.path.join(SFX_DIR, "reward.ogg"))


if __name__ == "__main__":
    print("Generating 5 looping BGM tracks...")
    generate_music()
    print("Generating 8 museum SFX clips...")
    generate_sfx()
    print("All 13 Ogg Vorbis audio files generated successfully.")
