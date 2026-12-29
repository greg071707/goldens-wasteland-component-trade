# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Puts the round sea into the planet definition.

usage: python -I set_round_sea.py <GW_PlanetGeneratorDefinitions.sbc>

Writes the three sheets of the sea as three cloud layers, one after the other, in place of the sea layer that is there, and
takes out the foam layer of planet 1.6 to 1.8. The rest of the file, comments included, stays as it is. Safe to run again.

The game sorts cloud layers by their height and keeps the order of the file for equal heights, seen from above and from
below. So all three have the same height, and the tones come first: the waves are always drawn over them. The first layer is
also the one the GwWater plugin reads.
W makes the water opaque everywhere but in the last 0.3 m in front of the camera. X, Y and Z are the 0.25 that the pictures
were stored brighter (BRIGHT in paint_round_sea.py), written the way the game wants a colour.
"""
import re
import sys

SHEETS = (('GW_SeaSphere', 'GW_Sea'), ('GW_SeaWaves', 'GW_SeaWaves'), ('GW_SeaCoast', 'GW_SeaCoast'))
LAYER = '''<CloudLayer>
				<Model>Models/GW/%s.mwm</Model>
				<Textures>
					<Texture>Textures/GW/Water/%s.dds</Texture>
				</Textures>
				<RelativeAltitude>-1.0</RelativeAltitude>
				<RotationAxis>
					<X>0</X>
					<Y>1</Y>
					<Z>0</Z>
				</RotationAxis>
				<AngularVelocity>0</AngularVelocity>
				<InitialRotation>0</InitialRotation>
				<ScalingEnabled>false</ScalingEnabled>
				<FadeOutRelativeAltitudeStart>0</FadeOutRelativeAltitudeStart>
				<FadeOutRelativeAltitudeEnd>0</FadeOutRelativeAltitudeEnd>
				<Color>
					<X>0.5371</X>
					<Y>0.5371</Y>
					<Z>0.5371</Z>
					<W>10000000000000</W>
				</Color>
			</CloudLayer>'''
ONE = r'<CloudLayer>(?:(?!</CloudLayer>).)*?%s(?:(?!</CloudLayer>).)*?</CloudLayer>'


def put(s):
    crlf = '\r\n' in s
    s = re.sub(r'\s*' + ONE % r'GW_Sea(?:Foam|Waves|Coast)\.mwm', '', s.replace('\r\n', '\n'), flags=re.S)
    found = re.findall(ONE % r'GW_SeaSphere\.mwm', s, flags=re.S)
    if len(found) != 1:
        sys.exit('expected one sea layer, found %d' % len(found))
    s = s.replace(found[0], '\n\t\t\t'.join(LAYER % q for q in SHEETS))
    return s.replace('\n', '\r\n') if crlf else s


def main():
    with open(sys.argv[1], encoding='utf-8-sig', newline='') as f:
        s = f.read()
    with open(sys.argv[1], 'w', encoding='utf-8', newline='') as f:
        f.write(put(s))
    print('round sea set')


if __name__ == '__main__':
    main()
