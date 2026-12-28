// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System.Collections.Generic;

namespace GoldensWasteland.Water
{
    // Settings, saved in the world as Storage/<mod>/GwWater.xml. Admins change them in game with
    // "/water set <name> <value>", or edit the file and run "/water reload".
    // Same names and defaults as the GwWater server plugin, so both behave the same.
    public class WaterSettings
    {
        public bool Enabled = true;

        // Planets that have an ocean (planet generator subtype). Empty list = every planet.
        public List<string> Planets = new List<string> { "GWWastelandS4" };

        // Sea level in metres above the planet's base radius. GW Wasteland S4 has its coastline at 0 m,
        // where the planet mod draws its water layer. If you change this, the visible water stays put.
        public double SeaLevelMeters = 0;

        // Float things on exactly the flat triangles the planet mod draws the sea with. Off = a perfect sphere.
        public bool MatchVisibleSurface = true;

        // Lift when a grid is fully under water, as a multiple of its weight. 2 = floats about half under.
        public double Buoyancy = 2.0;
        // 0..1. Share of the lift spread over the grid's corners (keeps boats upright).
        public double SelfRighting = 0.5;
        // Share of speed lost per second at full depth ...
        public double LinearDrag = 0.6;
        // ... plus this much per m/s (fast boats top out around 15-20 m/s).
        public double QuadraticDrag = 0.02;
        // Extra damping on bobbing up and down.
        public double VerticalDrag = 0.8;
        // Share of spin lost per second.
        public double AngularDrag = 1.5;
        // Smallest height (m) used for a grid, so flat rafts don't bounce.
        public double MinGridHeight = 2.5;
        // Grids heavier than this (kg) sink. 0 = everything floats.
        public double MaxFloatingMassKg = 0;

        // Players float up and feel water drag.
        public bool FloatPlayers = true;
        public double PlayerBuoyancy = 1.3;
        public double PlayerDrag = 1.5;

        // Dropped items and ore float too.
        public bool FloatItems = true;

        // How often (game ticks, 60 = 1 s) the script looks for new things near the water.
        public int ScanIntervalTicks = 60;

        public void Clamp()
        {
            if (Planets == null) Planets = new List<string>();
            if (ScanIntervalTicks < 1) ScanIntervalTicks = 1;
            if (ScanIntervalTicks > 600) ScanIntervalTicks = 600;
            if (Buoyancy < 0) Buoyancy = 0;
            if (SelfRighting < 0) SelfRighting = 0;
            if (SelfRighting > 1) SelfRighting = 1;
            if (MinGridHeight < 0.5) MinGridHeight = 0.5;
        }
    }
}
