using System.Collections.Generic;
using IHU.Core;
using IHU.Data;
using UnityEngine;
using UnityEngine.UI;

namespace IHU.UI
{
    // Interrogation screen. Lines within a node reveal one at a time (click),
    // building a running transcript; when the node's lines are exhausted the
    // choices appear. Evidence can be presented at any time via the board.
    public class DialogueView : ViewBase
    {
        string _treeId;
        string _nodeId;
        int _lineIndex;
        bool _choicesShown;

        RectTransform _transcript;
        ScrollRect _scroll;
        GameObject _choicePanel;
        Text _header;
        GameObject _portrait;
        readonly List<string> _log = new List<string>();

        public DialogueView(Transform parent, UIManager ui, GameController gc)
            : base(parent, ui, gc, "Dialogue", UIFactory.Bg) { }

        public override void SetVisible(bool visible)
        {
            bool was = Visible;
            base.SetVisible(visible);
            if (!visible && was) { _log.Clear(); _treeId = null; _nodeId = null; }
        }

        protected override void Rebuild()
        {
            ClearRoot();

            // Header strip: portrait + name + mood/trust.
            var head = UIFactory.Panel(Root.transform, "Head", UIFactory.PanelDark);
            UIFactory.Place(head, new Vector2(0, 0.86f), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            _header = UIFactory.Label(head.transform, "Name", "", 40, UIFactory.TextMain,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Stretch(_header.gameObject, 260, 40, 0, 0);

            // Transcript scroll.
            var body = UIFactory.ScrollView(Root.transform, "Transcript", out _scroll);
            UIFactory.Place(_scroll.gameObject, new Vector2(0.05f, 0.3f), new Vector2(0.95f, 0.855f), Vector2.zero, Vector2.zero);
            _transcript = body;

            // Choice area.
            _choicePanel = UIFactory.Panel(Root.transform, "Choices", UIFactory.PanelDark);
            UIFactory.Place(_choicePanel, new Vector2(0.05f, 0.02f), new Vector2(0.95f, 0.29f), Vector2.zero, Vector2.zero);

            RefreshHeader();
            ReplayLog();
            ShowCurrentLineOrChoices();
        }

        public void RefreshHeaderIfVisible()
        {
            if (Visible) RefreshHeader();
        }

        void RefreshHeader()
        {
            if (_header == null) return;
            var tree = GameLogic.FindTree(Gc.Case, _treeId);
            var sus = tree != null ? GameLogic.FindSuspect(Gc.Case, tree.suspectId) : null;
            if (sus == null) return;
            var ss = Gc.State.GetSuspect(sus.id);
            string mood = ss != null ? ss.mood : "neutral";
            int trust = ss != null ? ss.trust : 0;
            string stars = "";
            int starCount = Mathf.Clamp(Mathf.RoundToInt(trust / 20f), 0, 5);
            for (int i = 0; i < 5; i++) stars += i < starCount ? "★" : "☆";
            _header.text = sus.name + "   <size=30><color=#9AA3B8>" + sus.role +
                "   •   mood: " + mood + "   •   trust: " + stars + "</color></size>";

            if (_portrait != null) Object.Destroy(_portrait);
            var headPanel = _header.transform.parent;
            _portrait = UIFactory.Portrait(headPanel, "Portrait", UIFactory.Hex(sus.color),
                sus.name.Substring(0, 1), 130);
            UIFactory.Place(_portrait, new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(40, -82), new Vector2(170, 82));
        }

        // Called by UIManager on DialogueJump events.
        public void ShowNode(string treeId, string nodeId)
        {
            _treeId = treeId;
            _nodeId = nodeId;
            _lineIndex = 0;
            _choicesShown = false;
            if (!Visible) return; // view builds fully via Rebuild when phase flips
            RefreshHeader();
            ShowCurrentLineOrChoices();
        }

        void ReplayLog()
        {
            foreach (var entry in _log)
                UIFactory.Paragraph(_transcript, entry, 32, UIFactory.TextMain);
        }

        DialogueNode CurrentNode()
        {
            var tree = GameLogic.FindTree(Gc.Case, _treeId);
            return GameLogic.FindNode(tree, _nodeId);
        }

        void ShowCurrentLineOrChoices()
        {
            var node = CurrentNode();
            if (node == null) return;

            if (node.lines != null && _lineIndex < node.lines.Length)
            {
                AppendLine(node.lines[_lineIndex]);
                _lineIndex++;
                BuildAdvanceButton(node);
            }
            else
            {
                BuildChoices(node);
            }
            ScrollToBottom();
        }

        void AppendLine(DialogueLine line)
        {
            string formatted = Format(line);
            _log.Add(formatted);
            UIFactory.Paragraph(_transcript, formatted, 32, UIFactory.TextMain);
        }

        string Format(DialogueLine line)
        {
            string speaker = line.speaker;
            string color = "#ECEFF7";
            string name = speaker;
            if (speaker == "narrator")
                return "<i><color=#E8B54D>" + line.text + "</color></i>";
            if (speaker == "detective")
            {
                name = GameLogic.DetectiveName(Gc.Case, 0);
                color = "#7FB4E8";
            }
            else if (speaker == "detective2")
            {
                name = GameLogic.DetectiveName(Gc.Case, 1);
                color = "#B48FE0";
            }
            else
            {
                var sus = GameLogic.FindSuspect(Gc.Case, speaker);
                if (sus != null)
                {
                    name = sus.name;
                    color = sus.color;
                }
            }
            return "<b><color=" + color + ">" + name + ":</color></b> " + line.text;
        }

        void BuildAdvanceButton(DialogueNode node)
        {
            ViewBase.ClearChildren(_choicePanel.transform);
            bool moreLines = node.lines != null && _lineIndex < node.lines.Length;
            var btn = UIFactory.TextButton(_choicePanel.transform, "Advance",
                moreLines ? "▼" : "▼", 40, UIFactory.PanelMid, UIFactory.TextDim,
                delegate { ShowCurrentLineOrChoices(); });
            UIFactory.Place(btn.gameObject, new Vector2(0.35f, 0.3f), new Vector2(0.65f, 0.7f), Vector2.zero, Vector2.zero);
            BuildPresentButton();
        }

        void BuildChoices(DialogueNode node)
        {
            if (_choicesShown) return;
            _choicesShown = true;
            ViewBase.ClearChildren(_choicePanel.transform);

            ScrollRect sr;
            var content = UIFactory.ScrollView(_choicePanel.transform, "ChoiceList", out sr);
            UIFactory.Place(sr.gameObject, new Vector2(0, 0), new Vector2(0.82f, 1), Vector2.zero, Vector2.zero);

            bool anyChoice = false;
            if (node.choices != null)
            {
                for (int i = 0; i < node.choices.Length; i++)
                {
                    var choice = node.choices[i];
                    if (!GameLogic.EvalCond(Gc.State, choice.cond)) continue;
                    anyChoice = true;
                    int idx = i;
                    string label = "▶ " + choice.text;
                    UIFactory.ListButton(content, label, 30, UIFactory.PanelLight, UIFactory.TextMain, 76,
                        delegate
                        {
                            _log.Add("<color=#7FB4E8><b>You:</b> " + choice.text + "</color>");
                            Gc.Dispatch(GameAction.Make(ActionType.ChooseDialogue, _treeId, _nodeId, idx));
                        });
                }
            }

            if (!anyChoice)
            {
                if (!string.IsNullOrEmpty(node.autoNext))
                {
                    UIFactory.ListButton(content, "▶ (continue)", 30, UIFactory.PanelMid, UIFactory.TextDim, 76,
                        delegate { Gc.Dispatch(GameAction.Make(ActionType.AdvanceDialogue, _treeId, _nodeId)); });
                }
                else
                {
                    UIFactory.ListButton(content, "▶ End the conversation", 30, UIFactory.PanelMid, UIFactory.TextDim, 76,
                        delegate { Gc.Dispatch(GameAction.Make(ActionType.EndDialogue)); });
                }
            }

            BuildPresentButton();
        }

        void BuildPresentButton()
        {
            var tree = GameLogic.FindTree(Gc.Case, _treeId);
            string suspectId = tree != null ? tree.suspectId : null;
            var present = UIFactory.TextButton(_choicePanel.transform, "Present",
                "PRESENT\nEVIDENCE", 28, UIFactory.AccentAlt, UIFactory.Bg,
                delegate
                {
                    Ui.OpenBoardForPresenting(delegate (string evidenceId)
                    {
                        Gc.Dispatch(GameAction.Make(ActionType.PresentEvidence, suspectId, evidenceId));
                    });
                });
            UIFactory.Place(present.gameObject, new Vector2(0.84f, 0.25f), new Vector2(0.99f, 0.75f), Vector2.zero, Vector2.zero);
        }

        void ScrollToBottom()
        {
            if (_scroll != null)
            {
                Canvas.ForceUpdateCanvases();
                _scroll.verticalNormalizedPosition = 0f;
            }
        }
    }
}
