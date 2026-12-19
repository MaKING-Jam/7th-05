"""효과음 합성기 (김유나). 다운로드 없이 numpy 로 wav 생성.
실행: python -I Tools/sfx_gen.py  →  Assets/Resources/Sfx/Synth/*.wav (44.1kHz 16bit mono)
소리를 바꾸고 싶으면 아래 함수 숫자만 고치고 다시 실행.
"""
import os
import sys
import wave

import numpy as np

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Sfx", "Synth")
rng = np.random.default_rng(7)  # 매번 같은 소리


def t(sec):
    return np.arange(int(SR * sec)) / SR


def env(n, attack=0.002, decay=0.1):
    x = np.arange(n) / SR
    a = np.clip(x / attack, 0, 1)
    return a * np.exp(-x / decay)


def lowpass(x, cutoff):
    # 1차 IIR 로우패스
    k = np.exp(-2 * np.pi * cutoff / SR)
    y = np.empty_like(x)
    acc = 0.0
    for i, v in enumerate(x):
        acc = (1 - k) * v + k * acc
        y[i] = acc
    return y


def highpass(x, cutoff):
    return x - lowpass(x, cutoff)


def tone(freqs, dur, decay=0.15, wave_fn=np.sin):
    """freqs: 시작→끝 주파수(글리산도)"""
    f0, f1 = freqs
    n = int(SR * dur)
    f = np.linspace(f0, f1, n)
    phase = 2 * np.pi * np.cumsum(f) / SR
    return wave_fn(phase) * env(n, 0.003, decay)


def square(p):
    return np.sign(np.sin(p)) * 0.6


def seq(*parts, gap=0.0):
    g = np.zeros(int(SR * gap))
    out = []
    for p in parts:
        out += [p, g]
    return np.concatenate(out)


def clap():
    # 여러 번 겹친 짧은 노이즈 = 손바닥 박수 느낌
    n = int(SR * 0.16)
    x = np.zeros(n)
    for ofs in (0.0, 0.006, 0.013):
        s = int(SR * ofs)
        burst = rng.standard_normal(n - s) * env(n - s, 0.0008, 0.018 if ofs < 0.01 else 0.04)
        x[s:] += burst
    return highpass(lowpass(x, 5000), 700)


def clap_fail():
    # 둔탁한 '퍽' + 바람 빠지는 소리
    n = int(SR * 0.22)
    noise = lowpass(rng.standard_normal(n), 900) * env(n, 0.01, 0.07)
    thud = tone((160, 70), 0.22, 0.06)
    return noise * 0.8 + thud


def kill():
    # 만화 같은 '뽁' (위로 튀는 음) + 짧은 '찍'
    pop = tone((300, 1100), 0.08, 0.03)
    splat = highpass(rng.standard_normal(int(SR * 0.08)), 2000) * env(int(SR * 0.08), 0.001, 0.015) * 0.5
    return seq(pop + splat)


def beetle_shell():
    # '빠직' 금 가는 소리: 짧은 클릭 여러 개
    n = int(SR * 0.2)
    x = np.zeros(n)
    for ofs, amp in ((0.0, 1.0), (0.025, 0.7), (0.045, 0.8), (0.08, 0.4)):
        s = int(SR * ofs)
        m = int(SR * 0.03)
        x[s:s + m] += highpass(rng.standard_normal(m), 1500) * env(m, 0.0005, 0.006) * amp
    return x + tone((900, 500), 0.2, 0.03) * 0.3


def button():
    return tone((1800, 1500), 0.04, 0.012)


def upgrade_pick():
    # 올라가는 차임 도-미-솔-도
    notes = [523, 659, 784, 1047]
    parts = [tone((f, f), 0.12, 0.12) + tone((2 * f, 2 * f), 0.12, 0.06) * 0.3 for f in notes]
    x = seq(*parts[:-1])
    return np.concatenate([x, tone((1047, 1047), 0.4, 0.25)])


def combo_up():
    return tone((900, 1400), 0.07, 0.04, square) * 0.6


def wave_start():
    # '빰-빠밤!' 짧은 시작 신호
    return seq(tone((523, 523), 0.1, 0.06, square), tone((784, 784), 0.25, 0.12, square), gap=0.03) * 0.6


def wave_clear():
    notes = [784, 988, 1175, 1568]
    parts = [tone((f, f), 0.09, 0.08, square) for f in notes[:-1]]
    return np.concatenate([seq(*parts), tone((1568, 1568), 0.45, 0.25, square)]) * 0.6


def game_over():
    # 내려가는 '빠라라람~' (슬픈 트롬본 느낌)
    parts = [tone((f, f * 0.97), 0.28, 0.3, square) for f in (392, 370, 349)]
    last = tone((330, 300), 0.9, 0.6, square)
    vib = 1 + 0.15 * np.sin(2 * np.pi * 6 * t(0.9))
    return np.concatenate([seq(*parts, gap=0.04), last * vib]) * 0.55


def item_use():
    # '뿅' 아래로 떨어졌다 올라오는 소리
    return seq(tone((1200, 400), 0.1, 0.08), tone((400, 1600), 0.15, 0.1))


def save(name, x):
    x = np.asarray(x, dtype=np.float64)
    x = np.concatenate([x, np.zeros(max(0, int(SR * 0.07) - len(x)))])  # Unity WebGL(AAC)은 2049샘플 미만 클립을 못 읽음
    fade = min(len(x), int(SR * 0.01))
    x[-fade:] *= np.linspace(1, 0, fade)  # 끝 '틱' 방지
    x = x / (np.max(np.abs(x)) + 1e-9) * 0.89  # 정규화 (클리핑 방지, -1dB)
    pcm = (x * 32767).astype("<i2")
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    return len(x) / SR


def noise(sec, lo=None, hi=None, attack=0.002, decay=0.1):
    n = int(SR * sec)
    x = rng.standard_normal(n)
    if hi: x = lowpass(x, hi)
    if lo: x = highpass(x, lo)
    return x * env(n, attack, decay)


def mix(*parts):
    n = max(len(p) for p in parts)
    out = np.zeros(n)
    for p in parts:
        out[:len(p)] += p
    return out


def clap_bright():
    return highpass(clap(), 1500)


def clap_tight():
    return noise(0.1, 900, 7000, 0.0005, 0.012)


def kill_squish():
    return mix(tone((500, 180), 0.12, 0.05) * 0.8, noise(0.12, 300, 2500, 0.001, 0.03) * 0.6)


def kill_zap():
    return tone((1500, 300), 0.09, 0.04, square)


def clap_fail_whiff():
    # 헛손질 '휙'
    n = int(SR * 0.25)
    x = rng.standard_normal(n) * np.sin(np.linspace(0, np.pi, n)) ** 2
    return lowpass(highpass(x, 400), 2500)


def multi_kill(k):
    # 마리 수만큼 '뽁'이 빠르게 올라감 + 마지막 반짝
    base = [523, 659, 784, 1047, 1319]
    parts = [tone((f, f * 1.5), 0.06, 0.03) for f in base[:k]]
    return np.concatenate([seq(*parts, gap=0.01), tone((base[k - 1] * 2, base[k - 1] * 2), 0.25, 0.12) * 0.5])


def combo_break():
    return seq(tone((700, 500), 0.1, 0.06, square), tone((450, 250), 0.2, 0.1, square), gap=0.02) * 0.6


def boom(sec=0.6, cutoff=600):
    return mix(noise(sec, None, cutoff, 0.002, sec / 4) * 1.2, tone((120, 40), sec, sec / 3))


def giant_clap():
    return mix(clap() * 1.2, boom(0.5, 800) * 0.8)


def laser():
    # '뾰오옹' 레이저: 톱니파 하강 + 떨림
    n = int(SR * 0.45)
    f = np.linspace(2200, 300, n) * (1 + 0.05 * np.sin(2 * np.pi * 40 * t(0.45)))
    phase = 2 * np.pi * np.cumsum(f) / SR
    saw = 2 * (phase / (2 * np.pi) % 1) - 1
    return saw * env(n, 0.005, 0.2) * 0.7


def dash():
    # 질주 '슈우웅'
    n = int(SR * 0.5)
    x = rng.standard_normal(n) * np.sin(np.linspace(0, np.pi, n)) ** 2
    return mix(lowpass(highpass(x, 800), 4000), tone((300, 900), 0.5, 0.3) * 0.3)


def caffeine():
    # 빠르게 올라가는 아르페지오
    notes = [523, 659, 784, 1047, 1319, 1568, 2093]
    return seq(*[tone((f, f), 0.05, 0.04, square) for f in notes]) * 0.5


def trap_catch():
    # 빨려 들어가는 '쑤욱'
    return mix(tone((200, 800), 0.4, 0.3), noise(0.4, 300, 1500, 0.2, 0.3) * 0.4)


def web_stick():
    # 끈적 '뿌직'
    n = int(SR * 0.35)
    wob = np.sin(2 * np.pi * 18 * t(0.35))
    return tone((300, 200), 0.35, 0.2) * (0.6 + 0.4 * wob) + noise(0.35, 200, 1200, 0.005, 0.08) * 0.4


def monster_spawn():
    return tone((600, 900), 0.06, 0.03) * 0.5


def boss_appear():
    # 낮고 무거운 '두둥'
    return np.concatenate([boom(0.35, 300), boom(0.8, 300) + tone((90, 70), 0.8, 0.5, square) * 0.5])


def boss_kill():
    return np.concatenate([boom(0.7, 1200), wave_clear() * 0.7])


def timer_tick():
    return tone((1000, 1000), 0.04, 0.015)


def timer_last3():
    return tone((1500, 1500), 0.12, 0.08, square) * 0.7


def upgrade_cards_open():
    # 반짝이는 하프 '뜨르릉'
    notes = [784, 988, 1175, 1568, 1976]
    return seq(*[tone((f, f), 0.15, 0.12) for f in notes], gap=-0.0) * 0.6


def stat_max():
    # 최대 강화 '빠밤 빠바밤!'
    a = [tone((f, f), 0.1, 0.08, square) for f in (523, 659, 784)]
    return np.concatenate([seq(*a, gap=0.02), tone((1047, 1047), 0.5, 0.3, square) + tone((1319, 1319), 0.5, 0.3, square) * 0.5]) * 0.5


def game_start():
    return seq(*[tone((f, f), 0.12, 0.1, square) for f in (392, 523, 659)], tone((784, 784), 0.4, 0.25, square), gap=0.03) * 0.55


def restart():
    return seq(tone((523, 523), 0.08, 0.05, square), tone((784, 784), 0.15, 0.1, square), gap=0.02) * 0.55


def stun():
    # 어질어질 '삐요삐요'
    return seq(*[tone((f, f * 0.8), 0.12, 0.1) for f in (1400, 1000, 1400, 1000)])


def fly_breed():
    # 작게 '뿅' + 윙
    buzz = np.sin(2 * np.pi * 220 * t(0.2)) * np.sign(np.sin(2 * np.pi * 30 * t(0.2))) * env(int(SR * 0.2), 0.01, 0.1)
    return seq(tone((800, 1600), 0.06, 0.03), buzz * 0.4)


def cockroach_flee():
    # 다다닥 도망
    clicks = [noise(0.02, 2000, None, 0.0005, 0.004) for _ in range(8)]
    return seq(*clicks, gap=0.035)


SOUNDS = {
    "clap": clap, "clap_fail": clap_fail, "kill": kill, "beetle_shell": beetle_shell,
    "button": button, "upgrade_pick": upgrade_pick, "combo_up": combo_up,
    "wave_start": wave_start, "wave_clear": wave_clear, "game_over": game_over, "item_use": item_use,
    # 변형 (같은 이름_v2/_v3 중 무작위 재생)
    "clap_v2": clap_bright, "clap_v3": clap_tight, "kill_v2": kill_squish, "kill_v3": kill_zap,
    "clap_fail_v2": clap_fail_whiff,
    # 기획안 외 추가
    "multi_kill_2": lambda: multi_kill(2), "multi_kill_3": lambda: multi_kill(3),
    "multi_kill_4": lambda: multi_kill(4), "multi_kill_5": lambda: multi_kill(5),
    "combo_break": combo_break, "giant_clap": giant_clap, "laser": laser, "dash": dash,
    "caffeine": caffeine, "explosion": lambda: boom(0.45, 900), "bomb_explode": lambda: boom(0.8, 700),
    "trap_catch": trap_catch, "web_stick": web_stick, "monster_spawn": monster_spawn,
    "boss_appear": boss_appear, "boss_kill": boss_kill, "timer_tick": timer_tick, "timer_last3": timer_last3,
    "upgrade_cards_open": upgrade_cards_open, "stat_max": stat_max, "game_start": game_start,
    "restart": restart, "stun": stun, "fly_breed": fly_breed, "cockroach_flee": cockroach_flee,
}

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    only = sys.argv[1:] or SOUNDS
    for name in only:
        sec = save(name, SOUNDS[name]())
        # 자체 확인: 파일이 생기고 길이가 0.03~2초
        assert 0.03 < sec < 2, (name, sec)
        print(f"{name}.wav  {sec:.2f}s")
