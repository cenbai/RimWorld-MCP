using System;
using System.Reflection;
using System.Text;
using RimWorld;
using Verse;

namespace RimWorldMCP
{
    public static class JobSearch
    {
        private static string[] _allJobs;
        private static readonly object _lock = new object();

        private static void Init()
        {
            if (_allJobs != null) return;
            lock (_lock)
            {
                if (_allJobs != null) return;

                var fields = typeof(JobDefOf).GetFields(BindingFlags.Public | BindingFlags.Static);
                var list = new System.Collections.Generic.List<string>();
                foreach (var f in fields)
                {
                    if (f.FieldType == typeof(JobDef))
                        list.Add(f.Name);
                }
                list.Sort();
                _allJobs = list.ToArray();
            }
        }

        public static string ListJobs(string query)
        {
            Init();

            var sb = new StringBuilder();
            sb.Append("{\"total\":");
            sb.Append(_allJobs.Length);
            sb.Append(",\"jobs\":[");

            var first = true;
            var q = query != null ? query.ToLower() : "";

            foreach (var job in _allJobs)
            {
                if (q.Length > 0 && job.ToLower().IndexOf(q) < 0) continue;

                if (!first) sb.Append(",");
                first = false;

                sb.Append("\"");
                sb.Append(job);
                sb.Append("\"");
            }

            sb.Append("]}");
            return sb.ToString();
        }
    }
}
