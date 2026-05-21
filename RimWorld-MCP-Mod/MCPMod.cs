using System;
using Verse;

namespace RimWorldMCP
{
    public class MCPMod : Mod
    {
        public static MCPMod Instance;
        public MCPController Controller;

        public MCPMod(ModContentPack content) : base(content)
        {
            Instance = this;

            var go = new UnityEngine.GameObject("RimWorldMCP");
            go.AddComponent<MCPTickBehavior>();
            UnityEngine.Object.DontDestroyOnLoad(go);

            Controller = new MCPController();
            Controller.Start();
        }

        public override void DoSettingsWindowContents(UnityEngine.Rect inRect)
        {
            base.DoSettingsWindowContents(inRect);
        }

        public override string SettingsCategory()
        {
            return "RimWorld MCP";
        }
    }
}
