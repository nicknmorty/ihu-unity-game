using System;

namespace IHU.Core
{
    // Serializable action envelope. Every gameplay mutation is expressed as one
    // of these so a future network layer can ship them between clients and let
    // a single authoritative host apply them.
    [Serializable]
    public class GameAction
    {
        public string type;
        public string a;        // primary argument (location id, suspect id, node id...)
        public string b;        // secondary argument (hotspot id, method id...)
        public string c;        // tertiary argument (supporting evidence csv for Accuse)
        public int i;           // integer argument (choice index)
        public bool flag;       // boolean argument (confident accusation)
        public int detective;   // which hot-seat detective issued it

        public static GameAction Make(string type, string a = null, string b = null, int i = 0, bool flag = false, string c = null)
        {
            var act = new GameAction();
            act.type = type;
            act.a = a;
            act.b = b;
            act.c = c;
            act.i = i;
            act.flag = flag;
            return act;
        }
    }

    public static class ActionType
    {
        public const string NewCase = "NewCase";          // -
        public const string FinishIntro = "FinishIntro";  // -
        public const string GoToLocation = "GoToLocation"; // a=locationId (free)
        public const string ExamineHotspot = "ExamineHotspot"; // a=locationId b=hotspotId (1 action first time)
        public const string StartInterrogation = "StartInterrogation"; // a=suspectId (1 action)
        public const string ChooseDialogue = "ChooseDialogue"; // a=treeId b=nodeId i=choiceIndex
        public const string AdvanceDialogue = "AdvanceDialogue"; // a=treeId b=nodeId (follows autoNext)
        public const string PresentEvidence = "PresentEvidence"; // a=suspectId b=evidenceId
        public const string EndDialogue = "EndDialogue";  // -
        public const string FinishDayTransition = "FinishDayTransition"; // -
        public const string LinkEvidence = "LinkEvidence"; // a=evidenceIdA b=evidenceIdB
        public const string StartReview = "StartReview";  // -
        public const string CompleteReview = "CompleteReview"; // -
        public const string Accuse = "Accuse";            // a=culpritId b=methodId c=evidence csv flag=confident
        public const string ContinueAfterPartial = "ContinueAfterPartial"; // -
    }

    // Events emitted by GameLogic when an action is applied. The UI renders
    // from state + these notifications; it never mutates state itself.
    [Serializable]
    public class GameEvent
    {
        public string type;
        public string text;
        public string a;
        public string b;

        public static GameEvent Make(string type, string text = null, string a = null, string b = null)
        {
            var e = new GameEvent();
            e.type = type;
            e.text = text;
            e.a = a;
            e.b = b;
            return e;
        }
    }

    public static class EventType
    {
        public const string PhaseChanged = "PhaseChanged";
        public const string ActionSpent = "ActionSpent";       // text = what it cost
        public const string EvidenceAdded = "EvidenceAdded";   // a = evidence id
        public const string FlagSet = "FlagSet";
        public const string TrustChanged = "TrustChanged";     // a = suspect id, b = delta
        public const string MoodChanged = "MoodChanged";       // a = suspect id, b = mood
        public const string Consequence = "Consequence";       // cause->effect toast text
        public const string DialogueJump = "DialogueJump";     // text = suspect id, a = node id, b = tree id
        public const string DialogueEnded = "DialogueEnded";
        public const string DayEnded = "DayEnded";
        public const string OutOfActions = "OutOfActions";
        public const string PlayAudio = "PlayAudio";           // a = file name
        public const string CaseEnded = "CaseEnded";           // a = outcome
        public const string Refused = "Refused";               // text = why the action was refused
    }
}
