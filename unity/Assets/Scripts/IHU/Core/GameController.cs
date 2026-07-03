using System;
using System.Collections.Generic;
using IHU.Data;
using UnityEngine;

namespace IHU.Core
{
    // Orchestrator. Owns the authoritative GameState + loaded CaseFile and is
    // the single funnel for gameplay mutations (Dispatch). The UI layer
    // subscribes to OnEvents/OnStateChanged and renders from state.
    public class GameController : MonoBehaviour
    {
        public static GameController Instance { get; private set; }

        public CaseFile Case { get; private set; }
        public GameState State { get; private set; }
        public AudioManager Audio { get; private set; }

        public event Action<List<GameEvent>> OnEvents;
        public event Action OnStateChanged;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            Case = CaseLoader.Load(CaseLoader.DefaultCaseFileName);
            State = new GameState(); // starts in MainMenu phase
            Audio = gameObject.AddComponent<AudioManager>();
        }

        public bool CaseLoaded { get { return Case != null; } }

        // ---- The single mutation funnel (network-ready seam) ----------------
        public void Dispatch(GameAction action)
        {
            if (Case == null || State == null) return;
            action.detective = State.activeDetective;
            var events = GameLogic.Apply(State, Case, action);

            // Day rollover check happens after actions resolve, never mid-dialogue.
            GameLogic.CheckDayRollover(State, Case, events);

            foreach (var e in events)
            {
                if (e.type == EventType.PlayAudio && Audio != null)
                    Audio.PlayStinger(e.a);
            }

            var handler = OnEvents;
            if (handler != null) handler(events);
            var changed = OnStateChanged;
            if (changed != null) changed();
        }

        // ---- Save / load (single slot) --------------------------------------
        public void SaveGame()
        {
            if (State != null && State.phase != GamePhase.MainMenu && !State.caseOver)
                SaveSystem.Save(State);
        }

        public bool LoadGame()
        {
            var loaded = SaveSystem.Load();
            if (loaded == null || string.IsNullOrEmpty(loaded.caseId)) return false;
            if (Case == null || loaded.caseId != Case.caseId) return false;
            State = loaded;
            // Never resume into a modal/dialogue phase; the hub is always safe.
            if (State.phase != GamePhase.MainMenu && State.phase != GamePhase.Ending)
                State.phase = GamePhase.Hub;
            var events = new List<GameEvent>();
            events.Add(GameEvent.Make(EventType.PhaseChanged, null, State.phase));
            events.Add(GameEvent.Make(EventType.Consequence, "Save loaded. Back on the case."));
            var handler = OnEvents;
            if (handler != null) handler(events);
            var changed = OnStateChanged;
            if (changed != null) changed();
            return true;
        }

        public void ReturnToMenu()
        {
            State = new GameState();
            var events = new List<GameEvent>();
            events.Add(GameEvent.Make(EventType.PhaseChanged, null, GamePhase.MainMenu));
            var handler = OnEvents;
            if (handler != null) handler(events);
            var changed = OnStateChanged;
            if (changed != null) changed();
        }
    }
}
