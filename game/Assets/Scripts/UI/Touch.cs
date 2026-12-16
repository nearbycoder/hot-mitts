using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace HotMitts
{
    /// <summary>
    /// Playing with fingers: a stick that appears where the left thumb lands, big patches to press under the right thumb, and the rest of the right side to look around.
    /// It reads the touch screen itself, finger by finger, and writes what they want into Controls. Profile.leftHanded swaps the sides.
    /// </summary>
    public class Thumbs : VisualElement
    {
        enum Role { None, Stick, Look, Pad }
        struct Finger { public int Id; public bool Down, Dragging; public Role Role; public int Pad; public Vector2 Start, Last; }
        class Pad { public Act Act; public bool Punch, Pill, On; public RoundPatch Patch; public VisualElement Box; public Vector2 At; public float R; public float Open; public Func<Valley, bool> Own; public Func<Valley, (float, float)> Wait; }

        const float Reach = 88, Degrees = .19f; readonly Ui ui; readonly Finger[] fingers = new Finger[10]; readonly Pad[] pads; readonly Pad use, punch, jump, quilt; readonly VisualElement stick = Kit.Box(), knob, runs; readonly Cloth pill; readonly Fat doing = new Fat(27, Color.white); float W, H; Vector4 edge; bool lefty, wrote; Vector2 rest, root, push; float stickOpen; string told;

        public Thumbs(Ui ui)
        {
            this.ui = ui; pickingMode = PickingMode.Ignore; this.Fill(); var ring = new Drawing((p, r) => { p.fillColor = Trim.Alpha(Kit.Ink, .34f); Trim.Disc(p, r.center, r.width / 2); p.strokeColor = Trim.Alpha(Kit.Cream, .8f); p.lineWidth = 3; p.lineCap = LineCap.Round; p.SetDashPattern(11, 9.6f); Trim.Ring(p, r.center, r.width / 2 - 9); }).Fill();
            runs = new Drawing((p, r) => { p.strokeColor = Kit.Orange; p.lineWidth = 8; Trim.Ring(p, r.center, r.width / 2 + 2); }).Fill(); knob = new RoundPatch(92, Kit.Red, "u_hand", .56f); stick.Size(Reach * 2, Reach * 2).At(-Reach, -Reach); stick.With(ring, runs, knob.At(Reach - 46, Reach - 46)); stick.usageHints = UsageHints.DynamicTransform; Add(stick);
            Pad Round(Act act, float d, Color c, string icon, Func<Valley, bool> own, Func<Valley, (float, float)> wait = null, float picture = .64f) { var patch = new RoundPatch(d, c, icon, picture); var b = Kit.Box().With(patch).At(0, 0).Size(d, d); b.usageHints = UsageHints.DynamicTransform; Add(b); return new Pad { Act = act, Patch = patch, Box = b, R = d / 2, Own = own, Wait = wait }; }
            pill = new Cloth(Kit.Mint, 30, 6, null, 8); pill.Pad(26, 0); pill.style.height = 88; pill.style.flexDirection = FlexDirection.Row; pill.style.alignItems = Align.Center; pill.With(Kit.Icon("u_use", 54).Gap(-6, 0, 12), doing); pill.style.position = Position.Absolute; pill.usageHints = UsageHints.DynamicTransform; Add(pill); use = new Pad { Act = Act.Use, Pill = true, Box = pill, R = 44 };
            punch = Round(Act.Count, 168, Kit.Red, "u_punch", _ => true, null, .70f); punch.Punch = true; jump = Round(Act.Jump, 116, Kit.Teal, "u_jump", _ => true); quilt = Round(Act.Quilt, 88, Kit.Plum, "quilt", v => v.G.S.tally.seeds > 0 || v.G.S.size > 1 || v.G.S.seeds > 0, null, .80f);
            pads = new[] { use, punch, jump, Round(Act.Fire, 96, Kit.Orange, "u_fire", v => v.G.Has(P.Backdraft), v => (v.Hero.FireLeft / v.G.BackdraftWait, v.Hero.FireLeft)), Round(Act.Flash, 96, Kit.Sky, "u_boil", v => v.G.Has(P.FlashBoil), v => (v.Hero.FlashLeft / v.G.FlashWait, v.Hero.FlashLeft)), Round(Act.Toot, 96, Kit.Honey, "u_toot", _ => true, v => (v.Hero.TootLeft / 1.1f, 0)), quilt, Round(Act.Home, 76, Kit.Blue, "u_home", v => v.G.Has(K.SnowGlobe), v => (v.Hero.HomeLeft / Game.HomeWait, v.Hero.HomeLeft)), Round(Act.Pause, 76, More.Hex("5a5486"), "u_pause", _ => true, null, .56f) }; this.Show(false);
        }

        /// <summary>Puts the buttons where the thumbs are. edge: room to leave at the left, top, right and bottom.</summary>
        public void Lay(float W, float H, Vector4 edge, bool lefty)
        {
            this.W = W; this.H = H; this.edge = edge; this.lefty = lefty; float side = lefty ? edge.x : edge.z; var p = new Vector2(side + 136, H - edge.w - 138); void Put(Pad b, float angle, float far) => Set(b, p + new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), -Mathf.Sin(angle * Mathf.Deg2Rad)) * far);
            void Set(Pad b, Vector2 at) { b.At = new Vector2(lefty ? at.x : W - at.x, at.y); }
            Set(punch, p); Put(jump, -14, 168); Put(pads[3], 28, 158); Put(pads[4], 64, 158); Put(pads[5], 100, 158); rest = new Vector2(lefty ? W - edge.z - 168 : edge.x + 168, H - edge.w - 164); if (stickOpen <= 0) root = rest;
            pads[8].At = new Vector2(W - edge.z - 62, edge.y + 62); quilt.At = new Vector2(W - edge.z - 66, edge.y + 160); pads[7].At = new Vector2(W - edge.z - 66, edge.y + 258); float y = H - edge.w - 138 - 158 - 48 - 74; use.At = new Vector2(lefty ? edge.x + 40 : W - edge.z - (y - 44 < edge.y + 306 ? 124 : 40), y); // on a low screen it would lie on the house
            foreach (var b in pads) if (!b.Pill) b.Box.Move(b.At.x - b.R, b.At.y - b.R);
        }

        // ---- fingers -----------------------------------------------------------------------------------

        /// <summary>All fingers count as gone until they land again.</summary>
        public void Release()
        {
            var s = Touchscreen.current; for (int i = 0; i < fingers.Length; i++) { bool there = s != null && i < s.touches.Count; fingers[i] = new Finger { Id = there ? s.touches[i].touchId.ReadValue() : 0, Down = there && s.touches[i].press.isPressed }; } push = Vector2.zero; if (wrote) Write();
        }

        void Read()
        {
            var s = Touchscreen.current; if (s == null) return; var all = s.touches; float kx = W / Mathf.Max(1, Screen.width), ky = H / Mathf.Max(1, Screen.height);
            for (int i = 0; i < fingers.Length && i < all.Count; i++)
            {
                ref var f = ref fingers[i]; var t = all[i]; int id = t.touchId.ReadValue(); bool down = t.press.isPressed; if (f.Down && (!down || id != f.Id)) { f.Down = false; f.Role = Role.None; } if (!down && id == f.Id) continue; // a new number without a finger: a tap shorter than a frame
                var px = t.position.ReadValue(); var at = new Vector2(px.x * kx, H - px.y * ky); if (!f.Down) { f = new Finger { Id = id, Down = true, Start = at, Last = at }; Land(ref f, at); continue; } Drag(ref f, at); f.Last = at;
            }
        }
        void Land(ref Finger f, Vector2 at)
        {
            float best = 14; for (int i = 0; i < pads.Length; i++) { var b = pads[i]; if (!b.On) continue; float d; if (b.Pill) { var r = new Rect(b.Box.layout.position + new Vector2(b.Box.resolvedStyle.translate.x, b.Box.resolvedStyle.translate.y), b.Box.layout.size); d = (at - new Vector2(Mathf.Clamp(at.x, r.xMin, r.xMax), Mathf.Clamp(at.y, r.yMin, r.yMax))).magnitude; } else d = (at - b.At).magnitude - Mathf.Max(b.R, 44); if (d < best) { best = d; f.Role = Role.Pad; f.Pad = i; } }
            if (f.Role == Role.Pad) { if (pads[f.Pad].Patch != null) pads[f.Pad].Patch.Kick(3); return; } bool left = lefty ? at.x > W * .55f : at.x < W * .45f; if (left && at.y > H * .2f && !Has(Role.Stick)) { f.Role = Role.Stick; root = at; push = Vector2.zero; } else f.Role = Role.Look;
        }
        bool Has(Role r) { foreach (var f in fingers) if (f.Down && f.Role == r) return true; return false; }
        void Drag(ref Finger f, Vector2 at)
        {
            if (f.Role == Role.Stick) { var d = at - root; if (d.magnitude > Reach * 1.35f) root = at - d.normalized * Reach * 1.35f; push = (at - root) / Reach; return; }
            // a finger that slides off a button looks around as well, so that one thumb can punch and aim
            if (f.Role == Role.None) return; if (f.Role == Role.Pad && !f.Dragging) { if ((at - f.Start).magnitude < 16) return; f.Dragging = true; } var turn = at - f.Last; float quick = 1 + Mathf.Clamp01(turn.magnitude / 60) * .7f; Controls.TouchTurn += new Vector2(turn.x, -turn.y) * Degrees * quick;
        }
        void Write()
        {
            float m = push.magnitude; bool run = m > 1.05f; Controls.TouchMove = m < .14f ? Vector2.zero : new Vector2(push.x, -push.y) / m * (run ? 1 : Mathf.Clamp(m * 1.08f, .25f, .96f)); Controls.TouchRun = run; bool hit = false; for (int i = 0; i < pads.Length; i++) { var b = pads[i]; bool held = false; foreach (var f in fingers) if (f.Down && f.Role == Role.Pad && f.Pad == i) held = true; if (b.Patch != null) b.Patch.Held = held; else b.Box.style.opacity = held ? .8f : 1; if (b.Punch) hit = held; else Controls.TouchHeld[(int)b.Act] = held; }
            Controls.TouchPunch = hit; wrote = false; foreach (var f in fingers) wrote |= f.Down && f.Role != Role.None;
        }

        // ---- every frame -------------------------------------------------------------------------------

        /// <param name="asks">what Use would do now, or null</param>
        public void Tick(Valley v, string asks, int affordable, float dt, bool calm)
        {
            Read(); bool had = Has(Role.Stick); if (!had) push = Vector2.zero; bool any = wrote; foreach (var f in fingers) any |= f.Down && f.Role != Role.None; if (any) Write();
            stickOpen = Mathf.MoveTowards(stickOpen, had ? 1 : 0, dt * 6); if (!had && stickOpen <= 0) root = rest; stick.Move(root.x, root.y); stick.style.opacity = had ? 1 : .42f + .58f * stickOpen; var k = Vector2.ClampMagnitude(push, 1.1f) * Reach * .62f; knob.Move(k.x, k.y); runs.Fade(push.magnitude > 1.05f ? 1 : 0);
            foreach (var b in pads)
            {
                bool on = b.Pill ? asks != null : b.Own(v); if (on != b.On) { b.On = on; if (on && b.Patch != null) b.Patch.Kick(8); } b.Open = Mathf.MoveTowards(b.Open, on ? 1 : 0, dt * 6); b.Box.Fade(b.Open); if (b.Open <= 0) continue;
                if (b.Pill) { if (asks != null && asks != told) doing.Say(told = asks); float w = b.Box.resolvedStyle.width; if (w > 0) b.Box.Move(lefty ? b.At.x : b.At.x - w, b.At.y - 44); b.Box.Zoom(calm ? 1 : .7f + .3f * Ease.OutBack(b.Open, 2)); continue; }
                if (b.Wait != null) { var (part, seconds) = b.Wait(v); b.Patch.Wait(part, seconds); } if (b == quilt) b.Patch.Badge(affordable); b.Patch.Tick(dt, calm);
            }
        }
    }
}
