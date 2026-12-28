# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Puts the round sea into the planet definition.

usage: python -I set_round_sea.py <GW_PlanetGeneratorDefinitions.sbc>

Edits only the sea's cloud layer (the one that uses GW_SeaSphere.mwm) and takes out the foam layer of planet 1.6 to 1.8,
which only made white blotches far away. The rest of the file, comments included, stays as it is. Safe to run again.
"""
import re
import sys

LAYER = '''<CloudLayer>
				<Model>Models/GW/GW_SeaSphere.mwm</Model>
				<Textures>
					<Texture>Textures/GW/Water/GW_Sea.dds</Texture>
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
					<X>1</X>
					<Y>1</Y>
					<Z>1</Z>
					<W>1000000000</W>
				</Color>
			</CloudLayer>'''
ONE = r'<CloudLayer>(?:(?!</CloudLayer>).)*?%s(?:(?!</CloudLayer>).)*?</CloudLayer>'


def put(s):
    crlf = '\r\n' in s
    s = re.sub(r'\s*' + ONE % r'GW_SeaFoam\.mwm', '', s.replace('\r\n', '\n'), flags=re.S)
    found = re.findall(ONE % r'GW_SeaSphere\.mwm', s, flags=re.S)
    if len(found) != 1:
        sys.exit('expected one sea layer, found %d' % len(found))
    s = s.replace(found[0], LAYER)
    return s.replace('\n', '\r\n') if crlf else s


def main():
    with open(sys.argv[1], encoding='utf-8-sig', newline='') as f:
        s = f.read()
    with open(sys.argv[1], 'w', encoding='utf-8', newline='') as f:
        f.write(put(s))
    print('round sea set')


if __name__ == '__main__':
    main()
