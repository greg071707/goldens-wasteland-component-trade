// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

// Game-free parts of the command map link (website <-> plugin), so they can be unit-tested anywhere.
namespace GwInfantry.Core
{
    /// <summary>One order from the command map page, as the gw-command worker passes it on.</summary>
    public class MapOrder
    {
        /// <summary>Worker row id (for the log only).</summary>
        public long Id;
        /// <summary>Steam id of the linked player who sent it (decimal text: too big for a JS number).</summary>
        public string Steam;
        public string Kind;
        /// <summary>Soldier ids (NpcRecord.Id, 32 hex digits). Empty = none.</summary>
        public List<string> Ids = new List<string>();
        /// <summary>World position for move / attackmove / focus / block attacks.</summary>
        public double? X, Y, Z;
        /// <summary>Grid entity id (decimal text) for embark, block attacks, or a move onto a grid.</summary>
        public string Grid;
        /// <summary>Character entity id (decimal text) for attack.</summary>
        public string Target;
    }

    public static class CommandRules
    {
        public static readonly string[] Kinds =
        {
            "move", "attackmove", "hold", "follow", "recall", "embark", "disembark", "dig", "weld",
            "hostile", "defensive", "attack", "focus",
        };

        public const int MaxIdsPerOrder = 100;

        /// <summary>Null when the order is well formed, else why not. Ownership and range are checked in game.</summary>
        public static string Check(MapOrder o)
        {
            if (o == null) return "empty order";
            if (string.IsNullOrEmpty(o.Kind) || Array.IndexOf(Kinds, o.Kind) < 0) return "unknown order " + (o.Kind ?? "");
            ulong steam;
            if (!ulong.TryParse(o.Steam, out steam) || steam == 0) return "no player";
            if (o.Ids == null) o.Ids = new List<string>();
            if (o.Ids.Count > MaxIdsPerOrder) return "too many soldiers in one order";
            foreach (var id in o.Ids) { Guid g; if (!Guid.TryParse(id, out g)) return "bad soldier id"; }
            if (o.Kind != "focus" && o.Ids.Count == 0) return "pick soldiers first";
            bool needsPoint = o.Kind == "move" || o.Kind == "attackmove" || o.Kind == "focus";
            if (needsPoint && !HasPoint(o)) return "no point given";
            if (HasPoint(o) && !(Finite(o.X.Value) && Finite(o.Y.Value) && Finite(o.Z.Value))) return "bad point";
            long e;
            if (o.Kind == "embark" && !long.TryParse(o.Grid, out e)) return "no vehicle given";
            if (o.Kind == "attack" && !long.TryParse(o.Target, out e) && !(long.TryParse(o.Grid, out e) && HasPoint(o))) return "no target given";
            return null;
        }

        public static bool HasPoint(MapOrder o) { return o.X.HasValue && o.Y.HasValue && o.Z.HasValue; }

        static bool Finite(double v) { return !double.IsNaN(v) && !double.IsInfinity(v) && Math.Abs(v) < 1e9; }

        public static string IdOf(Guid id) { return id.ToString("N"); }

        // ---------------------------------------------------------------- link codes

        // No 0/O, 1/I/L: typed from a phone or a TV screen.
        const string CodeChars = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

        public static string NewLinkCode(Random rng)
        {
            var sb = new StringBuilder(6);
            for (int i = 0; i < 6; i++) sb.Append(CodeChars[rng.Next(CodeChars.Length)]);
            return sb.ToString();
        }

        public static bool LooksLikeCode(string s)
        {
            if (s == null || s.Length != 6) return false;
            foreach (var c in s) if (CodeChars.IndexOf(c) < 0) return false;
            return true;
        }

        // ---------------------------------------------------------------- grid shapes

        /// <summary>What a block is, so the map can colour seats, doors and so on.</summary>
        public enum BlockKind : byte { Armor = 0, Seat = 1, Door = 2, Medical = 3, Weapon = 4, Functional = 5, Glass = 6, Cryo = 7 }

        public struct BlockCell
        {
            public short MinX, MinY, MinZ;
            public byte SizeX, SizeY, SizeZ;
            public BlockKind Kind;
        }

        public const int BytesPerBlock = 10;

        /// <summary>
        /// Packs blocks as 10 bytes each (min x,y,z as little-endian int16; size x,y,z in cells; kind), gzipped and
        /// base64'd. The page undoes it with DecompressionStream('gzip').
        /// </summary>
        public static string Pack(IList<BlockCell> blocks)
        {
            var raw = new byte[blocks.Count * BytesPerBlock];
            int o = 0;
            foreach (var b in blocks)
            {
                raw[o++] = (byte)b.MinX; raw[o++] = (byte)(b.MinX >> 8);
                raw[o++] = (byte)b.MinY; raw[o++] = (byte)(b.MinY >> 8);
                raw[o++] = (byte)b.MinZ; raw[o++] = (byte)(b.MinZ >> 8);
                raw[o++] = b.SizeX; raw[o++] = b.SizeY; raw[o++] = b.SizeZ;
                raw[o++] = (byte)b.Kind;
            }
            using (var ms = new MemoryStream())
            {
                using (var gz = new GZipStream(ms, CompressionLevel.Optimal, true)) gz.Write(raw, 0, raw.Length);
                return Convert.ToBase64String(ms.ToArray());
            }
        }

        public static List<BlockCell> Unpack(string packed)
        {
            var list = new List<BlockCell>();
            byte[] raw;
            using (var src = new MemoryStream(Convert.FromBase64String(packed)))
            using (var gz = new GZipStream(src, CompressionMode.Decompress))
            using (var dst = new MemoryStream()) { gz.CopyTo(dst); raw = dst.ToArray(); }
            for (int o = 0; o + BytesPerBlock <= raw.Length; o += BytesPerBlock)
                list.Add(new BlockCell
                {
                    MinX = (short)(raw[o] | raw[o + 1] << 8),
                    MinY = (short)(raw[o + 2] | raw[o + 3] << 8),
                    MinZ = (short)(raw[o + 4] | raw[o + 5] << 8),
                    SizeX = raw[o + 6], SizeY = raw[o + 7], SizeZ = raw[o + 8],
                    Kind = (BlockKind)raw[o + 9],
                });
            return list;
        }

        /// <summary>Terrain heights (decimetres above the patch centre, clamped to int16) as base64 little-endian.</summary>
        public static string PackHeights(IList<double> metres)
        {
            var raw = new byte[metres.Count * 2];
            for (int i = 0; i < metres.Count; i++)
            {
                double d = Math.Round(metres[i] * 10);
                short v = (short)Math.Max(short.MinValue, Math.Min(short.MaxValue, d));
                raw[i * 2] = (byte)v; raw[i * 2 + 1] = (byte)(v >> 8);
            }
            return Convert.ToBase64String(raw);
        }

        /// <summary>Change key for a grid's shape: block count plus its cell bounds. Cheap; no block walk.</summary>
        public static string ShapeKey(int blockCount, int minX, int minY, int minZ, int maxX, int maxY, int maxZ)
        {
            return blockCount + ":" + minX + "," + minY + "," + minZ + ":" + maxX + "," + maxY + "," + maxZ;
        }
    }
}
