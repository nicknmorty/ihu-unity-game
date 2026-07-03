using System;

namespace IHU.Data
{
    // Root of a case content file. Loaded from StreamingAssets via JsonUtility.
    // Schema documented in docs/CONTENT-SCHEMA.md. JsonUtility requires
    // [Serializable] classes with public fields and arrays (no dictionaries).
    [Serializable]
    public class CaseFile
    {
        public string caseId;
        public string title;
        public string tagline;
        public int actionsPerDay = 6;
        public int days = 2;
        public string[] detectives;          // hot-seat detective display names (2)
        public StoryBeat[] intro;            // cold open, dense narration beats
        public StoryBeat[] dayTransitions;   // beat shown when a day ends (index = day-1)
        public LocationDef[] locations;
        public SuspectDef[] suspects;
        public EvidenceDef[] evidence;
        public DialogueTree[] dialogues;
        public AccusationSetup accusation;
        public Epilogue[] epilogues;
    }

    [Serializable]
    public class StoryBeat
    {
        public string id;
        public string title;
        public string text;      // dense prose, may contain \n\n paragraphs
        public string audio;     // optional stinger file name in StreamingAssets/audio
    }

    [Serializable]
    public class LocationDef
    {
        public string id;
        public string name;
        public string blurb;              // shown on the hub screen for this location
        public string color;              // hex like #2E4057 for the placeholder backdrop
        public HotspotDef[] hotspots;
        public string[] suspectsPresent;  // suspect ids interrogatable here
    }

    [Serializable]
    public class HotspotDef
    {
        public string id;
        public string name;
        public string shortDesc;          // one-liner on the button
        public string text;               // dense examination prose (150-300 words)
        public string[] grantsEvidence;   // evidence ids granted on first examine
        public string[] setsFlags;        // flags set on first examine
        public string cond;               // optional visibility condition (see grammar)
        public string followUpText;       // optional extra prose when followUpCond passes
        public string followUpCond;       // condition for the follow-up paragraph
    }

    [Serializable]
    public class SuspectDef
    {
        public string id;
        public string name;
        public string role;
        public string color;              // portrait silhouette color
        public string bio;                // cast intro text
        public string stinger;            // audio file name in StreamingAssets/audio
        public int startTrust;
        public string startMood;
        public string dialogue;           // dialogue tree id used when interrogating
        public EvidenceResponse[] evidenceResponses;
        public string defaultEvidenceNode; // node jumped to when presented evidence has no match
        public bool accusable = true;
    }

    [Serializable]
    public class EvidenceResponse
    {
        public string evidenceId;
        public string node;               // dialogue node id to jump to
    }

    [Serializable]
    public class EvidenceDef
    {
        public string id;
        public string name;
        public string source;             // where/how it was found (auto-filled journal line)
        public string detail;             // evidence board detail text
        public bool keyEvidence;          // counts toward a supported accusation
        public bool redHerring;
    }

    [Serializable]
    public class DialogueTree
    {
        public string id;
        public string suspectId;
        public string entryNode;          // default entry
        public EntryOverride[] entryOverrides; // conditional entry points (checked in order)
        public DialogueNode[] nodes;
    }

    [Serializable]
    public class EntryOverride
    {
        public string cond;
        public string node;
    }

    [Serializable]
    public class DialogueNode
    {
        public string id;
        public DialogueLine[] lines;      // back-and-forth exchange before choices appear
        public string[] effects;          // applied when the node is entered (first time only if once=true)
        public bool once;                 // effects fire only on first visit
        public ChoiceDef[] choices;
        public string autoNext;           // if set and no choices, auto-advance to this node
    }

    [Serializable]
    public class DialogueLine
    {
        public string speaker;            // suspect id, "narrator", "detective", or "detective2"
        public string text;
    }

    [Serializable]
    public class ChoiceDef
    {
        public string text;
        public string next;               // node id, or "end" to end the conversation
        public string cond;               // visibility condition
        public string[] effects;
        public string consequence;        // cause->effect line shown as a toast + journal entry
    }

    [Serializable]
    public class AccusationSetup
    {
        public string culpritId;          // SPOILER: the actual killer
        public string methodId;           // the actual method
        public MethodOption[] methods;
        public string[] keyEvidenceIds;   // evidence that supports the correct accusation
        public int minSupportingEvidence = 2;
        public ReviewStep[] reviewScript; // mandatory review-gate walkthrough
        public string reviewClosing;      // text after the walkthrough
    }

    [Serializable]
    public class MethodOption
    {
        public string id;
        public string text;
    }

    [Serializable]
    public class ReviewStep
    {
        public string title;
        public string text;               // dense recap prose for this step
        public string evidenceId;         // optional: highlight this evidence (found or missing)
    }

    [Serializable]
    public class Epilogue
    {
        public string id;                 // epilogue-win | epilogue-partial | epilogue-janus
        public string title;
        public string text;
        public string audio;
    }
}
