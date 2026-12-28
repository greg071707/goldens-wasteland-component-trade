// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System.Collections.Generic;

namespace GwWater
{
    // Settings, saved as Instance/GwWater.json. Change them in game with !water set <name> <value>, or edit the file and run !water reload.
    public class WaterConfig
    {
        // Master switch.
        public bool Enabled = true;

        // Planets that have an ocean (planet generator subtype). Empty list = every planet.
        public List<string> Planets = new List<string> { "GWWastelandS4" };

        // Sea level in metres above the planet's base radius. GW Wasteland S4 is built with its coastline at 0 m.
        // Must match the water layer in the planet mod (RelativeAltitude -1 = 0 m). If you change one, change both.
        public double SeaLevelMeters = 0;

        // Float things on exactly the same flat triangles the planet mod draws the sea with
        // (the game's sky-sphere model, read from the server's Content folder). Off = a perfect sphere.
        public bool MatchVisibleSurface = true;
        public string SurfaceModel = "Models/Environment/Sky/CloudSphere.mwm";

        // Lift when a grid is fully under water, as a multiple of its weight.
        // 2.0 = a grid floats with about half of its height under water. Must be above 1 to float.
        public double Buoyancy = 2.0;

        // 0..1. How much of the lift is spread over the grid's corners (keeps boats upright) instead of pushing at the centre.
        public double SelfRighting = 0.5;

        // Water resistance, scaled by how much of the grid is under water.
        // Each second in water removes this share of the speed (0.6 = 60 % per second at full depth) ...
        public double LinearDrag = 0.6;
        // ... plus this much per m/s of speed (makes fast boats top out; ~15-20 m/s with ordinary thrusters).
        public double QuadraticDrag = 0.02;
        // Extra damping on up/down movement so things stop bobbing quickly.
        public double VerticalDrag = 0.8;
        // Share of spin removed each second in water.
        public double AngularDrag = 1.5;

        // Smallest height (m) used for a grid when working out how deep it sits. Stops flat rafts from bouncing.
        public double MinGridHeight = 2.5;

        // Grids heavier than this (kg) do not float. 0 = no limit.
        public double MaxFloatingMassKg = 0;

        // Players: float up in water and feel water drag (jetpack on or off).
        public bool FloatPlayers = true;
        // Lift for players, as a multiple of their weight. A bit above 1 = they slowly rise to the surface.
        public double PlayerBuoyancy = 1.3;
        public double PlayerDrag = 1.5;
        // Keep players' hydrogen full while they are in water, so the jetpack (their "thruster") never runs dry at sea.
        public bool TopUpHydrogenInWater = false;

        // Dropped items and ore float too.
        public bool FloatItems = true;

        // How often (game ticks, 60 = 1 s) the plugin looks for new things in the water.
        public int ScanIntervalTicks = 60;
    }
}
