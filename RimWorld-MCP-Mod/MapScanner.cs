using System;
using System.Text;
using RimWorld;
using Verse;

namespace RimWorldMCP
{
    public static class MapScanner
    {
        public static string ScanMap()
        {
            try
            {
                var map = Find.CurrentMap;
                if (map == null) return "{\"error\":\"no_map\"}";

                var sb = new StringBuilder();
                sb.Append("{");

                sb.Append(string.Format("\"size\":{{\"x\":{0},\"z\":{1}}},", map.Size.x, map.Size.z));

                sb.Append("\"pawns\":[");
                var first = true;
                foreach (var p in map.mapPawns.AllPawnsSpawned)
                {
                    if (p == null || p.Name == null) continue;
                    if (!first) sb.Append(",");
                    first = false;
                    sb.Append(string.Format(
                        "{{\"id\":\"{0}\",\"name\":\"{1}\",\"faction\":\"{2}\",\"humanlike\":{3}}}",
                        p.ThingID ?? "?",
                        p.Name.ToStringFull,
                        (p.Faction != null ? p.Faction.Name : "null"),
                        p.RaceProps.Humanlike.ToString().ToLower()
                    ));
                }
                sb.Append("],");

                sb.Append("\"things\":[");
                first = true;
                int count = 0;
                foreach (var t in map.spawnedThings)
                {
                    if (t == null || t.def == null || !t.Spawned) continue;
                    if (!first) sb.Append(",");
                    first = false;

                    sb.Append("{\"id\":\"");
                    sb.Append(t.ThingID ?? "?");
                    sb.Append("\",\"label\":\"");
                    sb.Append((t.Label ?? "?").Replace("\"", "\\\""));
                    sb.Append("\",\"def\":\"");
                    sb.Append(t.def.defName);
                    sb.Append("\",\"pos\":{");
                    sb.Append("\"x\":");
                    sb.Append(t.Position.x);
                    sb.Append(",\"z\":");
                    sb.Append(t.Position.z);
                    sb.Append("}");
                    if (t.stackCount > 1) { sb.Append(",\"stack\":"); sb.Append(t.stackCount); }
                    sb.Append("}");

                    count++;
                    if (count > 200) break;
                }
                sb.Append("]");

                sb.Append(",\"thing_count\":");
                sb.Append(count);
                sb.Append("}");
                return sb.ToString();
            }
            catch (Exception ex)
            {
                return string.Format("{{\"error\":\"{0}\",\"trace\":\"{1}\"}}", ex.Message, ex.StackTrace);
            }
        }
    }
}
