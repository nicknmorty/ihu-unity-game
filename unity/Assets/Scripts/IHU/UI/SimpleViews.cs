using IHU.Core;
using UnityEngine;
using UnityEngine.UI;

namespace IHU.UI
{
    // ---- Main menu ---------------------------------------------------------
    public class MainMenuView : ViewBase
    {
        public MainMenuView(Transform parent, UIManager ui, GameController gc)
            : base(parent, ui, gc, "MainMenu", UIFactory.Bg) { }

        protected override void Rebuild()
        {
            ClearRoot();
            var title = UIFactory.Label(Root.transform, "Title",
                "INTERDIMENSIONAL HOMICIDE UNIT", 84, UIFactory.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(title.gameObject, new Vector2(0, 0.72f), new Vector2(1, 0.92f), Vector2.zero, Vector2.zero);

            var sub = UIFactory.Label(Root.transform, "Sub",
                Gc.Case.title + "\n<i>" + Gc.Case.tagline + "</i>", 40, UIFactory.TextMain, TextAnchor.MiddleCenter);
            UIFactory.Place(sub.gameObject, new Vector2(0, 0.58f), new Vector2(1, 0.72f), Vector2.zero, Vector2.zero);

            float y = 0.44f;
            var newBtn = UIFactory.TextButton(Root.transform, "New", "NEW CASE", 40,
                UIFactory.PanelMid, UIFactory.TextMain, delegate { Gc.Dispatch(GameAction.Make(ActionType.NewCase)); });
            UIFactory.Place(newBtn.gameObject, new Vector2(0.5f, y), new Vector2(0.5f, y),
                new Vector2(-320, -46), new Vector2(320, 46));

            y = 0.33f;
            bool hasSave = SaveSystem.HasSave();
            var contBtn = UIFactory.TextButton(Root.transform, "Continue",
                hasSave ? "CONTINUE INVESTIGATION" : "CONTINUE (no save found)", 40,
                hasSave ? UIFactory.PanelMid : UIFactory.PanelDark,
                hasSave ? UIFactory.TextMain : UIFactory.TextDim,
                delegate { if (SaveSystem.HasSave() && !Gc.LoadGame()) Ui.Toast("Save didn't load. Starting fresh is safest.", UIFactory.Danger); });
            contBtn.interactable = hasSave;
            UIFactory.Place(contBtn.gameObject, new Vector2(0.5f, y), new Vector2(0.5f, y),
                new Vector2(-320, -46), new Vector2(320, 46));

            y = 0.22f;
            var quitBtn = UIFactory.TextButton(Root.transform, "Quit", "QUIT", 40,
                UIFactory.PanelDark, UIFactory.TextDim, delegate { Application.Quit(); });
            UIFactory.Place(quitBtn.gameObject, new Vector2(0.5f, y), new Vector2(0.5f, y),
                new Vector2(-320, -46), new Vector2(320, 46));

            var foot = UIFactory.Label(Root.transform, "Foot",
                "Hot-seat for two detectives • mouse only • ESC pauses • no timers, ever",
                26, UIFactory.TextDim, TextAnchor.MiddleCenter);
            UIFactory.Place(foot.gameObject, new Vector2(0, 0.04f), new Vector2(1, 0.1f), Vector2.zero, Vector2.zero);
        }
    }

    // ---- Intro (cold open + cast) -------------------------------------------
    public class IntroView : ViewBase
    {
        int _beat;
        bool _castShown;

        public IntroView(Transform parent, UIManager ui, GameController gc)
            : base(parent, ui, gc, "Intro", UIFactory.Bg) { }

        protected override void Rebuild()
        {
            _beat = 0;
            _castShown = false;
            BuildBeat();
        }

        void BuildBeat()
        {
            ClearRoot();
            var beats = Gc.Case.intro;
            if (beats == null || beats.Length == 0) { ShowCast(); return; }

            if (_beat >= beats.Length) { ShowCast(); return; }
            var beat = beats[_beat];
            if (!string.IsNullOrEmpty(beat.audio)) Gc.Audio.PlayStinger(beat.audio);

            var title = UIFactory.Label(Root.transform, "Title", beat.title, 56, UIFactory.Accent,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Place(title.gameObject, new Vector2(0.12f, 0.86f), new Vector2(0.88f, 0.96f), Vector2.zero, Vector2.zero);

            ScrollRect sr;
            var body = UIFactory.ScrollView(Root.transform, "Body", out sr);
            UIFactory.Place(sr.gameObject, new Vector2(0.12f, 0.16f), new Vector2(0.88f, 0.85f), Vector2.zero, Vector2.zero);
            UIFactory.Paragraph(body, beat.text.Replace("\\n", "\n"), 34, UIFactory.TextMain);

            var next = UIFactory.TextButton(Root.transform, "Next",
                _beat == beats.Length - 1 ? "MEET THE CAST ▶" : "CONTINUE ▶", 36,
                UIFactory.PanelMid, UIFactory.TextMain, delegate { _beat++; BuildBeat(); });
            UIFactory.Place(next.gameObject, new Vector2(0.5f, 0.05f), new Vector2(0.5f, 0.05f),
                new Vector2(-280, -40), new Vector2(280, 40));

            var pager = UIFactory.Label(Root.transform, "Pager", (_beat + 1) + " / " + beats.Length,
                26, UIFactory.TextDim, TextAnchor.MiddleRight);
            UIFactory.Place(pager.gameObject, new Vector2(0.7f, 0.9f), new Vector2(0.88f, 0.96f), Vector2.zero, Vector2.zero);
        }

        void ShowCast()
        {
            if (_castShown) return;
            _castShown = true;
            ClearRoot();

            var title = UIFactory.Label(Root.transform, "Title", "PERSONS OF INTEREST", 56,
                UIFactory.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(title.gameObject, new Vector2(0, 0.88f), new Vector2(1, 0.97f), Vector2.zero, Vector2.zero);

            ScrollRect sr;
            var content = UIFactory.ScrollView(Root.transform, "Cast", out sr);
            UIFactory.Place(sr.gameObject, new Vector2(0.1f, 0.14f), new Vector2(0.9f, 0.86f), Vector2.zero, Vector2.zero);

            foreach (var s in Gc.Case.suspects)
            {
                var row = new GameObject("CastRow");
                row.transform.SetParent(content, false);
                var img = row.AddComponent<Image>();
                img.color = UIFactory.PanelDark;
                var le = row.AddComponent<LayoutElement>();
                le.minHeight = 240;
                le.preferredHeight = 240;

                var portrait = UIFactory.Portrait(row.transform, "P", UIFactory.Hex(s.color),
                    s.name.Substring(0, 1), 150);
                UIFactory.Place(portrait, new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                    new Vector2(30, -95), new Vector2(180, 95));

                var txt = UIFactory.Label(row.transform, "Bio",
                    "<b>" + s.name + "</b>  <color=#9AA3B8>— " + s.role + "</color>\n" + s.bio,
                    30, UIFactory.TextMain, TextAnchor.UpperLeft);
                UIFactory.Stretch(txt.gameObject, 220, 24, 20, 20);
            }

            var begin = UIFactory.TextButton(Root.transform, "Begin", "BEGIN DAY 1 ▶", 40,
                UIFactory.Accent, UIFactory.Bg,
                delegate { Gc.Dispatch(GameAction.Make(ActionType.FinishIntro)); });
            UIFactory.Place(begin.gameObject, new Vector2(0.5f, 0.06f), new Vector2(0.5f, 0.06f),
                new Vector2(-280, -44), new Vector2(280, 44));
        }
    }

    // ---- Day transition ------------------------------------------------------
    public class DayTransitionView : ViewBase
    {
        public DayTransitionView(Transform parent, UIManager ui, GameController gc)
            : base(parent, ui, gc, "DayTransition", UIFactory.Bg) { }

        protected override void Rebuild()
        {
            ClearRoot();
            int idx = Gc.State.day - 2; // day already advanced when this shows
            IHU.Data.StoryBeat beat = null;
            if (Gc.Case.dayTransitions != null && idx >= 0 && idx < Gc.Case.dayTransitions.Length)
                beat = Gc.Case.dayTransitions[idx];

            var title = UIFactory.Label(Root.transform, "Title",
                beat != null ? beat.title : ("DAY " + Gc.State.day), 60, UIFactory.Accent,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(title.gameObject, new Vector2(0, 0.84f), new Vector2(1, 0.95f), Vector2.zero, Vector2.zero);

            ScrollRect sr;
            var body = UIFactory.ScrollView(Root.transform, "Body", out sr);
            UIFactory.Place(sr.gameObject, new Vector2(0.14f, 0.16f), new Vector2(0.86f, 0.82f), Vector2.zero, Vector2.zero);
            UIFactory.Paragraph(body,
                beat != null ? beat.text.Replace("\\n", "\n") : "A new day at the scene of the crime.",
                34, UIFactory.TextMain);
            if (beat != null && !string.IsNullOrEmpty(beat.audio)) Gc.Audio.PlayStinger(beat.audio);

            var btn = UIFactory.TextButton(Root.transform, "Go", "START DAY " + Gc.State.day + " ▶", 38,
                UIFactory.Accent, UIFactory.Bg,
                delegate { Gc.Dispatch(GameAction.Make(ActionType.FinishDayTransition)); });
            UIFactory.Place(btn.gameObject, new Vector2(0.5f, 0.06f), new Vector2(0.5f, 0.06f),
                new Vector2(-280, -44), new Vector2(280, 44));
        }
    }

    // ---- Ending / epilogue ----------------------------------------------------
    public class EndingView : ViewBase
    {
        public EndingView(Transform parent, UIManager ui, GameController gc)
            : base(parent, ui, gc, "Ending", UIFactory.Bg) { }

        protected override void Rebuild()
        {
            ClearRoot();
            string outcome = Gc.State.outcome;
            var ep = GameLogic.FindEpilogue(Gc.Case, "epilogue-" + outcome);

            Color col = outcome == "win" ? UIFactory.AccentAlt : (outcome == "janus" ? UIFactory.Danger : UIFactory.Accent);
            var title = UIFactory.Label(Root.transform, "Title",
                ep != null ? ep.title : "CASE CLOSED?", 60, col, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(title.gameObject, new Vector2(0, 0.84f), new Vector2(1, 0.95f), Vector2.zero, Vector2.zero);

            ScrollRect sr;
            var body = UIFactory.ScrollView(Root.transform, "Body", out sr);
            UIFactory.Place(sr.gameObject, new Vector2(0.14f, 0.18f), new Vector2(0.86f, 0.82f), Vector2.zero, Vector2.zero);
            UIFactory.Paragraph(body, ep != null ? ep.text.Replace("\\n", "\n") : "(missing epilogue text)",
                34, UIFactory.TextMain);
            if (ep != null && !string.IsNullOrEmpty(ep.audio)) Gc.Audio.PlayStinger(ep.audio);

            if (outcome == "partial")
            {
                var retry = UIFactory.TextButton(Root.transform, "Retry", "TAKE THE DO-OVER ▶", 36,
                    UIFactory.Accent, UIFactory.Bg,
                    delegate { Gc.Dispatch(GameAction.Make(ActionType.ContinueAfterPartial)); });
                UIFactory.Place(retry.gameObject, new Vector2(0.5f, 0.1f), new Vector2(0.5f, 0.1f),
                    new Vector2(-300, -40), new Vector2(300, 40));

                var meter = UIFactory.Label(Root.transform, "Janus",
                    "JANUS meter: " + Gc.State.janusMeter, 28, UIFactory.Danger, TextAnchor.MiddleCenter);
                UIFactory.Place(meter.gameObject, new Vector2(0, 0.02f), new Vector2(1, 0.06f), Vector2.zero, Vector2.zero);
            }
            else
            {
                var menu = UIFactory.TextButton(Root.transform, "Menu", "RETURN TO MAIN MENU", 36,
                    UIFactory.PanelMid, UIFactory.TextMain,
                    delegate { SaveSystem.Delete(); Gc.ReturnToMenu(); });
                UIFactory.Place(menu.gameObject, new Vector2(0.5f, 0.1f), new Vector2(0.5f, 0.1f),
                    new Vector2(-300, -40), new Vector2(300, 40));
            }
        }
    }

    // ---- Pause overlay ---------------------------------------------------------
    public class PauseView : ViewBase
    {
        public PauseView(Transform parent, UIManager ui, GameController gc)
            : base(parent, ui, gc, "Pause", new Color(0, 0, 0, 0.82f)) { }

        public void Show() { SetVisible(true); }

        protected override void Rebuild()
        {
            ClearRoot();
            var title = UIFactory.Label(Root.transform, "Title", "PAUSED", 64, UIFactory.Accent,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(title.gameObject, new Vector2(0, 0.7f), new Vector2(1, 0.82f), Vector2.zero, Vector2.zero);

            bool canSave = Gc.State.phase == GamePhase.Hub;

            var resume = UIFactory.TextButton(Root.transform, "Resume", "RESUME", 38,
                UIFactory.PanelMid, UIFactory.TextMain, delegate { Hide(); });
            UIFactory.Place(resume.gameObject, new Vector2(0.5f, 0.56f), new Vector2(0.5f, 0.56f),
                new Vector2(-300, -42), new Vector2(300, 42));

            var save = UIFactory.TextButton(Root.transform, "Save",
                canSave ? "SAVE GAME" : "SAVE (only from the hub screen)", 38,
                canSave ? UIFactory.PanelMid : UIFactory.PanelDark,
                canSave ? UIFactory.TextMain : UIFactory.TextDim,
                delegate
                {
                    if (Gc.State.phase == GamePhase.Hub)
                    {
                        Gc.SaveGame();
                        Ui.Toast("Saved. One slot, zero judgment.", UIFactory.AccentAlt);
                        Hide();
                    }
                });
            save.interactable = canSave;
            UIFactory.Place(save.gameObject, new Vector2(0.5f, 0.45f), new Vector2(0.5f, 0.45f),
                new Vector2(-300, -42), new Vector2(300, 42));

            var quit = UIFactory.TextButton(Root.transform, "QuitMenu",
                canSave ? "SAVE + QUIT TO MENU" : "QUIT TO MENU (unsaved)", 38,
                UIFactory.PanelMid, UIFactory.TextMain,
                delegate
                {
                    if (Gc.State.phase == GamePhase.Hub) Gc.SaveGame();
                    Hide();
                    Gc.ReturnToMenu();
                });
            UIFactory.Place(quit.gameObject, new Vector2(0.5f, 0.34f), new Vector2(0.5f, 0.34f),
                new Vector2(-300, -42), new Vector2(300, 42));
        }
    }

    // ---- Journal overlay --------------------------------------------------------
    public class JournalView : ViewBase
    {
        public JournalView(Transform parent, UIManager ui, GameController gc)
            : base(parent, ui, gc, "Journal", new Color(0, 0, 0, 0.88f)) { }

        public void Open() { SetVisible(true); }

        protected override void Rebuild()
        {
            ClearRoot();
            var title = UIFactory.Label(Root.transform, "Title", "CASE JOURNAL — every choice, every consequence",
                44, UIFactory.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(title.gameObject, new Vector2(0, 0.9f), new Vector2(1, 0.97f), Vector2.zero, Vector2.zero);

            ScrollRect sr;
            var content = UIFactory.ScrollView(Root.transform, "Entries", out sr);
            UIFactory.Place(sr.gameObject, new Vector2(0.12f, 0.12f), new Vector2(0.88f, 0.88f), Vector2.zero, Vector2.zero);

            if (Gc.State.journal.Count == 0)
                UIFactory.Paragraph(content, "<i>Nothing yet. Go poke the universe.</i>", 32, UIFactory.TextDim);
            else
                foreach (var line in Gc.State.journal)
                    UIFactory.Paragraph(content, "• " + line, 30, UIFactory.TextMain);

            var close = UIFactory.TextButton(Root.transform, "Close", "CLOSE", 36,
                UIFactory.PanelMid, UIFactory.TextMain, delegate { Hide(); Ui.AfterOverlayClosed(); });
            UIFactory.Place(close.gameObject, new Vector2(0.5f, 0.05f), new Vector2(0.5f, 0.05f),
                new Vector2(-220, -38), new Vector2(220, 38));
        }
    }

    // ---- Hotspot examination overlay ---------------------------------------------
    public class HotspotView : ViewBase
    {
        string _locationId;
        string _hotspotId;

        public HotspotView(Transform parent, UIManager ui, GameController gc)
            : base(parent, ui, gc, "Hotspot", new Color(0, 0, 0, 0.9f)) { }

        public void Open(string locationId, string hotspotId)
        {
            _locationId = locationId;
            _hotspotId = hotspotId;
            SetVisible(true);
        }

        protected override void Rebuild()
        {
            ClearRoot();
            var loc = GameLogic.FindLocation(Gc.Case, _locationId);
            var hs = GameLogic.FindHotspot(loc, _hotspotId);
            if (hs == null) return;

            var title = UIFactory.Label(Root.transform, "Title",
                hs.name + "  <color=#9AA3B8><size=30>— " + (loc != null ? loc.name : "") + "</size></color>",
                50, UIFactory.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Place(title.gameObject, new Vector2(0.1f, 0.88f), new Vector2(0.9f, 0.96f), Vector2.zero, Vector2.zero);

            ScrollRect sr;
            var content = UIFactory.ScrollView(Root.transform, "Body", out sr);
            UIFactory.Place(sr.gameObject, new Vector2(0.1f, 0.14f), new Vector2(0.9f, 0.86f), Vector2.zero, Vector2.zero);

            UIFactory.Paragraph(content, hs.text.Replace("\\n", "\n"), 32, UIFactory.TextMain);

            if (!string.IsNullOrEmpty(hs.followUpText) && GameLogic.EvalCond(Gc.State, hs.followUpCond))
            {
                UIFactory.Paragraph(content, "<color=#E8B54D>◈ With what you now know:</color>", 30, UIFactory.Accent);
                UIFactory.Paragraph(content, hs.followUpText.Replace("\\n", "\n"), 32, UIFactory.TextMain);
            }

            var close = UIFactory.TextButton(Root.transform, "Close", "BACK ◀", 36,
                UIFactory.PanelMid, UIFactory.TextMain, delegate { Hide(); Ui.AfterOverlayClosed(); });
            UIFactory.Place(close.gameObject, new Vector2(0.5f, 0.05f), new Vector2(0.5f, 0.05f),
                new Vector2(-220, -38), new Vector2(220, 38));
        }
    }
}
