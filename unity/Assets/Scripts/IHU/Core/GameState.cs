using System;
using System.Collections.Generic;

namespace IHU.Core
{
    // Single authoritative, fully serializable game state.
    // NOTHING in the UI mutates this directly; all changes go through
    // GameController.Dispatch(GameAction) -> GameLogic.Apply.
    // This is the object a future network layer replicates.
    [Serializable]
    public class GameState
    {
        public string caseId;
        public string phase = GamePhase.MainMenu; // string for painless JSON round-trip
        public int day = 1;
        public int actionsLeft;
        public int activeDetective;               // 0 or 1 (hot-seat)
        public string currentLocation;
        public bool reviewCompleted;
        public int partialFails;                  // recoverable wrong-accusation count
        public int janusMeter;                    // season-flavor pressure gauge
        public bool caseOver;
        public string outcome;                    // "", win, partial, janus

        public List<string> evidenceFound = new List<string>();
        public List<string> flags = new List<string>();
        public List<string> hotspotsExamined = new List<string>();
        public List<string> journal = new List<string>();
        public List<EvidenceLink> evidenceLinks = new List<EvidenceLink>();
        public List<SuspectState> suspects = new List<SuspectState>();

        public SuspectState GetSuspect(string id)
        {
            for (int i = 0; i < suspects.Count; i++)
                if (suspects[i].id == id) return suspects[i];
            return null;
        }

        public bool HasEvidence(string id) { return evidenceFound.Contains(id); }
        public bool HasFlag(string id) { return flags.Contains(id); }

        public void SetFlag(string id)
        {
            if (!flags.Contains(id)) flags.Add(id);
        }

        public void AddJournal(string text)
        {
            journal.Add("Day " + day + " — " + text);
        }
    }

    [Serializable]
    public class SuspectState
    {
        public string id;
        public int trust;
        public string mood;
        public List<string> nodesVisited = new List<string>();
        public List<string> evidencePresented = new List<string>();
        public int timesInterrogated;
    }

    [Serializable]
    public class EvidenceLink
    {
        public string a;
        public string b;
        public string note;
    }

    // Phase constants (strings so GameState stays trivially serializable).
    public static class GamePhase
    {
        public const string MainMenu = "MainMenu";
        public const string Intro = "Intro";
        public const string Hub = "Hub";
        public const string Dialogue = "Dialogue";
        public const string DayTransition = "DayTransition";
        public const string Review = "Review";
        public const string Accusation = "Accusation";
        public const string Ending = "Ending";
    }
}
