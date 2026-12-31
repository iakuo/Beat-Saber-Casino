using System;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>The sabers a player has installed. Filled in by the plugin; without it everyone holds a neon one.</summary>
    public interface ISaberRack
    {
        string Name { get; }
        /// <summary>Goes up whenever Make would give something else than before.</summary>
        int Stamp { get; }
        void Next(int d);
        /// <summary>A saber along +Z with the hand at its origin, or null for the neon one.</summary>
        GameObject Make(int hand, Transform parent);
    }

    public partial class Casino
    {
        // ---- saber mode: in Monke Land the hands become sabers, for everyone in it. Whoever pressed last decides, which a number that only goes up keeps track of
        public ISaberRack Rack; public bool Blades { get; private set; } int bladeTurn, bladeStamp = -1; readonly Transform[] saber = new Transform[2];
        const float Blade = .72f; /* from the hand to the point that pushes off */
        public string SaberName { get { return Rack != null ? Rack.Name : "Neon"; } } public void NextSaber(int d) { if (Rack != null) Rack.Next(d); if (Arena != null && Arena.ModeText != null) Arena.ModeText(); }
        Vector3 Reach(Transform hand) { return Blades && InArena ? hand.position + hand.forward * Blade : hand.position; }
        public void SetBlades(bool on) { if (!InArena || on == Blades) return; bladeTurn++; Switch(on); Share(Playground.Event, new[] { 3, bladeTurn, on ? 1 : 0 }); }
        void HearBlades(int turn, bool on) { if (turn <= bladeTurn || turn > 1000000) return; bladeTurn = turn; if (on != Blades) Switch(on); }
        void Switch(bool on)
        {
            Blades = on; monkeOn = false; tagBoard = 0; Sfx.Play(on ? "slice1" : "tap", Host.Head.position, .6f); Shout(on ? "SABER MODE\n<size=55%>Push off with your blades</size>" : "HANDS ARE BACK"); if (Arena.ModeText != null) Arena.ModeText();
        }
        void Unblade() { Blades = false; bladeTurn = 0; Unsheath(); }
        void Unsheath() { for (int i = 0; i < 2; i++) { if (saber[i] != null) Destroy(saber[i].gameObject); saber[i] = null; } }
        static MB NeonSaber(Color c) { return new MB().Saber(new Vector3(0, 0, -.11f), new Vector3(0, 0, Blade + .05f), c, .0115f); }
        void BladeTick()
        {
            if (Rack != null && Rack.Stamp != bladeStamp) { bladeStamp = Rack.Stamp; Unsheath(); } for (int i = 0; i < 2; i++)
            {
                var h = Host.Hand(i); bool on = Blades && h != null; if (saber[i] == null)
                {
                    if (!on) continue; saber[i] = Kit.Node(Hall, "monke saber").transform; GameObject own = null; if (Rack != null) try { own = Rack.Make(i, saber[i]); } catch (Exception e) { Host.Log("saber: " + e.Message); } if (own == null) NeonSaber(i == 0 ? Mat.Red : Mat.Blue).Go(saber[i], "saber");
                }
                if (saber[i].gameObject.activeSelf != on) saber[i].gameObject.SetActive(on); if (on) saber[i].SetPositionAndRotation(h.position, h.rotation);
            }
        }
    }
}
