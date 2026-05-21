using System;
using System.Collections.Concurrent;
using UnityEngine;
using Verse;

namespace RimWorldMCP
{
    public class MCPTickBehavior : MonoBehaviour
    {
        private static ConcurrentQueue<Action> _queue = new ConcurrentQueue<Action>();

        public static void Enqueue(Action action)
        {
            _queue.Enqueue(action);
        }

        public void Update()
        {
            Action action;
            if (_queue.TryDequeue(out action))
            {
                try { action(); }
                catch (Exception ex) { Log.Error("[RimWorldMCP] Tick error: " + ex.Message); }
            }
        }
    }
}
