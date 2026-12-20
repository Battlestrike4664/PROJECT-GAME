"""
Synthesizes all 13 seamless Ogg Vorbis audio files for The Lost Heritage:
  - 5 calm, cute & cozy looping BGM tracks (Assets/_Project/Resources/Audio/Music/):
      menu.ogg    — "Lanterns & Starlight"  (3/4 Music-Box Waltz, F Major, 96 BPM, 30.0s)
      level_1.ogg — "Quiet Entrance Hall"   (Kalimba & Felt Piano, C Major, 80 BPM, 36.0s)
      level_2.ogg — "Woven Threads"         (Kalimba & Ocarina, G Major, 88 BPM, 32.7s)
      level_3.ogg — "Enchanted Gallery"     (Felt Piano & Celesta, D Major, 82 BPM, 35.1s)
      ending.ogg  — "Sunrise Boardwalk"     (Music Box, Ocarina & Bells, G Major, 96 BPM, 40.0s)
  - 8 tactile museum Foley & feedback SFX (Assets/_Project/Resources/Audio/SFX/)
Uses numpy, scipy, wave, and imageio_ffmpeg's bundled ffmpeg to encode Ogg Vorbis (.ogg).
Pass --music-only to rebuild only the 5 music tracks (leaves SFX untouched).
"""
import math
import os
import subprocess
import sys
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


def save_ogg(samples, out_path, q="5", target_rms=None):
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    data = samples.astype(np.float64)
    if target_rms is not None:
        rms = math.sqrt(float(np.mean(data ** 2)))
        if rms > 1e-6:
            data = data * (target_rms / rms)
        # Soft-knee ceiling only above 0.72 so average loudness stays evenly matched across all tracks
        peak_pre = float(np.max(np.abs(data)))
        if peak_pre > 0.84:
            over = np.maximum(0.0, np.abs(data) - 0.72)
            limited = np.sign(data) * (0.72 + 0.12 * np.tanh(over / 0.12))
            data = np.where(np.abs(data) > 0.72, limited, data)
    peak = float(np.max(np.abs(data)))
    if peak > 0.84:
        data = data / peak * 0.84
    elif target_rms is None and peak > 0.0001:
        data = data / peak * 0.84

    pcm = np.clip(data * 32767.0, -32767, 32767).astype(np.int16)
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


def smooth_fade(sig, fade_in_s=0.006, fade_out_s=0.04):
    n = len(sig)
    fi = min(n // 4, int(fade_in_s * SR))
    fo = min(n // 2, int(fade_out_s * SR))
    if fi > 1:
        sig[:fi] *= 0.5 - 0.5 * np.cos(np.linspace(0.0, math.pi, fi))
    if fo > 1:
        sig[-fo:] *= 0.5 + 0.5 * np.cos(np.linspace(0.0, math.pi, fo))
    return sig


# ---------- Cozy & Cute Instruments ----------

def felt_piano(freq, dur, velocity=0.55, seed=0):
    """Warm upright felt piano: muffled gentle harmonics, subtle string inharmonicity, soft hammer puff."""
    n = max(64, int(SR * dur))
    t = np.arange(n, dtype=np.float64) / SR
    # Tiny pitch settle on strike like real felt string tension
    pitch_curve = freq * (1.0 + 0.0016 * np.exp(-t * 48.0))
    phase = 2.0 * math.pi * np.cumsum(pitch_curve) / SR
    att = 1.0 - np.exp(-t * 145.0)

    bright = min(1.0, freq / 520.0)
    sig = (
        1.000 * np.sin(phase) * np.exp(-t * (1.45 + 0.55 * bright))
        + 0.280 * np.sin(2.0006 * phase) * np.exp(-t * (2.65 + 0.90 * bright))
        + 0.095 * np.sin(3.0018 * phase) * np.exp(-t * (4.40 + 1.40 * bright))
        + 0.030 * np.sin(4.0042 * phase) * np.exp(-t * (6.60 + 2.00 * bright))
    ) * att

    # Warm felt muffler low-pass
    cutoff = min(2300.0, max(580.0, freq * 3.6 + 380.0))
    b, a = butter(2, cutoff / (SR / 2.0))
    sig = lfilter(b, a, sig)

    # Whisper-soft felt hammer thump
    rng = np.random.default_rng(int(freq * 13) + seed * 31 + 7)
    puff = rng.standard_normal(n) * np.exp(-t * 115.0) * att
    bp_b, bp_a = butter(2, min(0.45, 420.0 / (SR / 2.0)))
    puff = lfilter(bp_b, bp_a, puff) * 0.075

    return smooth_fade((sig + puff) * velocity, 0.008, min(0.09, dur * 0.18))


def music_box(freq, dur, velocity=0.45):
    """Sparkling, adorable celesta / music-box tine with silky bell decay."""
    n = max(64, int(SR * dur))
    t = np.arange(n, dtype=np.float64) / SR
    att = 1.0 - np.exp(-t * 380.0)
    sig = (
        1.000 * np.sin(2.0 * math.pi * freq * t) * np.exp(-t * 1.95)
        + 0.175 * np.sin(2.0 * math.pi * (freq * 2.0005) * t) * np.exp(-t * 3.9)
        + 0.060 * np.sin(2.0 * math.pi * (freq * 3.0012) * t) * np.exp(-t * 6.8)
        + 0.025 * np.sin(2.0 * math.pi * (freq * 4.0020) * t) * np.exp(-t * 11.5)
        + 0.042 * np.sin(2.0 * math.pi * (freq * 5.4200) * t) * np.exp(-t * 42.0)
    ) * att
    cutoff = min(5600.0, max(1800.0, freq * 5.5))
    b, a = butter(2, cutoff / (SR / 2.0))
    sig = lfilter(b, a, sig)
    return smooth_fade(sig * velocity, 0.003, min(0.06, dur * 0.15))


def kalimba(freq, dur, velocity=0.48, seed=0):
    """Cute hollow wooden thumb-piano pluck with gentle resonant warmth."""
    n = max(64, int(SR * dur))
    t = np.arange(n, dtype=np.float64) / SR
    att = 1.0 - np.exp(-t * 290.0)
    sig = (
        1.000 * np.sin(2.0 * math.pi * freq * t) * np.exp(-t * (2.4 + freq / 1600.0))
        + 0.130 * np.sin(2.0 * math.pi * (freq * 2.0) * t) * np.exp(-t * 5.6)
        + 0.165 * np.sin(2.0 * math.pi * (freq * 3.96) * t) * np.exp(-t * 28.0)
    ) * att

    # Tiny soft thumb flick transient
    rng = np.random.default_rng(int(freq * 19) + seed * 17 + 3)
    click = rng.standard_normal(n) * np.exp(-t * 210.0)
    hi = min(0.45, 2200.0 / (SR / 2.0))
    lo = min(hi * 0.4, 700.0 / (SR / 2.0))
    b, a = butter(2, [lo, hi], btype="band")
    click = lfilter(b, a, click) * 0.055

    cutoff = min(3800.0, max(1200.0, freq * 4.8))
    b2, a2 = butter(2, cutoff / (SR / 2.0))
    out = lfilter(b2, a2, sig + click)
    return smooth_fade(out * velocity, 0.004, min(0.06, dur * 0.18))


def ocarina(freq, dur, velocity=0.38, seed=0):
    """Sweet singing wooden flute / ocarina with delayed soft vibrato and gentle breath air."""
    n = max(64, int(SR * dur))
    t = np.arange(n, dtype=np.float64) / SR

    # Soft swell envelope
    att_s = min(0.075, dur * 0.22)
    rel_s = min(0.14, dur * 0.30)
    env = np.ones(n, dtype=np.float64)
    na = max(2, int(att_s * SR))
    nr = max(2, int(rel_s * SR))
    env[:na] = np.sin(np.linspace(0.0, math.pi / 2.0, na)) ** 1.45
    env[-nr:] *= np.cos(np.linspace(0.0, math.pi / 2.0, nr)) ** 1.45

    # Gentle delayed vibrato
    vib_fade = np.clip((t - 0.14) / 0.24, 0.0, 1.0)
    vib = 1.0 + 0.0052 * vib_fade * np.sin(2.0 * math.pi * 4.85 * t)
    phase = 2.0 * math.pi * np.cumsum(freq * vib) / SR

    tone = (
        1.000 * np.sin(phase)
        + 0.115 * np.sin(2.0 * phase)
        + 0.022 * np.sin(3.0 * phase)
    )

    # Subtle airy breath
    rng = np.random.default_rng(int(freq * 29) + seed * 41 + 11)
    breath = rng.standard_normal(n)
    lo = max(200.0, freq * 0.85) / (SR / 2.0)
    hi = min(SR * 0.44, max(freq * 2.1, freq + 550.0)) / (SR / 2.0)
    b, a = butter(2, [lo, hi], btype="band")
    breath = lfilter(b, a, breath) * 0.024

    return (tone + breath) * env * velocity


def glock_bell(freq, dur, velocity=0.22):
    """Feather-light twinkling star bell for cute sparkles."""
    n = max(64, int(SR * dur))
    t = np.arange(n, dtype=np.float64) / SR
    att = 1.0 - np.exp(-t * 500.0)
    sig = (
        1.0 * np.sin(2.0 * math.pi * freq * t) * np.exp(-t * 2.6)
        + 0.13 * np.sin(2.0 * math.pi * (freq * 2.0) * t) * np.exp(-t * 5.2)
        + 0.055 * np.sin(2.0 * math.pi * (freq * 2.756) * t) * np.exp(-t * 16.0)
    ) * att
    b, a = butter(2, min(0.45, 5200.0 / (SR / 2.0)))
    return smooth_fade(lfilter(b, a, sig) * velocity, 0.002, min(0.05, dur * 0.2))


def soft_shaker(dur=0.11, velocity=0.065, seed=0):
    """Whisper-soft brushed shaker pulse."""
    n = max(32, int(SR * dur))
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(700 + seed * 13)
    noise = rng.standard_normal(n)
    b, a = butter(2, [3400.0 / (SR / 2.0), 7200.0 / (SR / 2.0)], btype="band")
    sig = lfilter(b, a, noise)
    env = np.sin(math.pi * np.clip(t / dur, 0.0, 1.0)) ** 1.8
    return sig * env * velocity


def soft_woodtap(freq=640.0, dur=0.085, velocity=0.08):
    """Cute tiny rounded wooden tap (soft cozy pulse)."""
    n = max(32, int(SR * dur))
    t = np.arange(n, dtype=np.float64) / SR
    sig = np.sin(2.0 * math.pi * freq * t) * np.exp(-t * 48.0) * (1.0 - np.exp(-t * 800.0))
    return smooth_fade(sig * velocity, 0.002, 0.02)


def add_warm_pad(add, midi_notes, total_dur, amp=0.065, lfo_cycles=2):
    """Exact-integer-cycle lush velvet pad bed — 100% seamless around the loop."""
    n = int(round(SR * total_dur))
    t = np.arange(n, dtype=np.float64) / SR
    lfo = 0.84 + 0.16 * np.sin(2.0 * math.pi * (lfo_cycles / total_dur) * t)
    for idx, m in enumerate(midi_notes):
        hz = midi_to_hz(m)
        cycles = max(1, round(hz * total_dur))
        exact_hz = cycles / total_dur
        detune_cycles = max(1, cycles + (1 if idx % 2 == 0 else -1))
        detune_hz = detune_cycles / total_dur
        # Soft triangle-like warm blend
        w1 = np.sin(2.0 * math.pi * exact_hz * t)
        w2 = np.sin(2.0 * math.pi * detune_hz * t) * 0.25
        h2 = np.sin(2.0 * math.pi * (exact_hz * 2.0) * t) * 0.06
        pan = -0.35 + 0.7 * (idx / max(1, len(midi_notes) - 1))
        add((w1 + w2 + h2) * lfo * (amp / max(1, len(midi_notes) * 0.65)), 0.0, pan=pan)


# ---------- Seamless Circular Stereo Loop + Velvet Reverb ----------

def make_loop_stereo(duration_s, builder_fn, reverb_wet=0.30, reverb_decay=2.8, seed=42):
    """
    Builds a mathematically seamless stereo loop:
      1. Wraps every note tail around the exact loop boundary.
      2. Applies stereo velvet-hall reverb via circular FFT convolution (zero seam).
      3. Applies frequency-domain master warmth EQ (HP 52 Hz, LP 8.2 kHz, zero seam).
    """
    n = int(round(SR * duration_s))
    left = np.zeros(n, dtype=np.float64)
    right = np.zeros(n, dtype=np.float64)

    def add(sig, start_s, pan=0.0):
        idx = int(round(start_s * SR))
        gl = math.cos((pan + 1.0) * math.pi / 4.0)
        gr = math.sin((pan + 1.0) * math.pi / 4.0)
        m = len(sig)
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
                # Accumulate multi-wrap cleanly
                pos2 = 0
                offset = first
                while offset < m:
                    chunk = min(n, m - offset)
                    left[pos2:pos2 + chunk] += sig[offset:offset + chunk] * gl
                    right[pos2:pos2 + chunk] += sig[offset:offset + chunk] * gr
                    offset += chunk

    def add_chime_stereo(freq, dur, start_s, vel=0.40, pan=0.0):
        """Music box with dreamy slight stereo chorus."""
        s1 = music_box(freq, dur, vel)
        s2 = music_box(freq * 1.0012, dur, vel * 0.28)
        add(s1, start_s, pan=pan)
        add(s2, start_s + 0.004, pan=max(-0.85, min(0.85, -pan * 0.65)))

    builder_fn(n, add, add_chime_stereo)

    # Synthetic stereo velvet reverb impulse response (circular convolution = 0 seam)
    ir_len = min(n, int(SR * 2.0))
    t_ir = np.arange(ir_len, dtype=np.float64) / SR
    pre = int(0.012 * SR)
    rise = int(0.028 * SR)
    env_ir = np.zeros(ir_len, dtype=np.float64)
    active = np.arange(max(0, ir_len - pre), dtype=np.float64) / SR
    raw_env = 0.62 * np.exp(-active * reverb_decay) + 0.38 * np.exp(-active * (reverb_decay * 0.52))
    if rise > 1 and rise < len(raw_env):
        raw_env[:rise] *= np.sin(np.linspace(0.0, math.pi / 2.0, rise)) ** 1.5
    env_ir[pre:] = raw_env

    bp_b, bp_a = butter(2, [190.0 / (SR / 2.0), 2900.0 / (SR / 2.0)], btype="band")
    rng = np.random.default_rng(seed)
    ir_l = lfilter(bp_b, bp_a, rng.standard_normal(ir_len) * env_ir)
    ir_r = lfilter(bp_b, bp_a, rng.standard_normal(ir_len) * env_ir)
    ir_l /= max(1e-6, math.sqrt(float(np.sum(ir_l ** 2))))
    ir_r /= max(1e-6, math.sqrt(float(np.sum(ir_r ** 2))))

    ir_l_pad = np.zeros(n, dtype=np.float64)
    ir_r_pad = np.zeros(n, dtype=np.float64)
    ir_l_pad[:ir_len] = ir_l
    ir_r_pad[:ir_len] = ir_r

    fl = np.fft.rfft(left)
    fr = np.fft.rfft(right)
    wet_l = np.fft.irfft(fl * np.fft.rfft(ir_l_pad), n=n)
    wet_r = np.fft.irfft(fr * np.fft.rfft(ir_r_pad), n=n)

    # Gentle cross-feed for cozy room width
    out_l = left * (1.0 - reverb_wet * 0.45) + (wet_l * 0.78 + wet_r * 0.22) * reverb_wet
    out_r = right * (1.0 - reverb_wet * 0.45) + (wet_r * 0.78 + wet_l * 0.22) * reverb_wet

    # Seamless frequency-domain master warmth EQ (gentle HP 52 Hz, smooth LP 8.2 kHz)
    freqs = np.fft.rfftfreq(n, 1.0 / SR)
    hp = np.where(freqs > 0, 1.0 / np.sqrt(1.0 + (52.0 / np.maximum(1.0, freqs)) ** 4), 0.0)
    lp = 1.0 / np.sqrt(1.0 + (freqs / 8200.0) ** 4)
    eq = hp * lp
    out_l = np.fft.irfft(np.fft.rfft(out_l) * eq, n=n)
    out_r = np.fft.irfft(np.fft.rfft(out_r) * eq, n=n)

    return np.stack([out_l, out_r], axis=1)


def play_rolled_chord(add, notes, start_s, dur, vel=0.22, spread_s=0.022, pan=-0.12, seed=0):
    """Plays a soft rolled felt piano chord like fingers gliding gently across keys."""
    for i, m in enumerate(notes):
        p = pan + (i - (len(notes) - 1) * 0.5) * 0.09
        v = vel * (0.92 + 0.08 * (1.0 if i == 0 else 0.7))
        add(felt_piano(midi_to_hz(m), dur, v, seed=seed + i), start_s + i * spread_s, pan=max(-0.8, min(0.8, p)))


# ---------- 5 Calm & Cute Original Music Tracks ----------

def generate_music():
    # Remove any old .ogg files in MUSIC_DIR first so only new calm & cute tracks exist
    os.makedirs(MUSIC_DIR, exist_ok=True)
    for fn in os.listdir(MUSIC_DIR):
        if fn.lower().endswith(".ogg"):
            os.remove(os.path.join(MUSIC_DIR, fn))

    # 1. menu.ogg — "Lanterns & Starlight" (3/4 Music-Box Waltz, F Major, 96 BPM, 16 bars = 30.0s)
    beat = 60.0 / 96.0
    bars = 16
    dur = bars * 3 * beat

    def build_menu(n, add, chime):
        # Soft dreamy warm Fmaj9 pad across entire loop (exact cycles)
        add_warm_pad(add, [53, 57, 60, 64, 67], dur, amp=0.058, lfo_cycles=2)

        chords = [
            (41, [57, 60, 64]),  # Fmaj7
            (40, [55, 60, 64]),  # C/E
            (38, [57, 60, 65]),  # Dm7
            (45, [55, 60, 64]),  # Am7
            (46, [57, 62, 65]),  # Bbmaj7
            (45, [57, 60, 65]),  # F/A
            (43, [58, 62, 65]),  # Gm7
            (48, [55, 58, 62]),  # C7sus4 -> C
            (46, [57, 62, 65]),  # Bbmaj7
            (48, [55, 60, 64]),  # C6
            (45, [55, 60, 64]),  # Am7
            (38, [57, 60, 65]),  # Dm7
            (43, [58, 62, 65]),  # Gm7
            (45, [57, 60, 65]),  # F/A
            (46, [57, 62, 65]),  # Bbmaj7
            (48, [55, 58, 62]),  # C7sus4 (loops warmly back to Fmaj7)
        ]

        # Cute swaying music-box waltz melody (beat offset, midi, vel)
        melody = [
            [(0.0, 72, 0.44), (1.0, 76, 0.40), (2.0, 77, 0.44)],
            [(0.0, 79, 0.46), (1.5, 76, 0.36), (2.0, 72, 0.40)],
            [(0.0, 74, 0.44), (1.0, 72, 0.38), (2.0, 69, 0.42)],
            [(0.0, 72, 0.44), (2.0, 74, 0.36)],
            [(0.0, 77, 0.45), (1.0, 76, 0.38), (2.0, 74, 0.42)],
            [(0.0, 72, 0.44), (1.0, 69, 0.36), (2.0, 72, 0.40)],
            [(0.0, 70, 0.43), (1.0, 74, 0.40), (2.0, 72, 0.40)],
            [(0.0, 72, 0.42), (1.5, 70, 0.34), (2.0, 67, 0.38)],
            # B section — slightly higher & sweeter!
            [(0.0, 77, 0.46), (1.0, 79, 0.42), (2.0, 81, 0.48)],
            [(0.0, 79, 0.46), (1.0, 76, 0.40), (2.0, 74, 0.40)],
            [(0.0, 76, 0.44), (1.0, 72, 0.38), (2.0, 74, 0.40)],
            [(0.0, 72, 0.42), (1.5, 69, 0.34), (2.0, 69, 0.38)],
            [(0.0, 70, 0.43), (1.0, 72, 0.40), (2.0, 74, 0.44)],
            [(0.0, 77, 0.45), (1.0, 76, 0.38), (2.0, 72, 0.40)],
            [(0.0, 74, 0.45), (1.0, 72, 0.39), (2.0, 70, 0.40)],
            [(0.0, 72, 0.44), (1.5, 70, 0.36), (2.5, 69, 0.32)],
        ]

        for b_idx in range(bars):
            base = b_idx * 3 * beat
            bass, tri = chords[b_idx]
            # Felt piano waltz: bass on beat 1, soft rolled chord on 2 and 3
            add(felt_piano(midi_to_hz(bass), 1.9 * beat * 1.4, 0.25, seed=b_idx), base, pan=-0.22)
            play_rolled_chord(add, tri, base + 1.0 * beat, 1.3 * beat, vel=0.145, spread_s=0.018, pan=-0.10, seed=b_idx * 3)
            play_rolled_chord(add, tri, base + 2.0 * beat, 1.15 * beat, vel=0.125, spread_s=0.018, pan=-0.06, seed=b_idx * 3 + 1)

            # Sparkling Music Box melody
            for step, m, v in melody[b_idx]:
                chime(midi_to_hz(m), 1.65, base + step * beat, vel=v, pan=0.22)

            # Occasional twinkling high star bell on phrase tops
            if b_idx in (0, 4, 8, 12):
                add(glock_bell(midi_to_hz(tri[-1] + 24), 1.7, 0.14), base + 2.5 * beat, pan=0.45)

    save_ogg(make_loop_stereo(dur, build_menu, reverb_wet=0.34, reverb_decay=2.5, seed=101), os.path.join(MUSIC_DIR, "menu.ogg"), target_rms=0.135)

    # 2. level_1.ogg — "Quiet Entrance Hall" (Kalimba & Felt Piano, C Major, 80 BPM, 12 bars = 36.0s)
    beat = 60.0 / 80.0
    bars = 12
    dur = bars * 4 * beat

    def build_l1(n, add, chime):
        add_warm_pad(add, [48, 55, 59, 64], dur, amp=0.056, lfo_cycles=2)

        chords = [
            (48, [60, 64, 67, 71]),  # Cmaj7
            (45, [57, 60, 64, 67]),  # Am7
            (41, [57, 60, 64, 65]),  # Fmaj7
            (43, [55, 59, 62, 64]),  # G6
            (40, [55, 59, 62, 67]),  # Em7
            (45, [57, 60, 64, 67]),  # Am7
            (50, [57, 60, 65, 69]),  # Dm7
            (43, [55, 60, 62, 65]),  # G7sus4
            (41, [57, 60, 64, 65]),  # Fmaj7
            (40, [55, 59, 62, 67]),  # Em7
            (50, [57, 60, 65, 69]),  # Dm7
            (43, [55, 59, 62, 67]),  # G6/G
        ]

        # Cute curious kalimba melody
        kal_mel = [
            [(0.0, 72, 0.44), (1.0, 74, 0.36), (1.5, 76, 0.42), (2.5, 79, 0.44), (3.5, 76, 0.34)],
            [(0.0, 76, 0.42), (1.0, 74, 0.36), (2.0, 72, 0.42), (3.0, 69, 0.38)],
            [(0.0, 72, 0.42), (0.75, 74, 0.34), (1.5, 76, 0.42), (2.5, 74, 0.36), (3.25, 72, 0.36)],
            [(0.0, 71, 0.40), (1.0, 74, 0.38), (2.5, 79, 0.40)],
            [(0.0, 76, 0.44), (1.0, 79, 0.42), (2.0, 81, 0.44), (3.0, 79, 0.38)],
            [(0.0, 76, 0.42), (1.0, 72, 0.38), (2.0, 74, 0.40), (3.0, 72, 0.36)],
            [(0.0, 69, 0.40), (0.75, 72, 0.34), (1.5, 74, 0.42), (2.5, 77, 0.44), (3.5, 76, 0.36)],
            [(0.0, 74, 0.42), (2.0, 72, 0.36), (3.0, 71, 0.34)],
            [(0.0, 77, 0.44), (1.0, 76, 0.38), (2.0, 72, 0.40), (3.0, 74, 0.38)],
            [(0.0, 76, 0.44), (1.0, 74, 0.36), (2.0, 71, 0.38), (3.0, 72, 0.36)],
            [(0.0, 74, 0.42), (1.0, 72, 0.38), (2.0, 69, 0.40), (3.0, 72, 0.38)],
            [(0.0, 71, 0.40), (1.0, 74, 0.40), (2.0, 76, 0.38), (3.0, 74, 0.36)],
        ]

        for b_idx in range(bars):
            base = b_idx * 4 * beat
            bass, notes = chords[b_idx]
            # Warm felt piano chords (beat 1 rolled, soft echo on beat 3)
            add(felt_piano(midi_to_hz(bass), 3.6 * beat, 0.25, seed=b_idx), base, pan=-0.28)
            play_rolled_chord(add, notes[:3], base + 0.03, 2.8 * beat, vel=0.145, spread_s=0.028, pan=-0.16, seed=b_idx * 5)
            add(felt_piano(midi_to_hz(notes[1]), 1.6 * beat, 0.12, seed=b_idx + 20), base + 2.0 * beat, pan=-0.12)
            add(felt_piano(midi_to_hz(notes[2]), 1.6 * beat, 0.11, seed=b_idx + 30), base + 2.5 * beat, pan=-0.04)

            # Kalimba cute lead
            for step, m, v in kal_mel[b_idx]:
                add(kalimba(midi_to_hz(m), 1.4, v, seed=b_idx), base + step * beat, pan=0.20)

            # Delicate twinkling celesta answer every 2 bars
            if b_idx % 2 == 1:
                chime(midi_to_hz(notes[-1] + 12), 1.6, base + 3.0 * beat, vel=0.24, pan=0.42)
            if b_idx % 4 == 2:
                add(glock_bell(midi_to_hz(84), 1.6, 0.13), base + 1.5 * beat, pan=-0.38)

    save_ogg(make_loop_stereo(dur, build_l1, reverb_wet=0.33, reverb_decay=2.6, seed=202), os.path.join(MUSIC_DIR, "level_1.ogg"), target_rms=0.132)

    # 3. level_2.ogg — "Woven Threads" (Kalimba weaving + Ocarina flute, G Major, 88 BPM, 12 bars = 32.7s)
    beat = 60.0 / 88.0
    bars = 12
    dur = bars * 4 * beat

    def build_l2(n, add, chime):
        add_warm_pad(add, [43, 50, 54, 59], dur, amp=0.048, lfo_cycles=2)

        # (bass, [arp 8 notes])
        chords = [
            (43, [62, 66, 67, 71, 67, 66, 62, 67]),  # Gmaj7
            (42, [62, 66, 69, 71, 69, 66, 62, 66]),  # D/F#
            (40, [59, 62, 67, 71, 67, 62, 59, 64]),  # Em7
            (48, [60, 62, 64, 67, 64, 62, 60, 64]),  # Cadd9
            (43, [62, 66, 67, 71, 67, 66, 62, 67]),  # Gmaj7
            (47, [59, 62, 66, 69, 66, 62, 59, 66]),  # Bm7
            (48, [60, 64, 67, 71, 67, 64, 60, 64]),  # Cmaj7
            (50, [62, 64, 67, 69, 67, 64, 62, 67]),  # D6sus4
            (48, [60, 64, 67, 71, 67, 64, 60, 67]),  # Cmaj7
            (47, [59, 62, 66, 71, 66, 62, 59, 66]),  # Bm7
            (45, [57, 60, 64, 67, 64, 60, 57, 64]),  # Am7
            (50, [62, 64, 67, 69, 67, 64, 62, 66]),  # D7sus4 -> D
        ]

        # Sweet singing ocarina melody (offset_beats, dur_beats, midi, vel)
        flute_mel = [
            [(0.0, 1.4, 79, 0.34), (1.5, 0.9, 78, 0.30), (2.5, 1.4, 74, 0.33)],
            [(0.0, 1.8, 76, 0.32), (2.0, 1.8, 74, 0.30)],
            [(0.0, 1.0, 71, 0.30), (1.0, 1.0, 74, 0.32), (2.0, 1.8, 79, 0.34)],
            [(0.0, 1.4, 76, 0.32), (1.5, 0.9, 74, 0.28), (2.5, 1.3, 72, 0.30)],
            [(0.0, 1.4, 79, 0.34), (1.5, 0.9, 81, 0.35), (2.5, 1.4, 83, 0.36)],
            [(0.0, 1.8, 81, 0.34), (2.0, 1.8, 78, 0.31)],
            [(0.0, 1.0, 76, 0.32), (1.0, 1.0, 79, 0.34), (2.0, 1.8, 81, 0.35)],
            [(0.0, 3.2, 79, 0.33)],
            [(0.0, 1.4, 83, 0.35), (1.5, 0.9, 81, 0.33), (2.5, 1.3, 79, 0.33)],
            [(0.0, 1.8, 78, 0.32), (2.0, 1.8, 74, 0.30)],
            [(0.0, 1.0, 76, 0.31), (1.0, 1.0, 74, 0.30), (2.0, 1.8, 72, 0.31)],
            [(0.0, 1.8, 74, 0.32), (2.0, 1.6, 76, 0.28)],
        ]

        for b_idx in range(bars):
            base = b_idx * 4 * beat
            bass, arp = chords[b_idx]
            add(felt_piano(midi_to_hz(bass), 3.6 * beat, 0.23, seed=b_idx), base, pan=-0.28)
            add(felt_piano(midi_to_hz(bass + 12), 1.8 * beat, 0.13, seed=b_idx + 12), base + 2.0 * beat, pan=-0.20)

            # Gentle steady weaving kalimba pattern
            for i, m in enumerate(arp):
                vel = 0.25 if i % 2 == 0 else 0.19
                add(kalimba(midi_to_hz(m), 0.72, vel, seed=i + b_idx), base + i * 0.5 * beat, pan=-0.22 + 0.06 * (i % 4))

            # Singing sweet ocarina melody
            for step, d_beats, m, v in flute_mel[b_idx]:
                add(ocarina(midi_to_hz(m), d_beats * beat, v, seed=b_idx), base + step * beat, pan=0.18)

            # Whisper-soft shaker + delicate wooden tap bounce
            add(soft_shaker(0.10, 0.055, seed=b_idx * 2), base + 1.0 * beat, pan=0.38)
            add(soft_shaker(0.09, 0.045, seed=b_idx * 2 + 1), base + 3.0 * beat, pan=0.38)
            if b_idx % 2 == 0:
                add(soft_woodtap(720.0, 0.08, 0.075), base + 2.5 * beat, pan=-0.38)
            if b_idx in (3, 7, 11):
                chime(midi_to_hz(86), 1.5, base + 3.0 * beat, vel=0.22, pan=0.42)

    save_ogg(make_loop_stereo(dur, build_l2, reverb_wet=0.29, reverb_decay=2.8, seed=303), os.path.join(MUSIC_DIR, "level_2.ogg"), target_rms=0.135)

    # 4. level_3.ogg — "Enchanted Gallery" (Felt Piano & Sparkling Celesta, D Major, 82 BPM, 12 bars = 35.1s)
    beat = 60.0 / 82.0
    bars = 12
    dur = bars * 4 * beat

    def build_l3(n, add, chime):
        add_warm_pad(add, [50, 57, 61, 66], dur, amp=0.054, lfo_cycles=2)

        chords = [
            (50, [62, 66, 69, 73]),  # Dmaj7
            (47, [59, 62, 66, 69]),  # Bm7
            (43, [59, 62, 66, 67]),  # Gmaj7
            (45, [57, 62, 64, 66]),  # A6sus4
            (42, [57, 61, 64, 66]),  # F#m7
            (47, [59, 62, 66, 69]),  # Bm7
            (40, [55, 59, 62, 64]),  # Em7
            (45, [57, 61, 64, 66]),  # A6
            (43, [59, 62, 66, 67]),  # Gmaj7
            (43, [57, 61, 64, 69]),  # A/G
            (42, [57, 61, 64, 69]),  # F#m7
            (45, [57, 62, 64, 69]),  # A6sus4 -> resolves right into Dmaj7
        ]

        # Cozy felt-piano melodic voice + delicate twinkling celesta counter-stars
        piano_mel = [
            [(0.0, 74, 0.34), (1.0, 78, 0.32), (2.0, 81, 0.36), (3.0, 78, 0.30)],
            [(0.0, 76, 0.33), (1.5, 74, 0.30), (2.5, 73, 0.28), (3.25, 74, 0.30)],
            [(0.0, 71, 0.31), (1.0, 74, 0.32), (2.0, 78, 0.35), (3.0, 76, 0.30)],
            [(0.0, 73, 0.32), (1.5, 74, 0.30), (2.5, 76, 0.30)],
            [(0.0, 76, 0.34), (1.0, 78, 0.33), (2.0, 81, 0.36), (3.0, 76, 0.31)],
            [(0.0, 74, 0.33), (1.5, 71, 0.29), (2.5, 73, 0.29)],
            [(0.0, 71, 0.31), (1.0, 74, 0.32), (2.0, 76, 0.34), (3.0, 74, 0.30)],
            [(0.0, 73, 0.32), (2.0, 71, 0.28), (3.0, 69, 0.28)],
            [(0.0, 74, 0.33), (1.0, 76, 0.32), (2.0, 78, 0.35), (3.0, 81, 0.36)],
            [(0.0, 78, 0.34), (1.5, 76, 0.30), (2.5, 74, 0.31)],
            [(0.0, 73, 0.32), (1.0, 76, 0.33), (2.0, 78, 0.34), (3.0, 74, 0.30)],
            [(0.0, 74, 0.33), (1.5, 73, 0.29), (2.5, 71, 0.28)],
        ]

        for b_idx in range(bars):
            base = b_idx * 4 * beat
            bass, notes = chords[b_idx]
            add(felt_piano(midi_to_hz(bass), 3.7 * beat, 0.24, seed=b_idx), base, pan=-0.28)
            play_rolled_chord(add, notes[:3], base + 0.04, 3.0 * beat, vel=0.14, spread_s=0.032, pan=-0.16, seed=b_idx * 4)

            # Soft gentle kalimba pulse on beats 1.5, 2.5, 3.5
            for s_idx, step in enumerate([1.5, 2.5, 3.5]):
                add(kalimba(midi_to_hz(notes[s_idx % len(notes)]), 0.95, 0.20, seed=b_idx + s_idx), base + step * beat, pan=-0.30)

            # Expressive felt piano melody
            for step, m, v in piano_mel[b_idx]:
                add(felt_piano(midi_to_hz(m), 1.8 * beat, v, seed=b_idx + m), base + step * beat, pan=0.14)

            # Cute sparkling music box stars floating above
            chime(midi_to_hz(notes[-1] + 12), 1.6, base + (0.5 if b_idx % 2 == 0 else 2.5) * beat, vel=0.22, pan=0.38)
            if b_idx % 3 == 0:
                add(glock_bell(midi_to_hz(notes[1] + 24), 1.5, 0.13), base + 3.0 * beat, pan=-0.36)
            if b_idx % 2 == 1:
                add(soft_woodtap(680.0, 0.08, 0.06), base + 2.0 * beat, pan=0.32)

    save_ogg(make_loop_stereo(dur, build_l3, reverb_wet=0.36, reverb_decay=2.4, seed=404), os.path.join(MUSIC_DIR, "level_3.ogg"), target_rms=0.132)

    # 5. ending.ogg — "Sunrise Boardwalk" (Happy Music Box, Ocarina & Sunrise Bells, G Major, 96 BPM, 16 bars = 40.0s)
    beat = 60.0 / 96.0
    bars = 16
    dur = bars * 4 * beat

    def build_ending(n, add, chime):
        add_warm_pad(add, [55, 59, 62, 66], dur, amp=0.056, lfo_cycles=2)

        chords = [
            (43, [59, 62, 66, 67]),  # Gmaj7
            (42, [57, 62, 66, 69]),  # D/F#
            (40, [59, 62, 67, 71]),  # Em7
            (50, [59, 62, 66, 69]),  # D6
            (48, [60, 64, 67, 71]),  # Cmaj7
            (47, [59, 62, 67, 71]),  # G/B
            (45, [57, 60, 64, 67]),  # Am7
            (50, [60, 62, 66, 69]),  # D7sus4/D
            # Bright uplifting B section
            (48, [60, 64, 67, 71]),  # Cmaj7
            (48, [62, 66, 69, 71]),  # D6/C
            (47, [59, 62, 66, 69]),  # Bm7
            (40, [59, 62, 67, 71]),  # Em7
            (45, [57, 60, 64, 67]),  # Am7
            (47, [59, 62, 66, 71]),  # Bm7
            (48, [60, 64, 67, 71]),  # Cmaj7
            (50, [62, 66, 67, 69]),  # D6sus4 -> Gmaj7
        ]

        # Joyful, heartwarming melody
        mel = [
            [(0.0, 74, 0.36), (0.5, 76, 0.32), (1.0, 79, 0.40), (2.0, 83, 0.42), (3.0, 81, 0.36)],
            [(0.0, 78, 0.38), (1.0, 76, 0.34), (2.0, 74, 0.38), (3.0, 76, 0.33)],
            [(0.0, 79, 0.38), (1.0, 74, 0.34), (2.0, 71, 0.36), (3.0, 74, 0.34)],
            [(0.0, 76, 0.36), (1.5, 74, 0.33), (2.5, 71, 0.30)],
            [(0.0, 76, 0.38), (1.0, 79, 0.40), (2.0, 81, 0.42), (3.0, 79, 0.36)],
            [(0.0, 79, 0.38), (1.0, 76, 0.34), (2.0, 74, 0.36), (3.0, 71, 0.33)],
            [(0.0, 72, 0.35), (1.0, 74, 0.36), (2.0, 76, 0.38), (3.0, 79, 0.36)],
            [(0.0, 78, 0.38), (2.0, 74, 0.34), (3.0, 76, 0.32)],
            # B section — soaring & cute sunrise joy!
            [(0.0, 83, 0.42), (1.0, 81, 0.38), (2.0, 79, 0.40), (3.0, 76, 0.36)],
            [(0.0, 81, 0.40), (1.0, 78, 0.36), (2.0, 74, 0.36), (3.0, 78, 0.35)],
            [(0.0, 78, 0.38), (1.0, 81, 0.40), (2.0, 83, 0.42), (3.0, 79, 0.38)],
            [(0.0, 79, 0.38), (1.5, 76, 0.34), (2.5, 74, 0.34)],
            [(0.0, 76, 0.38), (1.0, 79, 0.40), (2.0, 81, 0.42), (3.0, 83, 0.40)],
            [(0.0, 83, 0.40), (1.0, 81, 0.38), (2.0, 79, 0.38), (3.0, 74, 0.35)],
            [(0.0, 76, 0.38), (1.0, 79, 0.40), (2.0, 81, 0.42), (3.0, 79, 0.38)],
            [(0.0, 78, 0.38), (1.5, 76, 0.34), (2.5, 74, 0.34)],
        ]

        for b_idx in range(bars):
            base = b_idx * 4 * beat
            bass, notes = chords[b_idx]
            add(felt_piano(midi_to_hz(bass), 3.6 * beat, 0.24, seed=b_idx), base, pan=-0.26)
            play_rolled_chord(add, notes[:3], base + 0.02, 1.8 * beat, vel=0.14, spread_s=0.02, pan=-0.16, seed=b_idx * 6)
            play_rolled_chord(add, notes[:3], base + 2.0 * beat, 1.8 * beat, vel=0.125, spread_s=0.02, pan=-0.10, seed=b_idx * 6 + 3)

            # Bouncy happy kalimba arpeggio
            for i in range(4):
                add(kalimba(midi_to_hz(notes[i]), 0.85, 0.22, seed=b_idx + i), base + (i + 0.5) * beat, pan=-0.25 + 0.14 * i)

            # Sparkling music-box lead
            for step, m, v in mel[b_idx]:
                chime(midi_to_hz(m), 1.5, base + step * beat, vel=v, pan=0.22)

            # Sweet singing ocarina harmony on B section and phrasing accents
            if b_idx >= 8 or b_idx in (0, 2, 4, 6):
                first_step, first_m, _ = mel[b_idx][0]
                add(ocarina(midi_to_hz(first_m), 1.8 * beat, 0.22, seed=b_idx), base + first_step * beat, pan=-0.18)

            # Gentle shaker + sunrise bell sparkle
            add(soft_shaker(0.10, 0.055, seed=b_idx * 2), base + 1.0 * beat, pan=0.40)
            add(soft_shaker(0.09, 0.048, seed=b_idx * 2 + 1), base + 3.0 * beat, pan=0.40)
            if b_idx % 2 == 0:
                add(glock_bell(midi_to_hz(notes[-1] + 24), 1.7, 0.14), base + 0.0, pan=0.44)

    save_ogg(make_loop_stereo(dur, build_ending, reverb_wet=0.33, reverb_decay=2.5, seed=505), os.path.join(MUSIC_DIR, "ending.ogg"), target_rms=0.135)


# ---------- 8 Museum Foley & Feedback SFX ----------

def _sfx_chime(freq, dur=1.4, velocity=0.45):
    n = int(SR * dur)
    t = np.arange(n) / SR
    att = 1.0 - np.exp(-t * 180.0)
    return (
        np.sin(2 * np.pi * freq * t) * np.exp(-t * 2.4)
        + 0.35 * np.sin(2 * np.pi * freq * 2.0 * t) * np.exp(-t * 4.2)
        + 0.14 * np.sin(2 * np.pi * freq * 3.01 * t) * np.exp(-t * 6.5)
    ) * att * velocity


def _sfx_drum(freq=92.0, dur=0.28, velocity=0.65):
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


def generate_sfx():
    # 1. tap.ogg — short soft wooden click (<0.15 s)
    dur = 0.12
    n = int(SR * dur)
    t = np.arange(n) / SR
    sig = (
        np.sin(2 * np.pi * 680 * t) * np.exp(-t * 58.0)
        + 0.45 * np.sin(2 * np.pi * 1580 * t) * np.exp(-t * 95.0)
    ) * (1.0 - np.exp(-t * 1400.0))
    save_ogg(sig, os.path.join(SFX_DIR, "tap.ogg"))

    # 2. page.ogg — parchment page turn & settle (0.45 s)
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

    # 3. slide.ogg — smooth wooden tile sliding (0.28 s)
    dur = 0.28
    n = int(SR * dur)
    t = np.arange(n) / SR
    rng = np.random.default_rng(202)
    noise = rng.standard_normal(n)
    b, a = butter(3, [420.0 / (SR / 2), 2100.0 / (SR / 2)], btype="band")
    scrape = filtfilt(b, a, noise) * np.sin(np.pi * np.clip(t / 0.20, 0, 1)) ** 1.4
    click_end = 0.55 * np.sin(2 * np.pi * 460 * np.maximum(0, t - 0.19)) * np.exp(-np.maximum(0, t - 0.19) * 65.0) * (t >= 0.19)
    save_ogg(scrape * 0.7 + click_end, os.path.join(SFX_DIR, "slide.ogg"))

    # 4. success.ogg — warm golden chime (0.95 s)
    dur = 0.95
    n = int(SR * dur)
    out = np.zeros(n)
    c1 = _sfx_chime(midi_to_hz(74), 0.72, 0.75)
    c2 = _sfx_chime(midi_to_hz(81), 0.78, 0.85)
    c3 = _sfx_chime(midi_to_hz(86), 0.65, 0.40)
    out[:len(c1)] += c1
    off2 = int(0.14 * SR)
    out[off2:off2 + len(c2)] += c2
    off3 = int(0.24 * SR)
    out[off3:off3 + len(c3)] += c3
    save_ogg(out, os.path.join(SFX_DIR, "success.ogg"))

    # 5. wrong.ogg — gentle soft low wooden thud (0.38 s)
    dur = 0.38
    n = int(SR * dur)
    s1 = _sfx_drum(165.0, 0.18, 0.7)
    s2 = _sfx_drum(128.0, 0.24, 0.85)
    out = np.zeros(n)
    out[:len(s1)] += s1
    off = int(0.11 * SR)
    out[off:off + len(s2)] += s2
    save_ogg(out, os.path.join(SFX_DIR, "wrong.ogg"))

    # 6. door.ogg — carved stone passage door sliding open (2.4 s)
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

    # 7. tick.ogg — short wooden clock tick (0.12 s)
    dur = 0.12
    n = int(SR * dur)
    t = np.arange(n) / SR
    sig = (
        np.sin(2 * np.pi * 1150 * t) * np.exp(-t * 82.0)
        + 0.5 * np.sin(2 * np.pi * 2420 * t) * np.exp(-t * 125.0)
    ) * (1.0 - np.exp(-t * 1800.0))
    save_ogg(sig, os.path.join(SFX_DIR, "tick.ogg"))

    # 8. reward.ogg — joyful celesta & kalimba fanfare (2.5 s)
    dur = 2.5
    n = int(SR * dur)
    out = np.zeros(n)
    fanfare = [(0.15, 67), (0.33, 71), (0.51, 74), (0.74, 79)]
    for start_s, m in fanfare:
        p = kalimba(midi_to_hz(m), 1.2, 0.55, seed=m)
        c = music_box(midi_to_hz(m + 12), 1.35, 0.50)
        pos = int(start_s * SR)
        ml = min(len(p), n - pos)
        out[pos:pos + ml] += p[:ml]
        cl = min(len(c), n - pos)
        out[pos:pos + cl] += c[:cl]
    for m in [67, 71, 74, 79]:
        c = _sfx_chime(midi_to_hz(m), 1.5, 0.28)
        pos = int(0.74 * SR)
        cl = min(len(c), n - pos)
        out[pos:pos + cl] += c[:cl]
    fade = int(0.18 * SR)
    out[-fade:] *= np.linspace(1.0, 0.0, fade)
    save_ogg(out, os.path.join(SFX_DIR, "reward.ogg"))


if __name__ == "__main__":
    music_only = "--music-only" in sys.argv
    print("Replacing old music with 5 calm & cute looping BGM tracks...")
    generate_music()
    if not music_only:
        print("Generating 8 museum SFX clips...")
        generate_sfx()
    print("Done.")
