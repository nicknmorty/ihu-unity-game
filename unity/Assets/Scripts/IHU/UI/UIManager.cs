using System.Collections.Generic;
using IHU.Core;
using UnityEngine;
using UnityEngine.UI;
using EventType = IHU.Core.EventType;

namespace IHU.UI
{
    // Builds every screen from code at startup and routes controller events to
    // views. Rendering only — all mutations go through GameController.Dispatch.
    public class UIManager : MonoBehaviour
    {
        GameController _gc;
        Canvas _canvas;

        MainMenuView _menu;
        IntroView _intro;
        HubView _hub;
        DialogueView _dialogue;
        DayTransitionView _dayTransition;
        ReviewView _review;
        AccusationView _accusation;
        EndingView _ending;

        HotspotView _hotspot;          // overlay
        EvidenceBoardView _board;      // overlay
        JournalView _journal;          // overlay
        PauseView _pause;              // overlay

        Transform _toastLayer;
        readonly List<ToastEntry> _toasts = new List<ToastEntry>();

        class ToastEntry
        {
            public GameObject go;
            public CanvasGroup group;
            public float born;
        }

        void Start()
        {
            _gc = GameController.Instance;
            UIFactory.EnsureEventSystem();
            _canvas = UIFactory.CreateCanvas("IHU Canvas");

            if (_gc == null || !_gc.CaseLoaded)
            {
                var panel = UIFactory.Panel(_canvas.transform, "FatalError", UIFactory.Bg);
                UIFactory.Label(panel.transform, "Msg",
                    "IHU: case content failed to load.\n\nExpected StreamingAssets/" +
                    IHU.Data.CaseLoader.DefaultCaseFileName + "\nCheck the Console for details.",
                    44, UIFactory.Danger, TextAnchor.MiddleCenter);
                return;
            }

            // Base (phase) views — creation order = draw order.
            _menu = new MainMenuView(_canvas.transform, this, _gc);
            _intro = new IntroView(_canvas.transform, this, _gc);
            _hub = new HubView(_canvas.transform, this, _gc);
            _dialogue = new DialogueView(_canvas.transform, this, _gc);
            _dayTransition = new DayTransitionView(_canvas.transform, this, _gc);
            _review = new ReviewView(_canvas.transform, this, _gc);
            _accusation = new AccusationView(_canvas.transform, this, _gc);
            _ending = new EndingView(_canvas.transform, this, _gc);

            // Overlays (always above phase views).
            _hotspot = new HotspotView(_canvas.transform, this, _gc);
            _board = new EvidenceBoardView(_canvas.transform, this, _gc);
            _journal = new JournalView(_canvas.transform, this, _gc);
            _pause = new PauseView(_canvas.transform, this, _gc);

            // Toast layer on the very top.
            var toastGo = new GameObject("ToastLayer");
            toastGo.transform.SetParent(_canvas.transform, false);
            UIFactory.Stretch(toastGo);
            _toastLayer = toastGo.transform;

            _gc.OnEvents += HandleEvents;
            SyncPhase();
        }

        void OnDestroy()
        {
            if (_gc != null) _gc.OnEvents -= HandleEvents;
        }

        void Update()
        {
            // Toast lifecycle.
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                var t = _toasts[i];
                float age = Time.unscaledTime - t.born;
                if (age > 5f)
                {
                    Destroy(t.go);
                    _toasts.RemoveAt(i);
                }
                else if (t.group != null)
                {
                    t.group.alpha = age < 0.25f ? age / 0.25f : (age > 4f ? Mathf.Clamp01(5f - age) : 1f);
                }
            }

            // ESC: close top overlay, else toggle pause (never on main menu).
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_pause != null && _pause.Visible) { _pause.Hide(); return; }
                if (_board != null && _board.Visible) { _board.Hide(); AfterOverlayClosed(); return; }
                if (_journal != null && _journal.Visible) { _journal.Hide(); AfterOverlayClosed(); return; }
                if (_hotspot != null && _hotspot.Visible) { _hotspot.Hide(); AfterOverlayClosed(); return; }
                if (_gc != null && _gc.State != null && _gc.State.phase != GamePhase.MainMenu && _pause != null)
                    _pause.Show();
            }
        }

        public bool AnyOverlayOpen()
        {
            return (_hotspot != null && _hotspot.Visible) ||
                   (_board != null && _board.Visible) ||
                   (_journal != null && _journal.Visible) ||
                   (_pause != null && _pause.Visible);
        }

        // ---- Phase routing ----
        public void SyncPhase()
        {
            string phase = _gc.State.phase;
            _menu.SetVisible(phase == GamePhase.MainMenu);
            _intro.SetVisible(phase == GamePhase.Intro);
            _hub.SetVisible(phase == GamePhase.Hub);
            _dialogue.SetVisible(phase == GamePhase.Dialogue);
            _dayTransition.SetVisible(phase == GamePhase.DayTransition);
            _review.SetVisible(phase == GamePhase.Review);
            _accusation.SetVisible(phase == GamePhase.Accusation);
            _ending.SetVisible(phase == GamePhase.Ending);
        }

        public void AfterOverlayClosed()
        {
            SyncPhase(); // phase may have moved while a modal was up (day rollover)
        }

        void HandleEvents(List<GameEvent> events)
        {
            foreach (var e in events)
            {
                switch (e.type)
                {
                    case EventType.PhaseChanged:
                        if (!AnyOverlayOpen()) SyncPhase();
                        break;
                    case EventType.DialogueJump:
                        _dialogue.ShowNode(e.b, e.a); // tree id, node id
                        break;
                    case EventType.Consequence:
                        Toast(e.text, UIFactory.AccentAlt);
                        break;
                    case EventType.ActionSpent:
                        Toast(e.text, UIFactory.Accent);
                        break;
                    case EventType.Refused:
                        Toast(e.text, UIFactory.Danger);
                        break;
                    case EventType.OutOfActions:
                        Toast(e.text, UIFactory.Danger);
                        break;
                    case EventType.TrustChanged:
                    {
                        var sus = GameLogic.FindSuspect(_gc.Case, e.a);
                        int delta = 0;
                        int.TryParse(e.b, out delta);
                        if (sus != null && delta != 0)
                            Toast(sus.name + (delta > 0 ? " trusts you a little more." : " trusts you less now."),
                                delta > 0 ? UIFactory.AccentAlt : UIFactory.Danger);
                        break;
                    }
                    case EventType.MoodChanged:
                    {
                        var sus = GameLogic.FindSuspect(_gc.Case, e.a);
                        if (sus != null) Toast(sus.name + " is now " + e.b + ".", UIFactory.TextDim);
                        break;
                    }
                }
            }
            // Keep visible views current.
            _hub.RefreshIfVisible();
            _dialogue.RefreshHeaderIfVisible();
        }

        // ---- Toasts (cause -> effect surfacing) ----
        public void Toast(string message, Color color)
        {
            if (string.IsNullOrEmpty(message) || _toastLayer == null) return;
            var go = new GameObject("Toast");
            go.transform.SetParent(_toastLayer, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.05f, 0.06f, 0.09f, 0.92f);
            var group = go.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            int stack = _toasts.Count;
            float y = 60 + stack * 96;
            UIFactory.Place(go, new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(-620, y), new Vector2(620, y + 84));

            var txt = UIFactory.Label(go.transform, "Msg", message, 30, color, TextAnchor.MiddleCenter);
            UIFactory.Stretch(txt.gameObject, 24, 24, 6, 6);

            var entry = new ToastEntry();
            entry.go = go;
            entry.group = group;
            entry.born = Time.unscaledTime;
            _toasts.Add(entry);
        }

        // ---- Overlay openers used by views ----
        public void OpenHotspot(string locationId, string hotspotId) { _hotspot.Open(locationId, hotspotId); }
        public void OpenBoard() { _board.Open(null); }
        public void OpenBoardForPresenting(System.Action<string> onPresent) { _board.Open(onPresent); }
        public void OpenJournal() { _journal.Open(); }
        public void OpenPause() { _pause.Show(); }
    }
}
