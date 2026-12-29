# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Writes the haze under water: Data/GW_WaterHaze.sbc of the planet mod.

usage: python make_haze.py <planet mod folder>

The game knows no water, but it knows weather, and a weather can have fog. Every entry of this file is a weather that looks
like water of one depth: the light that is left there, its colour, and how far one can see. The GwWater server plugin tells
each player's game which one begins at which depth, and the game picks by the place of the camera. Without the plugin
nothing here is ever used.

The name of an entry carries what the plugin has to know: ZGwHaze_<W or A><clearness>_<light>
  W          water, for swimmers and pilots       A   a dry room under water: clearer and darker, no veil in the room
  clearness  how far one can see, in percent of what a swimmer sees
  light      how much light the water above took away: 1000 means 1/e of the green light is left. The entry is meant
             from there down to the next one; with sun, 1000 is 46 m deep, in the evening it is right at the surface
"""
import math
import os
import re
import sys

TOP = (.212, .350, .418)                  # colour of the water right under the surface at noon (linear light)
FLOOR = (.0012, .0046, .0097)             # and where no daylight is left
FADE = (1.55, 1., .89)                    # red goes first, blue last
SEE_TOP, SEE_DEEP, SEE_FADE = 50., 29., 1.4   # how far a swimmer sees: 5 % of the light of a thing comes through
SUN, SUN_FADE = 16., 1.15                 # strength of the sun under water; above water it is 50
AMBIENT, AMBIENT_FADE = .25, 1.1          # share of the light of the sky that still reaches the shaded side of things
STEP = 1.5                                # brightness step from one entry to the next, of 255
DARK = 4.3                                # here the plugin's "dark" depth is
WATER = (67, 100, 150, 220, 330, 500, 750)
ROOM = {330: .70, 500: .50, 800: .35}     # clearness of a dry room and how bright the veil is
SCREEN = ((.005, 18), (.015, 35), (.031, 53), (.05, 64), (.1, 84), (.3, 127), (1., 150))   # light and what the screen shows


def srgb(c):
    return [x * 12.92 if x <= .0031308 else 1.055 * x ** (1 / 2.4) - .055 for x in (max(v, 0) for v in c)]


def linear(c):
    return [x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c]


def colour(light):
    return [t * math.exp(-light * f) + d for t, f, d in zip(TOP, FADE, FLOOR)]


def bright(light):
    return sum(c * w for c, w in zip(colour(light), (.2126, .7152, .0722)))


def screen(light):
    """What the screen shows for this much light, once the eye has got used to it (0 to 255)."""
    x = min(max(math.log(light), math.log(SCREEN[0][0])), math.log(SCREEN[-1][0]))
    for (a, b), (c, d) in zip(SCREEN, SCREEN[1:]):
        if x <= math.log(c):
            return b + (d - b) * (x - math.log(a)) / (math.log(c) - math.log(a))


def steps():
    """Where the entries begin."""
    at, out = 0., []
    while True:
        out.append(int(round(at * 1000)))
        want = bright(at) * math.exp(-STEP / (.43 * screen(bright(at))))
        if want < bright(20.) * 1.12:
            return out
        while bright(at) > want:
            at += .0005


def sky(planet):
    """The planet gives the sun its own colour, by the density of the air (it may be more than 1): what the weather must say."""
    air = re.search(r'<Atmosphere>(?:(?!</Atmosphere>).)*?<Density>([\d.]+)</Density>', planet, re.S)
    look = re.search(r'<AtmosphereSettings>(.*?)</AtmosphereSettings>', planet, re.S)
    if not air or not look:
        sys.exit('the planet has no air')
    get = lambda n: re.search(r'<%s>\s*<X>([\d.]+)</X>\s*<Y>([\d.]+)</Y>\s*<Z>([\d.]+)</Z>\s*</%s>' % (n, n), look[1])
    air = float(air[1])
    out = []
    for n in ('SunColor', 'SunSpecularColor'):
        m = get(n)
        out.append([float(v) for v in m.groups()] if m else None)
    return air, out


def lit(want, air, own):
    """The sun colour to write so that the planet turns it into `want` (linear)."""
    if own is None:
        return srgb(want)
    if abs(1 - air) < .1:
        return own
    return srgb([o * (w - air) / (1 - air) for o, w in zip(linear(own), want)])


def text(planet):
    if len(re.findall('<PlanetGeneratorDefinitions>|<Definition xsi:type="[^"]*PlanetGeneratorDefinition"', planet)) < 1:
        sys.exit('not a planet definition')
    air, (sun, shine) = sky(planet)
    num = lambda v: ('%.4f' % v).rstrip('0').rstrip('.')
    vec = lambda n, c: '<%s><X>%s</X><Y>%s</Y><Z>%s</Z></%s>' % (n, *(num(v) for v in c), n)
    start = steps()
    out = ['<?xml version="1.0"?>',
           '<!-- Copyright (c) 2026 Golden\'s Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See COPYRIGHT.txt. -->',
           '<!-- The haze under water. Written by make_haze.py, used only by the GwWater server plugin. -->',
           '<Definitions xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">',
           '<WeatherEffects>']
    kinds = [('W', c, 1.) for c in WATER] + [('A', c, d) for c, d in ROOM.items()]
    for kind, clear, veil in kinds:
        for i, s in enumerate(start):
            t = (s + (start[i + 1] if i + 1 < len(start) else s + 200)) / 2000
            see = (SEE_DEEP + (SEE_TOP - SEE_DEEP) * math.exp(-t / SEE_FADE)) * clear / 100
            red = (.8 * math.exp(-t * (FADE[0] - 1) * .8), 1., 1.)
            out.append(
                '<WeatherEffect xsi:type="MyObjectBuilder_WeatherEffectDefinition">'
                '<Id><TypeId>WeatherEffectDefinition</TypeId><SubtypeId>ZGwHaze_%s%d_%d</SubtypeId></Id>'
                '<DisplayName>Under water</DisplayName><Public>false</Public>' % (kind, clear, s)
                + vec('FogColor', srgb([c * veil for c in colour(t)])) +
                '<FogDensity>%s</FogDensity><FogMultiplier>1</FogMultiplier><FogSkyboxMultiplier>1</FogSkyboxMultiplier>'
                '<FogAtmoMultiplier>%s</FogAtmoMultiplier><AmbientSound></AmbientSound><EffectName></EffectName>'
                % ('%.5f' % (3 / see), num(1 - AMBIENT * math.exp(-AMBIENT_FADE * t)))
                + vec('SunColor', lit(red, air, sun)) + vec('SunSpecularColor', lit(red, air, shine)) +
                '<SunIntensity>%s</SunIntensity></WeatherEffect>' % num(SUN * math.exp(-SUN_FADE * t)))
    return '\n'.join(out + ['</WeatherEffects>', '</Definitions>', '']), len(start), len(kinds)


def main():
    data = os.path.join(sys.argv[1], 'Data')
    with open(os.path.join(data, 'GW_PlanetGeneratorDefinitions.sbc'), encoding='utf-8-sig') as f:
        s, levels, kinds = text(f.read())
    with open(os.path.join(data, 'GW_WaterHaze.sbc'), 'w', encoding='utf-8', newline='\n') as f:
        f.write(s)
    print('haze: %d depths, %d kinds, %d entries, %.0f KB' % (levels, kinds, levels * kinds, len(s) / 1000))


if __name__ == '__main__':
    main()
