# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Puts the sea into the planet definition, or switches its look.

usage: python -I set_sea_look.py <GW_PlanetGeneratorDefinitions.sbc> <tropical|storm|wasteland>

Edits only the sea's cloud layer (the one that uses GW_SeaSphere.mwm) and the foam layer right after it; the rest of
the file, comments included, stays as it is. Safe to run again with another look.
"""
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import make_sea  # noqa: E402


def layer(model, texture, altitude, w):
    return '''<CloudLayer>
				<Model>Models/GW/%s.mwm</Model>
				<Textures>
					<Texture>Textures/GW/Water/%s.dds</Texture>
				</Textures>
				<RelativeAltitude>%s</RelativeAltitude>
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
					<W>%d</W>
				</Color>
			</CloudLayer>''' % (model, texture, altitude, w)


def main():
    path, look = sys.argv[1], sys.argv[2]
    if look not in make_sea.STYLES:
        sys.exit('look must be one of ' + ', '.join(make_sea.STYLES))
    with open(path, encoding='utf-8-sig', newline='') as f:
        s = f.read()
    crlf = '\r\n' in s
    s = s.replace('\r\n', '\n')
    # drop an earlier foam layer, then replace the sea layer
    one = r'<CloudLayer>(?:(?!</CloudLayer>).)*?%s(?:(?!</CloudLayer>).)*?</CloudLayer>'
    s = re.sub(r'\s*' + one % r'GW_SeaFoam\.mwm', '', s, flags=re.S)
    found = re.findall(one % r'GW_SeaSphere\.mwm', s, flags=re.S)
    if len(found) != 1:
        sys.exit('expected one sea layer, found %d' % len(found))
    new = (layer('GW_SeaSphere', 'GW_Sea_' + look, '-1.0', make_sea.WAVE_W) + '\n\n\t\t\t' +
           layer('GW_SeaFoam', 'GW_Sea_%sFoam' % look, make_sea.FOAM_ALTITUDE, make_sea.FOAM_W))
    s = s.replace(found[0], new)
    with open(path, 'w', encoding='utf-8', newline='') as f:
        f.write(s.replace('\n', '\r\n') if crlf else s)
    print('sea look:', look)


if __name__ == '__main__':
    main()
