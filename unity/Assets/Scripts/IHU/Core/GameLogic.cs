using System;
using System.Collections.Generic;
using IHU.Data;

namespace IHU.Core
{
    // Pure reducer: Apply(state, caseData, action) mutates the authoritative
    // GameState and returns the events the UI should react to. No UnityEngine
    // dependency — this class is engine-agnostic on purpose so it can later
    // run on a network host.
    public static class GameLogic
    {
        public static List<GameEvent> Apply(GameState s, CaseFile c, GameAction action)
        {
            var ev = new List<GameEvent>();
            switch (action.type)
            {
                case ActionType.NewCase: NewCase(s, c, ev); break;
                case ActionType.FinishIntro: SetPhase(s, GamePhase.Hub, ev); break;
                case ActionType.GoToLocation: s.currentLocation = action.a; break;
                case ActionType.ExamineHotspot: Examine(s, c, action, ev); break;
                case ActionType.StartInterrogation: StartInterrogation(s, c, action, ev); break;
                case ActionType.ChooseDialogue: ChooseDialogue(s, c, action, ev); break;
                case ActionType.AdvanceDialogue: AdvanceDialogue(s, c, action, ev); break;
                case ActionType.PresentEvidence: PresentEvidence(s, c, action, ev); break;
                case ActionType.EndDialogue: EndDialogue(s, ev); break;
                case ActionType.FinishDayTransition: SetPhase(s, GamePhase.Hub, ev); break;
                case ActionType.LinkEvidence: LinkEvidence(s, c, action, ev); break;
                case ActionType.StartReview: SetPhase(s, GamePhase.Review, ev); break;
                case ActionType.CompleteReview: CompleteReview(s, ev); break;
                case ActionType.Accuse: Accuse(s, c, action, ev); break;
                case ActionType.ContinueAfterPartial: ContinueAfterPartial(s, c, ev); break;
            }
            return ev;
        }

        static void NewCase(GameState s, CaseFile c, List<GameEvent> ev)
        {
            s.caseId = c.caseId;
            s.day = 1;
            s.actionsLeft = c.actionsPerDay;
            s.activeDetective = 0;
            s.reviewCompleted = false;
            s.partialFails = 0;
            s.janusMeter = 0;
            s.caseOver = false;
            s.outcome = "";
            s.evidenceFound.Clear();
            s.flags.Clear();
            s.hotspotsExamined.Clear();
            s.journal.Clear();
            s.evidenceLinks.Clear();
            s.suspects.Clear();
            for (int i = 0; i < c.suspects.Length; i++)
            {
                var ss = new SuspectState();
                ss.id = c.suspects[i].id;
                ss.trust = c.suspects[i].startTrust;
                ss.mood = string.IsNullOrEmpty(c.suspects[i].startMood) ? "neutral" : c.suspects[i].startMood;
                s.suspects.Add(ss);
            }
            s.currentLocation = (c.locations != null && c.locations.Length > 0) ? c.locations[0].id : null;
            SetPhase(s, GamePhase.Intro, ev);
        }

        static void SetPhase(GameState s, string phase, List<GameEvent> ev)
        {
            s.phase = phase;
            ev.Add(GameEvent.Make(EventType.PhaseChanged, null, phase));
        }

        // ---- Action budget -------------------------------------------------

        static bool SpendAction(GameState s, CaseFile c, string what, List<GameEvent> ev)
        {
            if (s.actionsLeft <= 0)
            {
                ev.Add(GameEvent.Make(EventType.Refused, "No actions left today."));
                return false;
            }
            s.actionsLeft--;
            string det = DetectiveName(c, s.activeDetective);
            ev.Add(GameEvent.Make(EventType.ActionSpent, det + " spent an action: " + what +
                " (" + s.actionsLeft + " left today)"));
            s.AddJournal(det + ": " + what);
            s.activeDetective = 1 - s.activeDetective; // hot-seat handoff
            return true;
        }

        public static string DetectiveName(CaseFile c, int index)
        {
            if (c.detectives != null && c.detectives.Length > index && !string.IsNullOrEmpty(c.detectives[index]))
                return c.detectives[index];
            return "Detective " + (index + 1);
        }

        // Called by the controller after actions resolve; rolls the day or flags
        // out-of-actions. Never fires mid-dialogue.
        public static void CheckDayRollover(GameState s, CaseFile c, List<GameEvent> ev)
        {
            if (s.actionsLeft > 0 || s.caseOver) return;
            if (s.phase != GamePhase.Hub) return;
            if (s.HasFlag("_day" + s.day + "_rolled")) return;
            s.SetFlag("_day" + s.day + "_rolled");
            if (s.day < c.days)
            {
                s.day++;
                s.actionsLeft = c.actionsPerDay;
                ev.Add(GameEvent.Make(EventType.DayEnded));
                SetPhase(s, GamePhase.DayTransition, ev);
            }
            else
            {
                ev.Add(GameEvent.Make(EventType.OutOfActions,
                    "The clock has run out. All that's left is the case review — and the accusation."));
            }
        }

        // ---- Hotspots ------------------------------------------------------

        static void Examine(GameState s, CaseFile c, GameAction action, List<GameEvent> ev)
        {
            var loc = FindLocation(c, action.a);
            var hs = FindHotspot(loc, action.b);
            if (hs == null) { ev.Add(GameEvent.Make(EventType.Refused, "Unknown hotspot.")); return; }
            string key = action.a + "/" + action.b;
            bool first = !s.hotspotsExamined.Contains(key);
            if (first)
            {
                if (!SpendAction(s, c, "Examined " + hs.name, ev)) return;
                s.hotspotsExamined.Add(key);
                if (hs.grantsEvidence != null)
                    foreach (var eid in hs.grantsEvidence)
                        GrantEvidence(s, c, eid, hs.name, ev);
                if (hs.setsFlags != null)
                    foreach (var f in hs.setsFlags)
                        if (!s.HasFlag(f)) { s.SetFlag(f); ev.Add(GameEvent.Make(EventType.FlagSet, null, f)); }
            }
        }

        static void GrantEvidence(GameState s, CaseFile c, string evidenceId, string sourceName, List<GameEvent> ev)
        {
            if (s.HasEvidence(evidenceId)) return;
            s.evidenceFound.Add(evidenceId);
            var def = FindEvidence(c, evidenceId);
            string name = def != null ? def.name : evidenceId;
            ev.Add(GameEvent.Make(EventType.EvidenceAdded, name, evidenceId));
            ev.Add(GameEvent.Make(EventType.Consequence, "Because you examined " + sourceName +
                " → new evidence on the board: " + name));
            s.AddJournal("Evidence collected: " + name + " (from " + sourceName + ")");
        }

        // ---- Dialogue ------------------------------------------------------

        static void StartInterrogation(GameState s, CaseFile c, GameAction action, List<GameEvent> ev)
        {
            var suspect = FindSuspect(c, action.a);
            if (suspect == null) { ev.Add(GameEvent.Make(EventType.Refused, "Unknown suspect.")); return; }
            var tree = FindTree(c, suspect.dialogue);
            if (IsLawyeredUp(s, suspect.id))
            {
                SetPhase(s, GamePhase.Dialogue, ev);
                Jump(s, c, tree, ResolveEntry(s, tree), ev);
                return;
            }
            if (!SpendAction(s, c, "Interrogated " + suspect.name, ev)) return;
            var ss = s.GetSuspect(suspect.id);
            if (ss != null) ss.timesInterrogated++;
            if (!string.IsNullOrEmpty(suspect.stinger))
                ev.Add(GameEvent.Make(EventType.PlayAudio, null, suspect.stinger));
            SetPhase(s, GamePhase.Dialogue, ev);
            Jump(s, c, tree, ResolveEntry(s, tree), ev);
        }

        public static string ResolveEntry(GameState s, DialogueTree tree)
        {
            if (tree == null) return null;
            if (tree.entryOverrides != null)
                foreach (var o in tree.entryOverrides)
                    if (EvalCond(s, o.cond)) return o.node;
            return tree.entryNode;
        }

        // Central dialogue navigation: enter the node (fire its effects) and
        // notify the UI. All jump sources go through here so effects are always
        // applied inside the reducer, never by the UI.
        static void Jump(GameState s, CaseFile c, DialogueTree tree, string nodeId, List<GameEvent> ev)
        {
            var node = FindNode(tree, nodeId);
            if (tree == null || node == null)
            {
                EndDialogue(s, ev);
                return;
            }
            var ss = s.GetSuspect(tree.suspectId);
            bool firstVisit = ss == null || !ss.nodesVisited.Contains(node.id);
            if (ss != null && firstVisit) ss.nodesVisited.Add(node.id);
            if (node.effects != null && (firstVisit || !node.once))
                foreach (var fx in node.effects)
                    ApplyEffect(s, c, tree, fx, ev);
            ev.Add(GameEvent.Make(EventType.DialogueJump, tree.suspectId, node.id, tree.id));
        }

        static void ChooseDialogue(GameState s, CaseFile c, GameAction action, List<GameEvent> ev)
        {
            var tree = FindTree(c, action.a);
            var node = FindNode(tree, action.b);
            if (tree == null || node == null || node.choices == null || action.i < 0 || action.i >= node.choices.Length)
            { ev.Add(GameEvent.Make(EventType.Refused, "Bad dialogue choice.")); return; }
            var choice = node.choices[action.i];
            if (!EvalCond(s, choice.cond))
            { ev.Add(GameEvent.Make(EventType.Refused, "That option isn't available.")); return; }
            if (choice.effects != null)
                foreach (var fx in choice.effects)
                    ApplyEffect(s, c, tree, fx, ev);
            if (!string.IsNullOrEmpty(choice.consequence))
            {
                ev.Add(GameEvent.Make(EventType.Consequence, choice.consequence));
                s.AddJournal(choice.consequence);
            }
            if (string.IsNullOrEmpty(choice.next) || choice.next == "end")
                EndDialogue(s, ev);
            else
                Jump(s, c, tree, choice.next, ev);
        }

        static void AdvanceDialogue(GameState s, CaseFile c, GameAction action, List<GameEvent> ev)
        {
            var tree = FindTree(c, action.a);
            var node = FindNode(tree, action.b);
            if (tree == null || node == null) { EndDialogue(s, ev); return; }
            if (string.IsNullOrEmpty(node.autoNext) || node.autoNext == "end")
                EndDialogue(s, ev);
            else
                Jump(s, c, tree, node.autoNext, ev);
        }

        static void PresentEvidence(GameState s, CaseFile c, GameAction action, List<GameEvent> ev)
        {
            var suspect = FindSuspect(c, action.a);
            if (suspect == null) { ev.Add(GameEvent.Make(EventType.Refused, "Unknown suspect.")); return; }
            var tree = FindTree(c, suspect.dialogue);
            if (IsLawyeredUp(s, suspect.id))
            {
                Jump(s, c, tree, ResolveEntry(s, tree), ev);
                return;
            }
            var ss = s.GetSuspect(suspect.id);
            string target = suspect.defaultEvidenceNode;
            if (suspect.evidenceResponses != null)
                foreach (var r in suspect.evidenceResponses)
                    if (r.evidenceId == action.b) { target = r.node; break; }
            if (ss != null && !ss.evidencePresented.Contains(action.b)) ss.evidencePresented.Add(action.b);
            var def = FindEvidence(c, action.b);
            s.AddJournal("Presented " + (def != null ? def.name : action.b) + " to " + suspect.name);
            if (string.IsNullOrEmpty(target))
            {
                ev.Add(GameEvent.Make(EventType.Refused, suspect.name + " glances at it and shrugs. Nothing lands."));
                return;
            }
            Jump(s, c, tree, target, ev);
        }

        static void EndDialogue(GameState s, List<GameEvent> ev)
        {
            ev.Add(GameEvent.Make(EventType.DialogueEnded));
            SetPhase(s, GamePhase.Hub, ev);
        }

        // ---- Evidence board --------------------------------------------------

        static void LinkEvidence(GameState s, CaseFile c, GameAction action, List<GameEvent> ev)
        {
            if (string.IsNullOrEmpty(action.a) || string.IsNullOrEmpty(action.b) || action.a == action.b) return;
            foreach (var l in s.evidenceLinks)
                if ((l.a == action.a && l.b == action.b) || (l.a == action.b && l.b == action.a)) return;
            var link = new EvidenceLink();
            link.a = action.a;
            link.b = action.b;
            var da = FindEvidence(c, action.a);
            var db = FindEvidence(c, action.b);
            link.note = (da != null ? da.name : action.a) + " ↔ " + (db != null ? db.name : action.b);
            s.evidenceLinks.Add(link);
            ev.Add(GameEvent.Make(EventType.Consequence, "Board updated: linked " + link.note));
        }

        // ---- Review + accusation -------------------------------------------

        static void CompleteReview(GameState s, List<GameEvent> ev)
        {
            if (!s.reviewCompleted)
            {
                s.reviewCompleted = true;
                s.AddJournal("Case review completed. Accusation unlocked.");
                ev.Add(GameEvent.Make(EventType.Consequence,
                    "Because you walked the board → the accusation is now unlocked."));
            }
            SetPhase(s, GamePhase.Accusation, ev);
        }

        static void Accuse(GameState s, CaseFile c, GameAction action, List<GameEvent> ev)
        {
            if (!s.reviewCompleted)
            { ev.Add(GameEvent.Make(EventType.Refused, "Review the case before accusing. Confidence must be earned.")); return; }
            var acc = c.accusation;
            bool culpritRight = action.a == acc.culpritId;
            bool methodRight = action.b == acc.methodId;
            int support = 0;
            var supplied = string.IsNullOrEmpty(action.c) ? new string[0] : action.c.Split(',');
            if (acc.keyEvidenceIds != null)
                foreach (var eid in supplied)
                    if (Array.IndexOf(acc.keyEvidenceIds, eid) >= 0 && s.HasEvidence(eid)) support++;
            bool supported = support >= Math.Max(1, acc.minSupportingEvidence);

            string outcome;
            if (culpritRight && methodRight && supported) outcome = "win";
            else if (action.flag && (!culpritRight || !methodRight)) outcome = "janus";
            else outcome = "partial";

            if (outcome == "partial")
            {
                s.partialFails++;
                s.janusMeter++;
                s.AddJournal("Accusation missed the mark (attempt " + s.partialFails + "). The JANUS meter ticks up.");
            }

            s.outcome = outcome;
            if (outcome != "partial") s.caseOver = true;
            ev.Add(GameEvent.Make(EventType.CaseEnded, null, outcome));
            SetPhase(s, GamePhase.Ending, ev);
        }

        static void ContinueAfterPartial(GameState s, CaseFile c, List<GameEvent> ev)
        {
            // Recoverable partial fail: back to the case. Even with the budget
            // gone the players can re-review and re-accuse; nothing soft-locks.
            s.outcome = "";
            ev.Add(GameEvent.Make(EventType.Consequence,
                "Because the accusation didn't hold → the Bureau grants a do-over. The JANUS meter remembers."));
            SetPhase(s, GamePhase.Hub, ev);
        }

        // ---- Condition grammar (implements CONTENT-SCHEMA.md) ---------------
        // or_expr  := and_expr (' OR ' and_expr)*
        // and_expr := not_expr (' AND ' not_expr | '&' not_expr)*   ['&' = legacy]
        // not_expr := 'NOT ' not_expr | atom
        // atom     := 'evidence:ID' | 'flag:ID' | 'mood:SUSPECT:MOOD'
        //           | 'trust:SUSPECT:>=N' | 'trust:SUSPECT:<=N'
        //           | 'day>=N' | 'presented:SUSPECT:EVIDENCE'
        //           | 'hasEvidence:ID' | '!hasEvidence:ID' | '!flag:ID'  [legacy]
        public static bool EvalCond(GameState s, string cond)
        {
            if (string.IsNullOrEmpty(cond)) return true;
            return EvalOr(s, cond.Trim());
        }

        static bool EvalOr(GameState s, string expr)
        {
            int idx = expr.IndexOf(" OR ", StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return EvalAnd(s, expr);
            if (EvalAnd(s, expr.Substring(0, idx).TrimEnd())) return true;
            return EvalOr(s, expr.Substring(idx + 4).TrimStart());
        }

        static bool EvalAnd(GameState s, string expr)
        {
            // Accept both " AND " (schema) and "&" (legacy) as conjunction.
            // Pick the leftmost separator so mixed strings parse correctly.
            int andIdx = expr.IndexOf(" AND ", StringComparison.OrdinalIgnoreCase);
            int ampIdx = expr.IndexOf('&');
            int sepIdx, sepLen;
            if (andIdx >= 0 && (ampIdx < 0 || andIdx <= ampIdx)) { sepIdx = andIdx; sepLen = 5; }
            else if (ampIdx >= 0) { sepIdx = ampIdx; sepLen = 1; }
            else return EvalNot(s, expr);
            if (!EvalNot(s, expr.Substring(0, sepIdx).TrimEnd())) return false;
            return EvalAnd(s, expr.Substring(sepIdx + sepLen).TrimStart());
        }

        static bool EvalNot(GameState s, string expr)
        {
            if (expr.Length > 4 &&
                expr.Substring(0, 4).Equals("NOT ", StringComparison.OrdinalIgnoreCase))
                return !EvalNot(s, expr.Substring(4).TrimStart());
            return EvalAtom(s, expr);
        }

        static bool EvalAtom(GameState s, string t)
        {
            if (string.IsNullOrEmpty(t)) return true;
            // Schema grammar (CONTENT-SCHEMA.md)
            if (t.StartsWith("evidence:")) return s.HasEvidence(t.Substring(9));
            if (t.StartsWith("flag:")) return s.HasFlag(t.Substring(5));
            if (t.StartsWith("mood:"))
            {
                var parts = t.Substring(5).Split(':');
                if (parts.Length != 2) return false;
                var sp = s.GetSuspect(parts[0]);
                return sp != null && sp.mood == parts[1];
            }
            // Legacy aliases (kept for backward compatibility)
            if (t.StartsWith("hasEvidence:")) return s.HasEvidence(t.Substring(12));
            if (t.StartsWith("!hasEvidence:")) return !s.HasEvidence(t.Substring(13));
            if (t.StartsWith("!flag:")) return !s.HasFlag(t.Substring(6));
            // Day gate
            if (t.StartsWith("day>=")) return s.day >= ParseInt(t.Substring(5));
            // Presented gate
            if (t.StartsWith("presented:"))
            {
                var parts = t.Substring(10).Split(':');
                if (parts.Length != 2) return false;
                var sp = s.GetSuspect(parts[0]);
                return sp != null && sp.evidencePresented.Contains(parts[1]);
            }
            // Trust gate — supports 'trust:suspect:>=N' (schema, with colon before
            // operator) and 'trust:suspect>=N' (legacy, without the extra colon).
            if (t.StartsWith("trust:"))
            {
                string body = t.Substring(6);
                int ge = body.IndexOf(">=", StringComparison.Ordinal);
                int le = body.IndexOf("<=", StringComparison.Ordinal);
                if (ge >= 0)
                {
                    string sid = body.Substring(0, ge).TrimEnd(':');
                    var sp = s.GetSuspect(sid);
                    return sp != null && sp.trust >= ParseInt(body.Substring(ge + 2));
                }
                if (le >= 0)
                {
                    string sid = body.Substring(0, le).TrimEnd(':');
                    var sp = s.GetSuspect(sid);
                    return sp != null && sp.trust <= ParseInt(body.Substring(le + 2));
                }
                return false;
            }
            return false; // unknown atom = fail closed
        }

        static int ParseInt(string v)
        {
            int n;
            return int.TryParse(v.Trim(), out n) ? n : 0;
        }

        // ---- Effect grammar ---------------------------------------------------
        // 'trust:SUSPECT:+N' | 'trust:SUSPECT:-N' | 'mood:SUSPECT:MOOD'
        // | 'flag:ID' | 'evidence:ID' | 'audio:FILE' | 'journal:TEXT'
        public static void ApplyEffect(GameState s, CaseFile c, DialogueTree tree, string fx, List<GameEvent> ev)
        {
            if (string.IsNullOrEmpty(fx)) return;
            if (fx.StartsWith("flag:"))
            {
                string f = fx.Substring(5);
                if (!s.HasFlag(f)) { s.SetFlag(f); ev.Add(GameEvent.Make(EventType.FlagSet, null, f)); }
                return;
            }
            if (fx.StartsWith("evidence:"))
            {
                string src = "the conversation";
                if (tree != null)
                {
                    var sus = FindSuspect(c, tree.suspectId);
                    if (sus != null) src = "questioning " + sus.name;
                }
                GrantEvidence(s, c, fx.Substring(9), src, ev);
                return;
            }
            if (fx.StartsWith("audio:"))
            {
                ev.Add(GameEvent.Make(EventType.PlayAudio, null, fx.Substring(6)));
                return;
            }
            if (fx.StartsWith("journal:"))
            {
                s.AddJournal(fx.Substring(8));
                return;
            }
            if (fx.StartsWith("mood:"))
            {
                var parts = fx.Substring(5).Split(':');
                if (parts.Length == 2)
                {
                    var sp = s.GetSuspect(parts[0]);
                    if (sp != null && sp.mood != parts[1])
                    {
                        sp.mood = parts[1];
                        ev.Add(GameEvent.Make(EventType.MoodChanged, null, parts[0], parts[1]));
                    }
                }
                return;
            }
            if (fx.StartsWith("trust:"))
            {
                var parts = fx.Substring(6).Split(':');
                if (parts.Length == 2)
                {
                    var sp = s.GetSuspect(parts[0]);
                    int delta = ParseInt(parts[1].Replace("+", ""));
                    if (sp != null && delta != 0)
                    {
                        int before = sp.trust;
                        sp.trust = Math.Max(0, Math.Min(100, sp.trust + delta));
                        int actualDelta = sp.trust - before;
                        if (actualDelta == 0) return;
                        ev.Add(GameEvent.Make(EventType.TrustChanged, null, parts[0], actualDelta.ToString()));
                        var spDef = FindSuspect(c, parts[0]);
                        string spName = spDef != null ? spDef.name : parts[0];
                        s.AddJournal(actualDelta >= 0
                            ? spName + " trusts you a little more."
                            : spName + " trusts you a little less.");
                    }
                }
                return;
            }
        }

        static bool IsLawyeredUp(GameState s, string suspectId)
        {
            return s != null && s.HasFlag(suspectId + "-lawyered-up");
        }

        // ---- Lookups ----------------------------------------------------------

        public static LocationDef FindLocation(CaseFile c, string id)
        {
            if (c.locations == null) return null;
            foreach (var l in c.locations) if (l.id == id) return l;
            return null;
        }

        public static HotspotDef FindHotspot(LocationDef loc, string id)
        {
            if (loc == null || loc.hotspots == null) return null;
            foreach (var h in loc.hotspots) if (h.id == id) return h;
            return null;
        }

        public static SuspectDef FindSuspect(CaseFile c, string id)
        {
            if (c.suspects == null) return null;
            foreach (var s2 in c.suspects) if (s2.id == id) return s2;
            return null;
        }

        public static EvidenceDef FindEvidence(CaseFile c, string id)
        {
            if (c.evidence == null) return null;
            foreach (var e in c.evidence) if (e.id == id) return e;
            return null;
        }

        public static DialogueTree FindTree(CaseFile c, string id)
        {
            if (c.dialogues == null) return null;
            foreach (var d in c.dialogues) if (d.id == id) return d;
            return null;
        }

        public static DialogueNode FindNode(DialogueTree tree, string id)
        {
            if (tree == null || tree.nodes == null || string.IsNullOrEmpty(id)) return null;
            foreach (var n in tree.nodes) if (n.id == id) return n;
            return null;
        }

        public static Epilogue FindEpilogue(CaseFile c, string id)
        {
            if (c.epilogues == null) return null;
            foreach (var e in c.epilogues) if (e.id == id) return e;
            return null;
        }
    }
}
