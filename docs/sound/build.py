"""
Cuts and mixes the game's sounds out of free (CC0) recordings.
    python3 -I build.py <folder with the unpacked packs> <output folder>
Needs numpy, scipy and ffmpeg. The packs, and where they come from, are listed in Audio/SOURCES.txt.
Each pack is unpacked into its own folder, named as in the paths below.
"""
import subprocess, sys
import numpy as np
from pathlib import Path
from scipy.signal import butter, sosfilt, resample
from scipy.io import wavfile

SRC, OUT, RATE = Path(sys.argv[1]), Path(sys.argv[2]), 44100
rng = np.random.default_rng(7)
cache = {}

def load(name):
    if name not in cache:
        raw = subprocess.run(["ffmpeg", "-v", "error", "-i", str(SRC / name), "-ac", "1", "-ar", str(RATE), "-f", "f32le", "-"],
                             capture_output=True, check=True).stdout
        cache[name] = np.frombuffer(raw, "<f4").astype(float)
    return cache[name]

def norm(x, peak=0.9): return x * (peak / max(np.abs(x).max(), 1e-9))
def fade(x, a=0.003, b=0.05):
    x = x.copy(); n, m = min(int(a * RATE), len(x)), min(int(b * RATE), len(x))
    if n: x[:n] *= np.linspace(0, 1, n)
    if m: x[-m:] *= np.linspace(1, 0, m) ** 2
    return x
def cut(name, start=0.0, end=None, pitch=1.0, a=0.003, b=0.05):
    """Pitch below 1 is lower and slower."""
    x = load(name)[int(start * RATE): None if end is None else int(end * RATE)]
    if pitch != 1: x = resample(x, int(len(x) / pitch))
    return norm(fade(x, a, b))
def low(x, hz, order=2): return sosfilt(butter(order, hz, "low", fs=RATE, output="sos"), x)
def high(x, hz, order=2): return sosfilt(butter(order, hz, "high", fs=RATE, output="sos"), x)
def mix(*parts, length=None, b=0.08):
    """Parts are (sound, volume, seconds in)."""
    n = max(int(at * RATE) + len(s) for s, _, at in parts)
    x = np.zeros(n)
    for s, volume, at in parts: x[int(at * RATE):int(at * RATE) + len(s)] += s * volume
    if length: x = x[:int(length * RATE)]
    return fade(x, 0.002, b)
def swell(x, seconds):
    x = x.copy(); n = min(int(seconds * RATE), len(x)); x[:n] *= np.linspace(0, 1, n) ** 1.5; return x
def drive(x, amount): return np.tanh(norm(x, 1) * amount) / np.tanh(amount)
def loop(x, blend=0.4):
    """Folds the end over the start, so it repeats without a click."""
    n = int(blend * RATE); t = np.linspace(0, np.pi / 2, n)
    body = x[:-n].copy(); body[:n] = body[:n] * np.sin(t) + x[-n:] * np.cos(t); return body
def scatter(sounds, seconds, every, volume=(0.4, 1.0), pitch=(0.9, 1.1)):
    """Repeats sounds at uneven times. Wraps around, so it can loop."""
    n = int(seconds * RATE); x = np.zeros(n); at = 0.0
    while at < seconds:
        s = sounds[rng.integers(len(sounds))]; s = resample(s, int(len(s) / rng.uniform(*pitch)))[:n]
        np.add.at(x, (int(at * RATE) + np.arange(len(s))) % n, s * rng.uniform(*volume)); at += every * rng.uniform(0.6, 1.4)
    return x
# How loud each kind of sound should seem, so that similar ones match. The first prefix that fits counts.
LOUDNESS = {"Gun/Rifle": -10, "Gun/Casing": -19, "Gun/Gun_Drop": -17, "Gun/Gun_Raise": -20, "Gun/Bullet": -14,
            "Impacts/Stone": -18, "Impacts/Flesh": -17, "Impacts/Hit": -20, "Impacts/Head": -14,
            "Body/Step": -18, "Body/Jump": -20, "Body/Land": -17, "Body/Hurt": -17, "Body/Death": -13, "Body/Body": -18,
            "Spells/Warn": -13, "Spells/Held": -17, "Spells/Explosion": -8, "Spells/Lightning": -11, "Spells/Blinded": -15,
            "Spells/Ice_Loop": -19, "Spells/Grasp_Loop": -17, "Spells/Bleed": -16, "Spells/Land": -16, "Spells/": -14,
            "Dungeon/Torch": -26, "Dungeon/Round": -18, "Dungeon/Click": -24}

def loudness(x):
    """Of the loudest 0.3 seconds. Ears, and small speakers, count high sounds for more than deep ones."""
    y = high(x, 250); y = y + 0.6 * high(y, 1500, 1)
    n = min(int(0.3 * RATE), len(y)); total = np.cumsum(np.r_[0, y * y])
    return 10 * np.log10(((total[n:] - total[:-n]) / n).max() + 1e-12)
def limit(x):
    """Rounds off what is too loud, instead of cutting it."""
    size = np.abs(x); over = size > 0.6
    x = x.copy(); x[over] = np.sign(x[over]) * (0.6 + 0.35 * np.tanh((size[over] - 0.6) / 0.35)); return x
def save(name, x):
    target = next(value for prefix, value in LOUDNESS.items() if name.startswith(prefix))
    raw = norm(x - x.mean(), 0.9); gain = 1.0
    for _ in range(12): gain = min(gain * 10 ** ((target - loudness(limit(raw * gain))) / 20), 6)
    path = OUT / (name + ".wav"); path.parent.mkdir(parents=True, exist_ok=True)
    wavfile.write(path, RATE, (limit(raw * gain) * 32767).astype("<i2"))

W, B, R, S = "fantasyweapons/sfx/", "breaking/bfh1_", "rpg80/", "sfx100b/sfx100v2_"
AK, WD, RU = "ak47/C_28P.wav", "wood/wood_impact/", "rustle/rustle/rustle"
ST, SN = "fantozzi/Fantozzi-footsteps/flac/Fantozzi-", "swords/sword - StarNinjas/sword."
thump = low(cut("chunky/Chunky_Explosion.mp3", 0.01, 0.9, b=0.6), 160)
chains = [cut(R + f"chain_0{i}.ogg") for i in (1, 2, 3)]
creaks = [cut(WD + f"crack0{i}.mp3.flac", s, e) for i, s, e in ((1, .18, 1.3), (2, .14, 1.5), (4, .2, 1.27), (8, .18, 1.0))]
leaves = [cut(RU + f"{i:02d}.flac") for i in (2, 5, 8, 9, 12, 20)]
whooshes = [high(cut(S + "air_03.ogg", pitch=p), 250) for p in (.6, .75, .9)]
stones = [cut(R + "stones_01.ogg"), cut(R + "stones_04.ogg"), cut(B + "rock_falling_04.ogg"), cut(B + "rock_falling_08.ogg")]

# ---------------------------------------------------------------- Gun
for i, at in enumerate((0.61, 3.25, 6.02, 9.15), 1):
    shot = cut(AK, at - 0.012, at + 1.7, a=0.001, b=1.1)
    action = high(cut(R + "lock_02.ogg"), 1500)
    save(f"Gun/Rifle_Shot_{i}", mix((drive(shot, 2.2), 1, 0), (thump[:int(.35 * RATE)], .35, 0), (action, .09, .05), b=.4))
for i, (f, s) in enumerate((("clink/clink1_0.wav", 1.5), ("clink2/clink2.wav", 1.6), ("clink3/clink3.wav", 1.3)), 1):
    save(f"Gun/Casing_{i}", high(cut(f, pitch=s), 1500))
save("Gun/Gun_Drop", mix((cut(B + "metal_falling_02.ogg"), .7, 0), (cut(B + "wood_hit_02.ogg"), .8, 0)))
save("Gun/Gun_Raise", mix((cut(W + "sheath-squeeze-02.wav"), .5, 0), (cut(R + "lock_01.ogg"), .5, .12)))
save("Gun/Bullet_Pass_1", mix((high(cut(S + "air_03.ogg", pitch=1.5), 900), 1, 0)))
save("Gun/Bullet_Pass_2", mix((high(cut(S + "air_03.ogg", pitch=1.25), 900), 1, 0)))

# ---------------------------------------------------------------- Impacts
for i, (hit, bits) in enumerate((("rock_hit_01", "rock_falling_04"), ("rock_falling_05", "rock_falling_08"), ("rock_falling_06", "rock_falling_07")), 1):
    save(f"Impacts/Stone_{i}", mix((cut(B + hit + ".ogg"), 1, 0), (cut("impact/qubodupImpact/qubodupImpactStone.flac"), .5, 0), (cut(B + bits + ".ogg"), .3, .08)))
for i, (punch, meat) in enumerate(((1, (12.72, 13.06)), (4, (14.8, 15.03)), (5, (22.8, 22.95))), 1):
    save(f"Impacts/Flesh_{i}", mix((cut(f"punch/qubodupPunch/qubodupPunch0{punch}.flac"), 1, 0), (cut("meat/rippingintomeat_0.mp3", *meat), .6, .01)))
save("Impacts/Hit_Confirm", low(cut("punch/qubodupPunch/qubodupPunch04.flac", b=.2), 2200))
save("Impacts/Headshot_Confirm", mix((cut(WD + "impactwood13.mp3.flac", .11, .4), .8, 0), (cut("impact/qubodupImpact/qubodupImpactMeat01.flac", .04), .8, 0)))

# ---------------------------------------------------------------- Body
for i, (stone, boot) in enumerate((("L1", 1), ("R1", 2), ("L2", 3), ("R2", 4), ("L3", 1), ("R3", 2)), 1):
    save(f"Body/Step_{i}", mix((low(cut(ST + f"Stone{stone}.flac"), 5000), .7, 0), (cut(W + f"boots-leather-step-0{boot}.wav", .02), .6, 0)))
save("Body/Jump", mix((cut(W + "boots-leather-jump-01.wav", .02), .8, 0), (cut(W + "sheath-squeeze-03.wav"), .3, 0)))
for i in (2, 3): save(f"Body/Land_{i - 1}", mix((cut(W + f"boots-leather-jump-0{i}.wav", .02, .35), 1, 0), (cut(ST + f"StoneL{i}.flac"), .5, .01), (thump[:int(.2 * RATE)], .3, 0)))
G = "grunts/death_pain_grunts.wav"
for i, (s, e) in enumerate(((6.94, 7.4), (29.86, 30.35), (40.4, 41.05), (38.83, 39.5), (8.36, 9.12)), 1):
    save(f"Body/Hurt_{i}", cut(G, s - .02, e + .06, pitch=.94))
for i, (s, e) in enumerate(((35.97, 37.3), (47.38, 48.95), (.5, 1.88)), 1):
    save(f"Body/Death_{i}", cut(G, s - .02, e + .08, pitch=.92))
save("Body/Body_Fall", mix((cut("punch/qubodupPunch/qubodupPunch02.flac"), 1, .55), (cut(W + "boots-leather-jump-02.wav", .02), .6, .75), (chains[2], .2, .6)))

# ---------------------------------------------------------------- Spells: the warning, heard as one is readied
breath = cut("ghost/ghostbreath.flac", .1, 3.2)
gust = cut("wind/wind_woosh_loop.ogg", 1.0, 2.8, a=.3, b=.8)
charge = low(swell(cut("earth/Earth_Element_Magic_Spell_0.flac", .1, 1.1, b=.4), .5), 900)  # A low rumble shared by all, so any spell is recognised as one.
def warn(*parts, length): return mix((charge, .45, 0), *parts, length=length, b=.3)
SP = "Spells/"
save(SP + "Warn_Shield", warn((low(cut("sfx100a/gong_02.ogg", pitch=.8), 2500), .9, .02), (cut("impact/qubodupImpact/qubodupImpactMetal.flac", pitch=.7), .5, 0), (cut(W + "sword-thermos-scrape-01.wav", pitch=.7), .3, .05), length=1.4))
save(SP + "Warn_Heal", warn((breath[int(.6 * RATE):int(2.2 * RATE)], .8, 0), (low(cut("cure/Cure1.wav", pitch=.5), 2200), .45, .1), length=1.8))
save(SP + "Warn_Bleed", warn((cut(W + "seax-unsheathe-01.wav", pitch=.9), .8, 0), (cut("meat/rippingintomeat_0.mp3", 7.19, 7.98, pitch=.9), .9, .2), (cut(R + "blade_02.ogg", pitch=.8), .4, .02), length=1.2))
save(SP + "Warn_Root", warn((creaks[1], .9, 0), (cut(R + "stones_03.ogg", pitch=.7), .5, .1), length=1.5))
save(SP + "Warn_Storm", warn((cut("thunder/rain-thunder.ogg", 24.3, 26.6, pitch=1.1, a=.08, b=1.2), 1, 0), (gust, .5, 0), (high(cut("thunder/rain-thunder.ogg", 22.5, 24.3, a=.25, b=1), 350), .8, .1), length=2.0))
save(SP + "Warn_Chain", warn((cut("winch/winch - Marker 2.wav", .03, 1.4), .8, 0), (chains[2], .7, 0), (chains[0], .5, .35), length=1.3))
save(SP + "Warn_Swords", warn((cut(SN + "5.ogg", .18, .75), .7, 0), (cut(SN + "8.ogg", .2, .9), .7, .16), (cut(SN + "10.ogg", .17, 1.0), .7, .34), (whooshes[0], .6, .3), length=1.3))
save(SP + "Warn_IceBox", warn((cut("freeze/freeze.wav", .2, 1.6, b=.5), .9, 0), (cut("iceshatter/IceShatters/LedasLuzta4.ogg", pitch=.6), .7, .25), length=1.6))
save(SP + "Warn_Grasp", warn((leaves[2], .7, 0), (leaves[1], .6, .35), (creaks[3], .5, .2), length=1.5))
save(SP + "Warn_Blind", warn((breath[::-1][:int(1.3 * RATE)], 1, 0), (low(breath[int(.5 * RATE):int(1.5 * RATE)], 700), .8, .2), length=1.5))
save(SP + "Warn_Explosive", warn((cut("flare/ignition.flac"), .9, 0), (cut("flame/flame_0.ogg"), .7, 0), length=1.2))

# While it is loaded into the gun: quiet, and different for each, so you know what the next shot carries.
hiss = cut("flare/ignition.flac", .35, 1.05)
fire = high(cut("fire/fire.wav", 4, 16), 120)
def held(x, name): save(SP + name, x)
held(low(scatter([cut("meat/rippingintomeat_0.mp3", *m) for m in ((12.72, 13.06), (14.8, 15.03), (26.92, 27.2))], 3, .28), 3000), "Held_Bleed")
held(scatter(creaks, 4, .8, pitch=(.7, .9)), "Held_Root")
held(loop(low(cut("thunder/rain-thunder.ogg", 27, 31.5), 500) + .3 * high(cut("fire/fire.wav", 5, 9.5), 2500)), "Held_Storm")
held(scatter(chains, 3, .3, pitch=(.75, 1.0)), "Held_Chain")
held(loop(np.concatenate([breath, breath[::-1]])[int(.5 * RATE):int(5 * RATE)]), "Held_Blind")
held(loop(np.concatenate([hiss, hiss[::-1]] * 2) * .6 + .5 * fire[:len(hiss) * 4]), "Held_Explosive")

# The shot itself, on top of the gunshot, then where it lands.
save(SP + "Release", mix((cut("flame/flame_0.ogg", pitch=.9), .9, 0), (high(cut(S + "air_02.ogg", pitch=.6, b=.5), 200), .7, 0), (charge[::-1][:int(.6 * RATE)], .6, 0), b=.4))
save(SP + "Land", mix((cut("flame/flame_0.ogg", pitch=.75), .9, 0), (cut("impact/qubodupImpact/qubodupImpactStone.flac", pitch=.7), .7, 0), (low(cut(S + "air_02.ogg", pitch=.7, b=.6), 3000), .4, .02), b=.3))

# ---------------------------------------------------------------- Spells: what they do
save(SP + "Shield_Hit_1", mix((cut("impact/qubodupImpact/qubodupImpactMetal.flac", pitch=.8), 1, 0), (cut("sfx100a/gong_02.ogg"), .3, 0)))
save(SP + "Shield_Hit_2", mix((cut("impact/qubodupImpact/qubodupImpactMetal.flac", pitch=.95), 1, 0), (cut("sfx100a/gong_02.ogg", pitch=1.1), .3, 0)))
save(SP + "Shield_Break", mix((cut("sfx100a/gong_02.ogg", pitch=.7), .7, 0), (cut(B + "glass_breaking_03.ogg", pitch=.6), .7, .02)))
save(SP + "Root_Grab", mix((creaks[0], .9, .05), (cut(R + "stones_02.ogg", .1, pitch=.7), .8, 0), (thump, .5, 0)))
save(SP + "Bleed_Start", mix((cut("meat/rippingintomeat_0.mp3", 19.02, 20.19), 1, 0)))
save(SP + "Ice_Shatter", mix((cut("iceshatter/IceShatters/LedasLuzta33.ogg", .05, pitch=.8), 1, 0), (cut("icespells/ice.wav", pitch=.7), .6, 0), (thump[:int(.3 * RATE)], .3, 0)))
save(SP + "Ice_Loop", scatter([cut("iceshatter/IceShatters/LedasLuzta.ogg", pitch=.5), cut("iceshatter/IceShatters/LedasLuzta2.ogg", pitch=.45)], 4, .7, volume=(.15, .6)) + .25 * low(loop(cut("wind/wind_woosh_loop.ogg", .5, 4.9)), 900))
blades = scatter([cut(SN + "3.ogg"), cut(SN + "4.ogg"), cut(SN + "6.ogg")], 1.6, .4, volume=(.08, .2), pitch=(.7, .9))
save(SP + "Swords_Loop", scatter(whooshes, 1.6, .2, volume=(.7, 1), pitch=(.9, 1.1)) + blades)
save(SP + "Grasp_Loop", scatter(leaves, 4, .45, volume=(.2, .7), pitch=(.6, .85)) + .3 * scatter(creaks, 4, 1.3, pitch=(.6, .8)))
save(SP + "Grasp_Snap", mix((cut(W + "sword-thermos-scrape-02.wav", pitch=.5), .1, 0), (creaks[2], 1, 0), (leaves[0], .7, 0), (whooshes[1], .8, 0), (thump, .4, .05), length=1.4, b=.4))
save(SP + "Blinded", mix((low(breath, 1200), 1, 0), (low(thump, 90), .8, 0), (cut("heart/heartbeat_slow_0.wav"), .8, .4), (cut("heart/heartbeat_slow_0.wav"), .6, 1.7), length=3, b=.8))
save(SP + "Chain_Hit", mix((cut("impact/qubodupImpact/qubodupImpactMetal.flac"), .8, 0), (chains[2], 1, 0), (whooshes[2], .6, 0)))
winch = cut("winch/winch - Marker #8.wav", .03, 2.0)
save(SP + "Chain_Pull", loop(winch[:int(1.9 * RATE)], .15) + scatter(chains, 1.75, .16, volume=(.3, .6))[:len(loop(winch[:int(1.9 * RATE)], .15))])
save(SP + "Storm_Loop", loop(cut("thunder/rain-thunder.ogg", 3, 13), 1.0) + .8 * np.resize(loop(cut("wind/wind_woosh_loop.ogg")), int(9 * RATE)))
crackle = high(np.concatenate([creaks[0], creaks[3]]), 2500)
for i, (f, s, e) in enumerate((("thunder/rain-thunder.ogg", 22.44, 24.1), (S + "thunder_01.ogg", .85, 2.5), ("expl1/explosion1_0.ogg", .02, 1.6)), 1):
    save(SP + f"Lightning_{i}", mix((drive(cut(f, s, e, a=.001, b=1.0), 1.6), 1, 0), (crackle[(i - 1) * 9000:(i - 1) * 9000 + 14000], .5, 0), b=.5))
ticks, at = [], 0.0  # Two seconds, like the fuse: ticking that speeds up under a rising hiss.
while at < 1.92: ticks.append((cut(R + "stones_04.ogg", 0, .12, pitch=1 + at * .25), .45 + at * .2, at)); at += .26 - at * .1
fuse = np.concatenate([hiss, hiss[::-1], hiss])[:int(1.95 * RATE)]
save(SP + "Bomb_Fuse", mix((swell(fuse, 1.9), .8, 0), (swell(low(cut("earth/Earth_Element_Magic_Spell_0.flac", .05, 1.8, b=.02), 500), 1.7), 1, .1), *ticks, length=2.0, b=.03))
save(SP + "Explosion", mix((drive(cut("expl1/explosion1_0.ogg", .01, 3.4, a=.001, b=1.5), 2), 1, 0), (cut("chunky/Chunky_Explosion.mp3", .01, 3, b=1.5), 1, 0), (cut("cavein/cave_in_-_starninjas_0.ogg", .3, 3.2, b=1.2), .35, .25), b=1.0))

# ---------------------------------------------------------------- Place and menus
save("Dungeon/Torch", loop(fire, 1.0))
save("Dungeon/Round_Start", mix((cut("stonedoor/stone_door.ogg", .1, 1.5, pitch=.85), 1, 0), (thump, .5, 1.45)))
save("Dungeon/Round_Won", low(cut("sfx100a/gong_01.ogg", pitch=.6, b=.8), 1800))
save("Dungeon/Round_Lost", mix((low(cut("sfx100a/gong_02.ogg", pitch=.45, b=1), 700), 1, 0), (low(thump, 100), .6, 0)))
save("Dungeon/Click", low(cut(R + "wood_03.ogg"), 3500))
print(len(list(OUT.rglob("*.wav"))), "sounds")
