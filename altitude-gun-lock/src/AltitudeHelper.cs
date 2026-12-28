// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using Sandbox.Game.Entities;
using Sandbox.Game.GameSystems;
using VRageMath;

namespace AltitudeGunLock
{
    internal static class AltitudeHelper
    {
        /// <summary>
        /// Height above the planet surface below the point (like the cockpit's "surface" altitude).
        /// Returns false when the point is not in any planet's natural gravity (space).
        /// Negative when underground.
        /// </summary>
        public static bool TryGetSurfaceAltitude(Vector3D position, out double altitude)
        {
            altitude = 0;

            var gravity = MyGravityProviderSystem.CalculateNaturalGravityInPoint(position);
            if (gravity.LengthSquared() < 1e-6f)
                return false;

            var planet = MyGamePruningStructure.GetClosestPlanet(position);
            if (planet == null)
                return false;

            var center = planet.PositionComp.GetPosition();
            var pos = position;
            var surface = planet.GetClosestSurfacePointGlobal(ref pos);

            altitude = Vector3D.Distance(position, center) - Vector3D.Distance(surface, center);
            return true;
        }
    }
}
