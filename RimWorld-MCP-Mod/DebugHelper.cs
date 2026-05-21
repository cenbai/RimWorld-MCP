using System;
using Verse;

namespace RimWorldMCP
{
    public static class DebugHelper
    {
        public static string LoadSave(string body)
        {
            try
            {
                var map = Find.CurrentMap;
                if (map != null)
                {
                    int count = 0;
                    foreach (var p in map.mapPawns.AllPawnsSpawned) { count++; }
                    return string.Format("{{\"status\":\"already_loaded\",\"pwn_count\":{0}}}", count);
                }

                var saveName = "Agent";
                if (!string.IsNullOrEmpty(body))
                {
                    var clean = body.Trim().Trim('"').Trim('\'');
                    if (clean.Length > 0) saveName = clean;
                }

                MCPTickBehavior.Enqueue(delegate
                {
                    try
                    {
                        SavedGameLoaderNow.LoadGameFromSaveFileNow(saveName);
                    }
                    catch (Exception ex)
                    {
                        Log.Error(string.Format("[RimWorldMCP] LoadSave error: {0}", ex));
                    }
                });

                return string.Format("{{\"status\":\"queued\",\"save\":\"{0}\"}}", saveName);
            }
            catch (Exception ex)
            {
                return string.Format("{{\"error\":\"{0}\"}}", ex.Message);
            }
        }

        public static string RestartServer()
        {
            try
            {
                var ctrl = MCPMod.Instance.Controller;
                if (ctrl != null)
                {
                    ctrl.Stop();
                    ctrl.Start();
                    return "{\"status\":\"restarted\"}";
                }
                return "{\"error\":\"no_controller\"}";
            }
            catch (Exception ex)
            {
                return string.Format("{{\"error\":\"{0}\"}}", ex.Message);
            }
        }
    }
}
