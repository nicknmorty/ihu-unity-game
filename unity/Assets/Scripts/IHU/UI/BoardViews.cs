using System.Collections.Generic;
using IHU.Core;
using IHU.Data;
using UnityEngine;
using UnityEngine.UI;

namespace IHU.UI
{
    // ---- Evidence board (overlay) -------------------------------------------
    // Normal mode: browse + link clues. Present mode (opened from dialogue):
    // clicking a card presents it to the current suspect.
    public class EvidenceBoardView : ViewBase
    {
        System.Action<string> _onPresent;   // non-null = present mode
        string _linkFirst;                  // first card selected for linking

        public EvidenceBoardView(Transform parent, UIManager ui, GameController gc)
            : base(parent, ui, gc, "EvidenceBoard", new Color(0.04f, 0.05f, 0.08f, 0.97f)) { }

        public void Open(System.Action<string> onPresent)
        {
            _onPresent = onPresent;
            _linkFirst = null;
            SetVisible(true);
        }

        protected override void Rebuild()
        {
            ClearRoot();
            bool presenting = _onPresent != null;

            var title = UIFactory.Label(Root.transform, "Title",
                presenting ? "PRESENT WHICH EVIDENCE?" : "EVIDENCE BOARD",
                48, presenting ? UIFactory.AccentAlt : UIFactory.Accent,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(title.gameObject, new Vector2(0, 0.92f), new Vector2(1, 0.99f), Vector2.zero, Vector2.zero);

            var hint = UIFactory.Label(Root.transform, "Hint",
                presenting
                    ? "Click a card to put it on the table. ESC to change your mind."
                    : (_linkFirst == null
                        ? "Click LINK on two cards to pin a connection. Links live at the bottom of the board."
                        : "Now pick the second card to complete the link."),
                28, UIFactory.TextDim, TextAnchor.MiddleCenter);
            UIFactory.Place(hint.gameObject, new Vector2(0, 0.875f), new Vector2(1, 0.92f), Vector2.zero, Vector2.zero);

            ScrollRect sr;
            var content = UIFactory.ScrollView(Root.transform, "Cards", out sr);
            UIFactory.Place(sr.gameObject, new Vector2(0.06f, 0.12f), new Vector2(0.94f, 0.87f), Vector2.zero, Vector2.zero);

            if (Gc.State.evidenceFound.Count == 0)
                UIFactory.Paragraph(content, "<i>The board is empty. Examine hotspots and lean on people.</i>",
                    32, UIFactory.TextDim);

            foreach (var eid in Gc.State.evidenceFound)
            {
                var def = GameLogic.FindEvidence(Gc.Case, eid);
                if (def == null) continue;
                BuildCard(content, def, presenting);
            }

            if (!presenting && Gc.State.evidenceLinks.Count > 0)
            {
                UIFactory.Paragraph(content, "<b><color=#E8B54D>PINNED LINKS</color></b>", 32, UIFactory.Accent);
                foreach (var link in Gc.State.evidenceLinks)
                    UIFactory.Paragraph(content, "📌 " + link.note, 30, UIFactory.AccentAlt);
            }

            var close = UIFactory.TextButton(Root.transform, "Close",
                presenting ? "NEVER MIND ◀" : "CLOSE BOARD ◀", 34,
                UIFactory.PanelMid, UIFactory.TextMain,
                delegate { Hide(); Ui.AfterOverlayClosed(); });
            UIFactory.Place(close.gameObject, new Vector2(0.5f, 0.05f), new Vector2(0.5f, 0.05f),
                new Vector2(-260, -40), new Vector2(260, 40));
        }

        void BuildCard(RectTransform content, EvidenceDef def, bool presenting)
        {
            var row = new GameObject("Card_" + def.id);
            row.transform.SetParent(content, false);
            var img = row.AddComponent<Image>();
            img.color = _linkFirst == def.id ? UIFactory.PanelLight : UIFactory.PanelDark;
            var le = row.AddComponent<LayoutElement>();
            le.minHeight = 170;
            le.preferredHeight = 170;

            var txt = UIFactory.Label(row.transform, "Text",
                "<b><color=#5DBB8D>" + def.name + "</color></b>  <size=24><color=#9AA3B8>found: " +
                def.source + "</color></size>\n<size=28>" + def.detail + "</size>",
                30, UIFactory.TextMain, TextAnchor.UpperLeft);
            UIFactory.Stretch(txt.gameObject, 24, presenting ? 24 : 220, 16, 16);

            if (presenting)
            {
                var b = row.AddComponent<Button>();
                var captured = def.id;
                b.onClick.AddListener(delegate
                {
                    var cb = _onPresent;
                    Hide();
                    Ui.AfterOverlayClosed();
                    if (cb != null) cb(captured);
                });
            }
            else
            {
                var captured = def.id;
                var linkBtn = UIFactory.TextButton(row.transform, "Link",
                    _linkFirst == null ? "LINK" : (_linkFirst == captured ? "CANCEL" : "LINK TO"), 26,
                    UIFactory.PanelMid, UIFactory.Accent,
                    delegate
                    {
                        if (_linkFirst == null) _linkFirst = captured;
                        else if (_linkFirst == captured) _linkFirst = null;
                        else
                        {
                            Gc.Dispatch(GameAction.Make(ActionType.LinkEvidence, _linkFirst, captured));
                            _linkFirst = null;
                        }
                        Rebuild();
                    });
                UIFactory.Place(linkBtn.gameObject, new Vector2(1, 0.5f), new Vector2(1, 0.5f),
                    new Vector2(-200, -34), new Vector2(-20, 34));
            }
        }
    }

    // ---- Review gate (phase view) ---------------------------------------------
    // Mandatory before accusation: walks the board step by step, flags what's
    // found vs missing, then unlocks the accusation.
    public class ReviewView : ViewBase
    {
        int _step;

        public ReviewView(Transform parent, UIManager ui, GameController gc)
            : base(parent, ui, gc, "Review", UIFactory.Bg) { }

        public override void SetVisible(bool visible)
        {
            if (visible && !Visible) _step = 0;
            base.SetVisible(visible);
        }

        protected override void Rebuild()
        {
            ClearRoot();
            var acc = Gc.Case.accusation;
            var steps = acc != null ? acc.reviewScript : null;
            int total = steps != null ? steps.Length : 0;

            var title = UIFactory.Label(Root.transform, "Title",
                "CASE REVIEW  <size=30><color=#9AA3B8>— confidence must be earned</color></size>",
                52, UIFactory.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(title.gameObject, new Vector2(0, 0.9f), new Vector2(1, 0.98f), Vector2.zero, Vector2.zero);

            ScrollRect sr;
            var content = UIFactory.ScrollView(Root.transform, "Body", out sr);
            UIFactory.Place(sr.gameObject, new Vector2(0.12f, 0.16f), new Vector2(0.88f, 0.88f), Vector2.zero, Vector2.zero);

            if (_step < total)
            {
                var step = steps[_step];
                // Never spoil evidence the player has not found: redact the
                // step body (and title) when its evidence is undiscovered.
                bool haveStepEvidence = string.IsNullOrEmpty(step.evidenceId) ||
                    Gc.State.HasEvidence(step.evidenceId);
                string stepTitle = haveStepEvidence ? step.title : "UNDISCOVERED EVIDENCE";
                UIFactory.Paragraph(content, "<b>" + (_step + 1) + " / " + total + " — " + stepTitle + "</b>",
                    36, UIFactory.Accent);
                if (haveStepEvidence)
                    UIFactory.Paragraph(content, step.text.Replace("\\n", "\n"), 32, UIFactory.TextMain);
                else
                    UIFactory.Paragraph(content,
                        "<i>The Bureau’s notes on this thread are sealed. Whatever it was, you never put it on the board — something is still out there.</i>",
                        32, UIFactory.TextDim);

                if (!string.IsNullOrEmpty(step.evidenceId))
                {
                    var def = GameLogic.FindEvidence(Gc.Case, step.evidenceId);
                    string name = def != null ? def.name : step.evidenceId;
                    UIFactory.Paragraph(content,
                        haveStepEvidence ? "<color=#5DBB8D>✓ ON THE BOARD: " + name + "</color>"
                             : "<color=#C24B4B>✗ NOT ON YOUR BOARD: something like this is still out there.</color>",
                        32, haveStepEvidence ? UIFactory.AccentAlt : UIFactory.Danger);
                }

                var next = UIFactory.TextButton(Root.transform, "Next",
                    _step == total - 1 ? "FINISH THE WALK ▶" : "NEXT ▶", 36,
                    UIFactory.PanelMid, UIFactory.TextMain, delegate { _step++; Rebuild(); });
                UIFactory.Place(next.gameObject, new Vector2(0.62f, 0.05f), new Vector2(0.62f, 0.05f),
                    new Vector2(-240, -40), new Vector2(240, 40));
            }
            else
            {
                UIFactory.Paragraph(content, "<b>THE BOARD, IN FULL</b>", 36, UIFactory.Accent);
                if (acc != null && !string.IsNullOrEmpty(acc.reviewClosing))
                    UIFactory.Paragraph(content, acc.reviewClosing.Replace("\\n", "\n"), 32, UIFactory.TextMain);

                UIFactory.Paragraph(content, "Evidence collected: " + Gc.State.evidenceFound.Count +
                    "   •   Links pinned: " + Gc.State.evidenceLinks.Count +
                    "   •   JANUS meter: " + Gc.State.janusMeter, 30, UIFactory.TextDim);

                var go = UIFactory.TextButton(Root.transform, "Accuse",
                    "WE'RE READY. UNLOCK THE ACCUSATION ▶", 34,
                    UIFactory.Accent, UIFactory.Bg,
                    delegate { Gc.Dispatch(GameAction.Make(ActionType.CompleteReview)); });
                UIFactory.Place(go.gameObject, new Vector2(0.62f, 0.05f), new Vector2(0.62f, 0.05f),
                    new Vector2(-360, -40), new Vector2(360, 40));
            }

            var back = UIFactory.TextButton(Root.transform, "Back",
                "◀ BACK TO THE CASE", 32, UIFactory.PanelDark, UIFactory.TextDim,
                delegate { Gc.Dispatch(GameAction.Make(ActionType.FinishDayTransition)); }); // returns to hub
            UIFactory.Place(back.gameObject, new Vector2(0.2f, 0.05f), new Vector2(0.2f, 0.05f),
                new Vector2(-240, -40), new Vector2(240, 40));

            var boardBtn = UIFactory.TextButton(Root.transform, "Board", "EVIDENCE BOARD", 32,
                UIFactory.PanelDark, UIFactory.TextMain, delegate { Ui.OpenBoard(); });
            UIFactory.Place(boardBtn.gameObject, new Vector2(0.88f, 0.05f), new Vector2(0.88f, 0.05f),
                new Vector2(-180, -40), new Vector2(180, 40));
        }
    }

    // ---- Accusation (phase view) -------------------------------------------------
    public class AccusationView : ViewBase
    {
        string _culprit;
        string _method;
        readonly List<string> _support = new List<string>();
        bool _confident;

        public AccusationView(Transform parent, UIManager ui, GameController gc)
            : base(parent, ui, gc, "Accusation", UIFactory.Bg) { }

        public override void SetVisible(bool visible)
        {
            if (visible && !Visible)
            {
                _culprit = null;
                _method = null;
                _support.Clear();
                _confident = false;
            }
            base.SetVisible(visible);
        }

        protected override void Rebuild()
        {
            ClearRoot();

            var title = UIFactory.Label(Root.transform, "Title", "THE ACCUSATION",
                56, UIFactory.Danger, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(title.gameObject, new Vector2(0, 0.92f), new Vector2(1, 0.99f), Vector2.zero, Vector2.zero);

            // Column 1: culprit.
            var c1 = UIFactory.Panel(Root.transform, "Culprits", UIFactory.PanelDark);
            UIFactory.Place(c1, new Vector2(0.02f, 0.14f), new Vector2(0.33f, 0.9f), Vector2.zero, Vector2.zero);
            var h1 = UIFactory.Label(c1.transform, "H", "WHO DID IT?", 32, UIFactory.Accent,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(h1.gameObject, new Vector2(0, 0.93f), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            ScrollRect sr1;
            var l1 = UIFactory.ScrollView(c1.transform, "L", out sr1);
            UIFactory.Place(sr1.gameObject, new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.92f), Vector2.zero, Vector2.zero);
            foreach (var s in Gc.Case.suspects)
            {
                if (!s.accusable) continue;
                var sid = s.id;
                bool sel = _culprit == sid;
                UIFactory.ListButton(l1, (sel ? "◉ " : "○ ") + s.name + "\n<size=24><color=#9AA3B8>" + s.role + "</color></size>",
                    30, sel ? UIFactory.Hex(s.color) * 0.7f : UIFactory.PanelMid, UIFactory.TextMain, 110,
                    delegate { _culprit = sid; Rebuild(); });
            }

            // Column 2: method.
            var c2 = UIFactory.Panel(Root.transform, "Methods", UIFactory.PanelDark);
            UIFactory.Place(c2, new Vector2(0.345f, 0.14f), new Vector2(0.655f, 0.9f), Vector2.zero, Vector2.zero);
            var h2 = UIFactory.Label(c2.transform, "H", "HOW WAS IT DONE?", 32, UIFactory.Accent,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(h2.gameObject, new Vector2(0, 0.93f), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            ScrollRect sr2;
            var l2 = UIFactory.ScrollView(c2.transform, "L", out sr2);
            UIFactory.Place(sr2.gameObject, new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.92f), Vector2.zero, Vector2.zero);
            if (Gc.Case.accusation != null && Gc.Case.accusation.methods != null)
            {
                foreach (var m in Gc.Case.accusation.methods)
                {
                    var mid = m.id;
                    bool sel = _method == mid;
                    UIFactory.ListButton(l2, (sel ? "◉ " : "○ ") + m.text, 28,
                        sel ? UIFactory.PanelLight : UIFactory.PanelMid, UIFactory.TextMain, 120,
                        delegate { _method = mid; Rebuild(); });
                }
            }

            // Column 3: supporting evidence (up to 3) + confidence.
            var c3 = UIFactory.Panel(Root.transform, "Support", UIFactory.PanelDark);
            UIFactory.Place(c3, new Vector2(0.67f, 0.14f), new Vector2(0.98f, 0.9f), Vector2.zero, Vector2.zero);
            var h3 = UIFactory.Label(c3.transform, "H", "YOUR PROOF (pick up to 3)", 32, UIFactory.Accent,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(h3.gameObject, new Vector2(0, 0.93f), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            ScrollRect sr3;
            var l3 = UIFactory.ScrollView(c3.transform, "L", out sr3);
            UIFactory.Place(sr3.gameObject, new Vector2(0.02f, 0.18f), new Vector2(0.98f, 0.92f), Vector2.zero, Vector2.zero);
            foreach (var eid in Gc.State.evidenceFound)
            {
                var def = GameLogic.FindEvidence(Gc.Case, eid);
                if (def == null) continue;
                var captured = eid;
                bool sel = _support.Contains(eid);
                UIFactory.ListButton(l3, (sel ? "☑ " : "☐ ") + def.name, 28,
                    sel ? UIFactory.PanelLight : UIFactory.PanelMid, UIFactory.TextMain, 84,
                    delegate
                    {
                        if (_support.Contains(captured)) _support.Remove(captured);
                        else if (_support.Count < 3) _support.Add(captured);
                        Rebuild();
                    });
            }

            var conf = UIFactory.TextButton(c3.transform, "Conf",
                _confident ? "⚠ ABSOLUTELY CERTAIN" : "WORKING THEORY (safer)", 28,
                _confident ? UIFactory.Danger : UIFactory.PanelMid, UIFactory.TextMain,
                delegate { _confident = !_confident; Rebuild(); });
            UIFactory.Place(conf.gameObject, new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.16f), Vector2.zero, Vector2.zero);

            // Bottom bar.
            bool ready = !string.IsNullOrEmpty(_culprit) && !string.IsNullOrEmpty(_method) && _support.Count > 0;
            string warning = _confident
                ? "Certain-and-wrong ends careers. And worse."
                : "A working theory that misses = recoverable embarrassment.";
            var note = UIFactory.Label(Root.transform, "Note", warning, 28,
                _confident ? UIFactory.Danger : UIFactory.TextDim, TextAnchor.MiddleCenter);
            UIFactory.Place(note.gameObject, new Vector2(0.25f, 0.085f), new Vector2(0.75f, 0.13f), Vector2.zero, Vector2.zero);

            var accuseBtn = UIFactory.TextButton(Root.transform, "Go",
                ready ? "MAKE THE ACCUSATION ▶" : "pick culprit + method + proof", 34,
                ready ? UIFactory.Danger : UIFactory.PanelDark,
                ready ? UIFactory.TextMain : UIFactory.TextDim,
                delegate
                {
                    if (!ready) return;
                    Gc.Dispatch(GameAction.Make(ActionType.Accuse, _culprit, _method, 0, _confident,
                        string.Join(",", _support.ToArray())));
                });
            accuseBtn.interactable = ready;
            UIFactory.Place(accuseBtn.gameObject, new Vector2(0.5f, 0.04f), new Vector2(0.5f, 0.04f),
                new Vector2(-330, -40), new Vector2(330, 40));

            var back = UIFactory.TextButton(Root.transform, "Back", "◀ NOT YET", 30,
                UIFactory.PanelDark, UIFactory.TextDim,
                delegate { Gc.Dispatch(GameAction.Make(ActionType.FinishDayTransition)); });
            UIFactory.Place(back.gameObject, new Vector2(0.08f, 0.04f), new Vector2(0.08f, 0.04f),
                new Vector2(-140, -40), new Vector2(140, 40));
        }
    }
}
