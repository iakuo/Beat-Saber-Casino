using System;
using System.Collections;
using System.Reflection;
using CountersPlus.ConfigModels;
using CountersPlus.Custom;

namespace BeatGamesCasino
{
    /// <summary>
    /// Until Counters+ has read a counter back from its own file, it edits a plain copy of the defaults that never tells anyone it changed. Picking another layer then
    /// looks as if nothing happened. These defaults pass every change on, so the counter moves and saves from the first time on.
    /// Only touched when Counters+ is installed, or its types would be missing.
    /// </summary>
    static class CounterLayers
    {
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        static readonly Type plus = typeof(CustomConfigModel).Assembly.GetType("CountersPlus.Plugin");
        static void Changed() { var main = plus?.GetProperty("MainConfig", Any)?.GetValue(null); if (main != null) main.GetType().GetMethod("Changed", Any)?.Invoke(main, null); }
        public static void Fix()
        {
            var all = plus?.GetProperty("LoadedCustomCounters", Any)?.GetValue(null) as IEnumerable; if (all == null) return;
            foreach (var k in all) { var t = k.GetType(); if (t.GetField("CounterType", Any)?.GetValue(k) as Type != typeof(NotesCounter)) continue; var f = t.GetField("ConfigDefaults", Any); f.SetValue(k, new Live(f.GetValue(k) as CustomConfigModel)); }
        }
        class Live : CustomConfigModel
        {
            readonly bool ready; public Live(CustomConfigModel o) { if (o != null) { Enabled = o.Enabled; Position = o.Position; Distance = o.Distance; CanvasID = o.CanvasID; } ready = true; }
            void Tell() { if (ready) Changed(); }
            public override bool Enabled { get { return base.Enabled; } set { if (base.Enabled == value) return; base.Enabled = value; Tell(); } }
            public override CounterPositions Position { get { return base.Position; } set { if (base.Position == value) return; base.Position = value; Tell(); } }
            public override int Distance { get { return base.Distance; } set { if (base.Distance == value) return; base.Distance = value; Tell(); } }
            public override int CanvasID { get { return base.CanvasID; } set { if (base.CanvasID == value) return; base.CanvasID = value; Tell(); } }
        }
    }
}
