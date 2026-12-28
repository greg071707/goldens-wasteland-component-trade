// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using VRage.Game;
using VRage.ObjectBuilders;
using VRage.ObjectBuilders.Private;

namespace GwArmor.Game
{
    /// <summary>
    /// Every grid group is saved before it is rebuilt, as a normal ship blueprint file (bp.sbc layout),
    /// so it can be put back with !armor admin restore, or opened as a blueprint by an admin.
    /// </summary>
    public static class Backups
    {
        public static string Folder(ArmorPlugin p)
        {
            var f = p.Config.BackupFolder;
            var dir = Path.IsPathRooted(f) ? f : Path.Combine(p.Storage, f);
            Directory.CreateDirectory(dir);
            return dir;
        }

        static string Safe(string s)
        {
            var sb = new StringBuilder();
            foreach (var c in s ?? "") sb.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_');
            var r = sb.ToString();
            return r.Length > 40 ? r.Substring(0, 40) : (r.Length == 0 ? "grid" : r);
        }

        public static string Save(ArmorPlugin p, List<MyObjectBuilder_CubeGrid> grids, string gridName, string playerName, string tier)
        {
            var dir = Folder(p);
            var file = Path.Combine(dir, DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "_" + Safe(gridName) + "_to-" + tier + ".sbc");

            var bp = MyObjectBuilderSerializer.CreateNewObject<MyObjectBuilder_ShipBlueprintDefinition>();
            bp.Id = new MyDefinitionId(new MyObjectBuilderType(typeof(MyObjectBuilder_ShipBlueprintDefinition)), Safe(gridName));
            bp.DisplayName = gridName + " (before armor change by " + playerName + ")";
            bp.CubeGrids = grids.ToArray();
            var defs = MyObjectBuilderSerializer.CreateNewObject<MyObjectBuilder_Definitions>();
            defs.ShipBlueprints = new[] { bp };
            if (!MyObjectBuilderSerializerKeen.SerializeXML(file, false, defs)) throw new IOException("could not write " + file);

            // keep the newest KeepBackups files
            foreach (var old in List(p).Skip(p.Config.KeepBackups))
            {
                try { File.Delete(old); } catch (Exception) { }
            }
            return Path.GetFileName(file);
        }

        /// <summary>Backup files, newest first.</summary>
        public static List<string> List(ArmorPlugin p)
        {
            return Directory.GetFiles(Folder(p), "*.sbc").OrderByDescending(f => File.GetLastWriteTimeUtc(f)).ToList();
        }

        public static List<MyObjectBuilder_CubeGrid> Load(string file, out string name)
        {
            name = Path.GetFileNameWithoutExtension(file);
            MyObjectBuilder_Definitions defs;
            if (!MyObjectBuilderSerializerKeen.DeserializeXML(file, out defs) || defs == null || defs.ShipBlueprints == null || defs.ShipBlueprints.Length == 0)
                return null;
            var bp = defs.ShipBlueprints[0];
            if (bp.CubeGrids == null || bp.CubeGrids.Length == 0) return null;
            name = bp.CubeGrids.OrderByDescending(g => g.CubeBlocks != null ? g.CubeBlocks.Count : 0).First().DisplayName ?? name;
            return bp.CubeGrids.ToList();
        }
    }
}
