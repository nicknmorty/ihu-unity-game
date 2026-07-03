using IHU.Core;
using IHU.Data;
using UnityEngine;
using UnityEngine.UI;

namespace IHU.UI
{
    // The investigation hub: HUD (day/actions/turn), location tabs, hotspots,
    // suspects present, and the bottom bar (board / journal / review & accuse).
    public class HubView : ViewBase
    {
        public HubView(Transform parent, UIManager ui, GameController gc)
            : base(parent, ui, gc, "Hub", UIFactory.Bg) { }

        public void RefreshIfVisible()
        {
            if (Visible) Rebuild();
        }

        protected override void Rebuild()
        {
            ClearRoot();
            var st = Gc.State;
            var loc = GameLogic.FindLocation(Gc.Case, st.currentLocation);
            if (loc == null && Gc.Case.locations != null && Gc.Case.locations.Length > 0)
                loc = Gc.Case.locations[0];

            BuildTopBar(st);
            BuildLocationColumn(loc);
            BuildHotspotColumn(loc, st);
            BuildSuspectColumn(loc, st);
            BuildBottomBar(st);
        }

        void BuildTopBar(GameState st)
        {
            var bar = UIFactory.Panel(Root.transform, "TopBar", UIFactory.PanelDark);
            UIFactory.Place(bar, new Vector2(0, 0.92f), new Vector2(1, 1), Vector2.zero, Vector2.zero);

            var title = UIFactory.Label(bar.transform, "Case", Gc.Case.title, 36, UIFactory.Accent,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Stretch(title.gameObject, 40, 1400, 0, 0);

            string pips = "";
            for (int i = 0; i < Gc.Case.actionsPerDay; i++)
                pips += i < st.actionsLeft ? "◉ " : "○ ";
            var mid = UIFactory.Label(bar.transform, "Day",
                "DAY " + st.day + " / " + Gc.Case.days + "    ACTIONS " + pips, 34, UIFactory.TextMain,
                TextAnchor.MiddleCenter);
            UIFactory.Place(mid.gameObject, new Vector2(0.34f, 0), new Vector2(0.72f, 1), Vector2.zero, Vector2.zero);

            string det = GameLogic.DetectiveName(Gc.Case, st.activeDetective);
            var turn = UIFactory.Label(bar.transform, "Turn",
                st.actionsLeft > 0 ? ("▶ " + det.ToUpper() + "'S CALL") : "NO ACTIONS LEFT",
                34, st.actionsLeft > 0 ? UIFactory.AccentAlt : UIFactory.Danger,
                TextAnchor.MiddleRight, FontStyle.Bold);
            UIFactory.Place(turn.gameObject, new Vector2(0.72f, 0), new Vector2(0.985f, 1), Vector2.zero, Vector2.zero);
        }

        void BuildLocationColumn(LocationDef current)
        {
            var col = UIFactory.Panel(Root.transform, "Locations", UIFactory.PanelDark);
            UIFactory.Place(col, new Vector2(0.015f, 0.1f), new Vector2(0.24f, 0.905f), Vector2.zero, Vector2.zero);

            var head = UIFactory.Label(col.transform, "Head", "LOCATIONS  <size=24><color=#9AA3B8>(travel is free)</color></size>",
                32, UIFactory.TextDim, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(head.gameObject, new Vector2(0, 0.93f), new Vector2(1, 1), Vector2.zero, Vector2.zero);

            float top = 0.92f;
            foreach (var l in Gc.Case.locations)
            {
                var lc = l;
                bool here = current != null && current.id == l.id;
                var b = UIFactory.TextButton(col.transform, "Loc_" + l.id,
                    (here ? "◈ " : "") + l.name, 30,
                    here ? UIFactory.Hex(l.color) : UIFactory.PanelMid,
                    UIFactory.TextMain,
                    delegate { Gc.Dispatch(GameAction.Make(ActionType.GoToLocation, lc.id)); Rebuild(); });
                UIFactory.Place(b.gameObject, new Vector2(0.04f, top - 0.1f), new Vector2(0.96f, top), Vector2.zero, Vector2.zero);
                top -= 0.115f;
            }

            if (current != null)
            {
                ScrollRect sr;
                var blurb = UIFactory.ScrollView(col.transform, "Blurb", out sr);
                UIFactory.Place(sr.gameObject, new Vector2(0.04f, 0.02f), new Vector2(0.96f, top), Vector2.zero, Vector2.zero);
                UIFactory.Paragraph(blurb, current.blurb.Replace("\\n", "\n"), 26, UIFactory.TextDim);
            }
        }

        void BuildHotspotColumn(LocationDef loc, GameState st)
        {
            var col = UIFactory.Panel(Root.transform, "Hotspots", UIFactory.PanelDark);
            UIFactory.Place(col, new Vector2(0.25f, 0.1f), new Vector2(0.63f, 0.905f), Vector2.zero, Vector2.zero);

            var head = UIFactory.Label(col.transform, "Head",
                "INVESTIGATE  <size=24><color=#9AA3B8>(first look costs 1 action • revisits free)</color></size>",
                32, UIFactory.TextDim, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(head.gameObject, new Vector2(0, 0.93f), new Vector2(1, 1), Vector2.zero, Vector2.zero);

            ScrollRect sr;
            var content = UIFactory.ScrollView(col.transform, "List", out sr);
            UIFactory.Place(sr.gameObject, new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.92f), Vector2.zero, Vector2.zero);

            if (loc == null || loc.hotspots == null) return;
            foreach (var h in loc.hotspots)
            {
                if (!GameLogic.EvalCond(st, h.cond)) continue;
                var hc = h;
                var lc = loc;
                string key = loc.id + "/" + h.id;
                bool seen = st.hotspotsExamined.Contains(key);
                string label = "<b>" + h.name + "</b>" +
                    (seen ? "  <color=#5DBB8D>✓ examined — revisit free</color>" : "  <color=#E8B54D>◉ 1 action</color>") +
                    "\n<size=26><color=#9AA3B8>" + h.shortDesc + "</color></size>";
                UIFactory.ListButton(content, label, 30,
                    seen ? UIFactory.PanelMid : UIFactory.PanelLight, UIFactory.TextMain, 128,
                    delegate { OnHotspot(lc, hc); });
            }
        }

        void OnHotspot(LocationDef loc, HotspotDef h)
        {
            string key = loc.id + "/" + h.id;
            bool seen = Gc.State.hotspotsExamined.Contains(key);
            if (!seen)
            {
                Gc.Dispatch(GameAction.Make(ActionType.ExamineHotspot, loc.id, h.id));
                seen = Gc.State.hotspotsExamined.Contains(key); // refused if still false
            }
            if (seen) Ui.OpenHotspot(loc.id, h.id);
            Rebuild();
        }

        void BuildSuspectColumn(LocationDef loc, GameState st)
        {
            var col = UIFactory.Panel(Root.transform, "Suspects", UIFactory.PanelDark);
            UIFactory.Place(col, new Vector2(0.64f, 0.1f), new Vector2(0.985f, 0.905f), Vector2.zero, Vector2.zero);

            var head = UIFactory.Label(col.transform, "Head",
                "PEOPLE HERE  <size=24><color=#9AA3B8>(interrogation costs 1 action)</color></size>",
                32, UIFactory.TextDim, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(head.gameObject, new Vector2(0, 0.93f), new Vector2(1, 1), Vector2.zero, Vector2.zero);

            ScrollRect sr;
            var content = UIFactory.ScrollView(col.transform, "List", out sr);
            UIFactory.Place(sr.gameObject, new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.92f), Vector2.zero, Vector2.zero);

            if (loc == null || loc.suspectsPresent == null) return;
            foreach (var sid in loc.suspectsPresent)
            {
                var sus = GameLogic.FindSuspect(Gc.Case, sid);
                if (sus == null) continue;
                var sc = sus;
                var ss = st.GetSuspect(sid);
                string mood = ss != null ? ss.mood : "neutral";
                string label = "<b>" + sus.name + "</b>  <color=#9AA3B8>— " + sus.role + "</color>\n" +
                    "<size=26><color=#9AA3B8>mood: " + mood + " • trust: " + TrustStars(ss) +
                    "</color></size>\n<size=28><color=#E8B54D>▶ Question " + FirstName(sus.name) + " (1 action)</color></size>";
                UIFactory.ListButton(content, label, 30, UIFactory.Hex(sus.color) * 0.55f, UIFactory.TextMain, 160,
                    delegate { Gc.Dispatch(GameAction.Make(ActionType.StartInterrogation, sc.id)); });
            }
        }

        static string FirstName(string full)
        {
            if (string.IsNullOrEmpty(full)) return full;
            int sp = full.IndexOf(' ');
            return sp > 0 ? full.Substring(0, sp) : full;
        }

        static string TrustStars(SuspectState ss)
        {
            int t = ss != null ? Mathf.Clamp(Mathf.RoundToInt(ss.trust / 20f), 0, 5) : 0;
            string s = "";
            for (int i = 0; i < 5; i++) s += i < t ? "★" : "☆";
            return s;
        }

        void BuildBottomBar(GameState st)
        {
            var bar = UIFactory.Panel(Root.transform, "BottomBar", UIFactory.PanelDark);
            UIFactory.Place(bar, new Vector2(0, 0), new Vector2(1, 0.09f), Vector2.zero, Vector2.zero);

            var board = UIFactory.TextButton(bar.transform, "Board",
                "EVIDENCE BOARD (" + st.evidenceFound.Count + ")", 32,
                UIFactory.PanelMid, UIFactory.TextMain, delegate { Ui.OpenBoard(); });
            UIFactory.Place(board.gameObject, new Vector2(0.015f, 0.14f), new Vector2(0.3f, 0.86f), Vector2.zero, Vector2.zero);

            var journal = UIFactory.TextButton(bar.transform, "Journal", "JOURNAL", 32,
                UIFactory.PanelMid, UIFactory.TextMain, delegate { Ui.OpenJournal(); });
            UIFactory.Place(journal.gameObject, new Vector2(0.31f, 0.14f), new Vector2(0.5f, 0.86f), Vector2.zero, Vector2.zero);

            var review = UIFactory.TextButton(bar.transform, "Review",
                st.reviewCompleted ? "REVIEW & ACCUSE ▶" : "REVIEW THE CASE ▶  <size=24>(required before accusing)</size>", 32,
                UIFactory.Accent, UIFactory.Bg,
                delegate { Gc.Dispatch(GameAction.Make(st.reviewCompleted ? ActionType.CompleteReview : ActionType.StartReview)); });
            UIFactory.Place(review.gameObject, new Vector2(0.51f, 0.14f), new Vector2(0.85f, 0.86f), Vector2.zero, Vector2.zero);

            var pause = UIFactory.TextButton(bar.transform, "Pause", "ESC ≡", 32,
                UIFactory.PanelMid, UIFactory.TextDim, delegate { Ui.OpenPause(); });
            UIFactory.Place(pause.gameObject, new Vector2(0.86f, 0.14f), new Vector2(0.985f, 0.86f), Vector2.zero, Vector2.zero);
        }
    }
}
