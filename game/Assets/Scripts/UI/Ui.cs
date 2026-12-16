using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace HotMitts
{
    /// <summary>The whole interface: the display while playing, the quilt, the puzzles and the menus, stacked on one panel. The rest of the game only talks to this class.</summary>
    public class Ui : MonoBehaviour
    {
        public App App; public Valley V; public VisualElement Root; public Hud Hud; public QuiltScreen Quilt; public Menus Menus; public Table Table; public bool LessMotion; VisualElement blink; float blinkT, blinkLen; Action middle; PanelSettings panel;
        /// <summary>Something is open that needs the pointer; Coalby waits.</summary>
        public bool Busy => Quilt.Open || Table.Open || Menus.Open || Hud.Card;

        public void Build(App app) { App = app; Root = Kit.Root(gameObject); panel = GetComponent<UIDocument>().panelSettings; Hud = new Hud(this); Quilt = new QuiltScreen(this); Table = new Table(this); Menus = new Menus(this); Root.Add(Hud); Root.Add(Quilt); Root.Add(Table); Root.Add(Menus); blink = new VisualElement { pickingMode = PickingMode.Ignore }.Fill(); blink.style.backgroundColor = Kit.Cream; blink.style.opacity = 0; Root.Add(blink); Hud.Show(false); Quilt.Show(false); Table.Show(false); }
        /// <summary>1 is the normal size.</summary>
        public void Scale(float k) { if (panel) panel.referenceResolution = new Vector2Int(Mathf.RoundToInt(1600 / k), Mathf.RoundToInt(900 / k)); }
        /// <summary>A new valley has been built.</summary>
        public void Enter(Valley v) { V = v; Hud.Enter(v); Quilt.Enter(v); Table.Enter(v); Menus.Enter(v); }
        public void Wait(float part) => Menus.Wait(part);
        public void ShowTitle() { Hud.Show(false); Quilt.Close(); Menus.Title(); }
        public void ShowPlay() { Menus.Play(); Hud.Show(true); }

        // ---- what the game calls -----------------------------------------------------------------------
        public void Pop(string icon, int n) => Hud.Pop(icon, n);                           // something was picked up
        public void Say(string text, float seconds, bool now = false) => Hud.Say(text, seconds, now);   // one line near the bottom, when nothing else is being said. now: an answer that cannot wait
        public void Over(Vector3 at, string icon, int n) => Hud.Over(at, icon, n);         // "+92" over a place in the valley
        public bool Talks => Hud.Talks || Menus.Toasting;                                  // something is being said
        public void Banner(string title, string text) => Hud.Banner(title, text);          // big, at the top
        public void Prompt(string key, string text) => Hud.Prompt(key, text);              // null: nothing to do here
        public void Found(K id) => Hud.Found(id);                                          // a keepsake: a big card
        public void Bubble(Transform who, string text) => Hud.Bubble(who, text);           // speech above a head
        public void OpenQuilt() => Quilt.Unroll();
        public void OpenPuzzle(Neighbour n) => Table.Play(n);
        /// <summary>The screen goes white for a moment; something happens in the middle of it.</summary>
        public void Blink(float seconds, Action middle) { if (blinkT > 0) this.middle?.Invoke(); blinkT = blinkLen = seconds; this.middle = middle; }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f); if (blinkT > 0) { blinkT -= dt; float k = 1 - blinkT / blinkLen; blink.style.opacity = Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * 1.6f); if (k > .5f && middle != null) { var m = middle; middle = null; m(); } } else if (blink.style.opacity != 0) blink.style.opacity = 0;
            if (V && V.Ready) { V.Hero.Busy = V.Hero.Riding || Busy; if (Hud.Shown()) Hud.Tick(dt); if (Quilt.Open) Quilt.Tick(dt); if (Table.Open) Table.Tick(dt); } Menus.Tick(dt);
        }
    }
}
