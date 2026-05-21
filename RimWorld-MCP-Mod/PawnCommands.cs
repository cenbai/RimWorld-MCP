using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimWorldMCP
{
    [Serializable]
    public class JobRequestData
    {
        public string type;
        public int targetX;
        public int targetZ;
        public string targetThingId;
    }

    public static class PawnCommands
    {
        public static string ListPawns()
        {
            var map = Find.CurrentMap;
            if (map == null) return "[]";

            var sb = new StringBuilder();
            sb.Append("[");
            var first = true;
            foreach (var p in map.mapPawns.AllPawnsSpawned)
            {
                if (p.Faction != Faction.OfPlayer || !p.RaceProps.Humanlike) continue;
                if (!first) sb.Append(",");
                first = false;
                sb.Append(PawnToJson(p));
            }
            sb.Append("]");
            return sb.ToString();
        }

        public static string GetPawnState(string pawnId)
        {
            var pawn = FindPawn(pawnId);
            if (pawn == null) return "{\"error\":\"pawn_not_found\"}";
            return PawnDetailedJson(pawn);
        }

        public static string AssignJob(string pawnId, string jsonBody)
        {
            var pawn = FindPawn(pawnId);
            if (pawn == null) return "{\"error\":\"pawn_not_found\"}";

            try
            {
                var data = UnityEngine.JsonUtility.FromJson<JobRequestData>(jsonBody);
                if (data == null || string.IsNullOrEmpty(data.type))
                    return "{\"error\":\"invalid_request\"}";

                var job = CreateJob(pawn, data);
                if (job == null) return "{\"error\":\"unknown_or_invalid_job\"}";

                pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                return string.Format("{{\"status\":\"assigned\",\"pawn\":\"{0}\",\"job\":\"{1}\"}}", pawnId, data.type);
            }
            catch (Exception ex)
            {
                return string.Format("{{\"error\":\"{0}\"}}", ex.Message);
            }
        }

        private static Pawn FindPawn(string pawnId)
        {
            var map = Find.CurrentMap;
            if (map == null) return null;

            foreach (var p in map.mapPawns.AllPawnsSpawned)
            {
                if (p.Faction != Faction.OfPlayer || !p.RaceProps.Humanlike) continue;
                if (p.ThingID == pawnId) return p;
                if (p.Name.ToStringFull == pawnId) return p;
                var nt = p.Name as NameTriple;
                if (nt != null && (nt.Nick == pawnId || nt.First == pawnId || nt.Last == pawnId))
                    return p;
            }
            return null;
        }

        private static string PawnToJson(Pawn p)
        {
            var curJob = p.jobs != null ? p.jobs.curJob : null;
            var jobName = curJob != null && curJob.def != null ? curJob.def.defName : "none";
            var pos = p.Position;
            var health = p.health != null && p.health.summaryHealth != null
                ? (double)p.health.summaryHealth.SummaryHealthPercent : 0.0;
            var mood = p.needs != null && p.needs.mood != null
                ? (double)p.needs.mood.CurLevelPercentage : 0.0;
            var nick = "";
            var nt = p.Name as NameTriple;
            if (nt != null) nick = nt.Nick;

            return string.Format(
                "{{\"id\":\"{0}\",\"name\":\"{1}\",\"nick\":\"{2}\",\"job\":\"{3}\",\"pos\":{{\"x\":{4},\"z\":{5}}},\"health\":{6:0.00},\"mood\":{7:0.00}}}",
                p.ThingID, p.Name.ToStringFull, nick, jobName,
                pos.x, pos.z, health, mood
            );
        }

        private static string PawnDetailedJson(Pawn p)
        {
            var basic = PawnToJson(p);
            var sb = new StringBuilder();
            sb.Append(basic.Substring(0, basic.Length - 1));
            sb.Append(",\"skills\":{");
            sb.Append(SkillsToJson(p));
            sb.Append("},\"equipment\":[");
            sb.Append(EquipmentToJson(p));
            sb.Append("],\"carrying\":\"");
            sb.Append(p.carryTracker != null && p.carryTracker.CarriedThing != null
                ? p.carryTracker.CarriedThing.Label : "");
            sb.Append("\",\"drafted\":");
            sb.Append(p.Drafted ? "true" : "false");
            sb.Append("}");
            return sb.ToString();
        }

        private static string SkillsToJson(Pawn p)
        {
            var skills = p.skills;
            if (skills == null) return "";

            var first = true;
            var sb = new StringBuilder();
            foreach (var sk in skills.skills)
            {
                if (!first) sb.Append(",");
                first = false;
                sb.Append(string.Format("\"{0}\":{1}", sk.def.defName, sk.Level));
            }
            return sb.ToString();
        }

        private static string EquipmentToJson(Pawn p)
        {
            var eq = p.equipment;
            if (eq == null) return "";

            var first = true;
            var sb = new StringBuilder();
            foreach (var thing in eq.AllEquipmentListForReading)
            {
                if (!first) sb.Append(",");
                first = false;
                sb.Append(string.Format("{{\"id\":\"{0}\",\"label\":\"{1}\",\"def\":\"{2}\"}}",
                    thing.ThingID, thing.Label, thing.def.defName));
            }
            return sb.ToString();
        }

        private static Job CreateJob(Pawn pawn, JobRequestData req)
        {
            var type = req.type.ToLower();

            // Special cases with complex logic
            switch (type)
            {
                case "goto":
                {
                    var cell = new IntVec3(req.targetX, 0, req.targetZ);
                    return JobMaker.MakeJob(JobDefOf.Goto, cell);
                }

                case "haul":
                case "haultocell":
                {
                    if (string.IsNullOrEmpty(req.targetThingId)) return null;
                    var thing = FindThing(req.targetThingId);
                    if (thing == null) return null;

                    var cell = FindBestDropCell(thing);
                    if (!cell.IsValid) return null;

                    return JobMaker.MakeJob(JobDefOf.HaulToCell, thing, cell);
                }

                case "haultocontainer":
                {
                    if (string.IsNullOrEmpty(req.targetThingId)) return null;
                    var thing = FindThing(req.targetThingId);
                    if (thing == null) return null;
                    return JobMaker.MakeJob(JobDefOf.HaulToContainer, thing);
                }

                case "wait":
                {
                    var job = JobMaker.MakeJob(JobDefOf.Wait);
                    job.expiryInterval = 5000;
                    return job;
                }
            }

            // Generic: look up JobDefOf.<type> via reflection
            var field = typeof(RimWorld.JobDefOf).GetField(type, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.IgnoreCase);
            if (field == null) return null;

            var jobDef = field.GetValue(null) as JobDef;
            if (jobDef == null) return null;

            if (req.targetThingId != null)
            {
                var targetThing = FindThing(req.targetThingId);
                if (targetThing != null)
                {
                    if (targetThing is Pawn)
                        return JobMaker.MakeJob(jobDef, targetThing as Pawn);
                    return JobMaker.MakeJob(jobDef, targetThing);
                }
            }

            if (req.targetX != 0 || req.targetZ != 0)
            {
                var cell = new IntVec3(req.targetX, 0, req.targetZ);
                return JobMaker.MakeJob(jobDef, cell);
            }

            return JobMaker.MakeJob(jobDef);
        }

        private static Thing FindThing(string thingId)
        {
            var map = Find.CurrentMap;
            if (map == null) return null;

            foreach (var t in map.spawnedThings)
            {
                if (t.ThingID == thingId) return t;
            }
            return null;
        }

        private static IntVec3 FindBestDropCell(Thing thing)
        {
            var map = Find.CurrentMap;
            if (map == null) return IntVec3.Invalid;

            // Try storage zones first
            var bestCell = IntVec3.Invalid;
            var bestDist = double.MaxValue;

            foreach (var group in map.haulDestinationManager.AllGroups)
            {
                if (!group.Settings.AllowedToAccept(thing)) continue;

                foreach (var cell in group.CellsList)
                {
                    if (!cell.Standable(map)) continue;
                    if (cell.GetFirstItem(map) != null) continue;

                    var dist = cell.DistanceToSquared(thing.Position);
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        bestCell = cell;
                    }
                }
            }

            if (bestCell.IsValid) return bestCell;

            // Fallback: adjacent free cell
            for (int i = 0; i < 8; i++)
            {
                var c = thing.Position + GenAdj.AdjacentCells[i];
                if (c.InBounds(map) && c.Standable(map) && c.GetFirstItem(map) == null)
                    return c;
            }

            return IntVec3.Invalid;
        }
    }
}
