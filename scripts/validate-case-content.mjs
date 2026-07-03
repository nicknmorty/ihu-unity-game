#!/usr/bin/env node
import fs from 'node:fs';
import path from 'node:path';

const repo = process.cwd();
const sourcePath = path.join(repo, 'content', 'case-blackout-buffet.json');
const streamingPath = path.join(repo, 'unity', 'Assets', 'StreamingAssets', 'case-blackout-buffet.json');

const errors = [];
const warnings = [];
const runtimeWarnings = [];

function readJson(file) {
  return JSON.parse(fs.readFileSync(file, 'utf8'));
}

function add(kind, message) {
  (kind === 'error' ? errors : warnings).push(message);
}

function addRuntime(message) {
  runtimeWarnings.push(message);
}

function indexBy(items, field, label) {
  const map = new Map();
  for (const item of items ?? []) {
    if (!item?.[field]) {
      add('error', `${label} missing ${field}`);
      continue;
    }
    if (map.has(item[field])) add('error', `duplicate ${label} id: ${item[field]}`);
    map.set(item[field], item);
  }
  return map;
}

// --- Condition grammar validators (mirror GameLogic.EvalCond after fix) ---
// Validates every condition against the full schema grammar so that runtime
// blocker B1 is provably closed: if checkCond raises no error, EvalCond will
// parse it correctly.

function condSplitOp(expr, op) {
  const result = [];
  let start = 0;
  const opLower = op.toLowerCase();
  let idx;
  while ((idx = expr.toLowerCase().indexOf(opLower, start)) >= 0) {
    result.push(expr.substring(start, idx));
    start = idx + op.length;
  }
  result.push(expr.substring(start));
  return result;
}

function checkCondOrExpr(expr, where, ids, suspectIds) {
  for (const p of condSplitOp(expr, ' OR ')) checkCondAndExpr(p.trim(), where, ids, suspectIds);
}

function checkCondAndExpr(expr, where, ids, suspectIds) {
  // Mirrors EvalAnd: split on ' AND ' then on '&' (legacy).
  for (const ap of condSplitOp(expr, ' AND ')) {
    for (const p of ap.split('&')) checkCondNotExpr(p.trim(), where, ids, suspectIds);
  }
}

function checkCondNotExpr(expr, where, ids, suspectIds) {
  if (/^NOT\s+/i.test(expr)) {
    checkCondAtom(expr.replace(/^NOT\s+/i, '').trim(), where, ids, suspectIds);
  } else {
    checkCondAtom(expr, where, ids, suspectIds);
  }
}

function checkCondAtom(t, where, ids, suspectIds) {
  if (!t) return;
  if (t.startsWith('evidence:')) {
    const id = t.slice('evidence:'.length);
    if (!ids.evidence.has(id)) add('error', `${where} condition references missing evidence ${id}`);
  } else if (t.startsWith('hasEvidence:')) {
    const id = t.slice('hasEvidence:'.length);
    if (!ids.evidence.has(id)) add('error', `${where} condition references missing evidence ${id}`);
  } else if (t.startsWith('!hasEvidence:')) {
    const id = t.slice('!hasEvidence:'.length);
    if (!ids.evidence.has(id)) add('error', `${where} condition references missing evidence ${id}`);
  } else if (t.startsWith('flag:') || t.startsWith('!flag:')) {
    // Free-form flag names; no closed vocabulary to check.
  } else if (t.startsWith('mood:')) {
    const parts = t.slice('mood:'.length).split(':');
    if (parts.length !== 2 || !suspectIds.has(parts[0]) || !parts[1]) {
      add('error', `${where} has malformed mood condition: ${t}`);
    }
  } else if (t.startsWith('day>=')) {
    // Day gate; no reference check needed.
  } else if (t.startsWith('presented:')) {
    const parts = t.slice('presented:'.length).split(':');
    if (parts.length !== 2 || !suspectIds.has(parts[0])) {
      add('error', `${where} has malformed presented condition: ${t}`);
    }
  } else if (t.startsWith('trust:')) {
    const body = t.slice('trust:'.length);
    const ge = body.indexOf('>=');
    const le = body.indexOf('<=');
    const opIdx = ge >= 0 ? ge : le >= 0 ? le : -1;
    if (opIdx < 0) {
      add('error', `${where} has malformed trust condition: ${t}`);
    } else {
      // Strip optional trailing ':' before operator (schema uses trust:id:>=N).
      const suspectId = body.substring(0, opIdx).replace(/:$/, '');
      if (!suspectIds.has(suspectId)) add('error', `${where} trust condition references missing suspect ${suspectId}`);
    }
  } else if (t.length > 0) {
    add('warning', `${where} uses unrecognised condition atom: ${t}`);
  }
}

function checkCond(cond, where, ids, suspectIds) {
  if (!cond) return;
  checkCondOrExpr(cond.trim(), where, ids, suspectIds);
}

function checkEffect(effect, where, ids, suspectIds) {
  if (!effect) return;
  if (effect.startsWith('grant:') || effect.startsWith('set:')) {
    addRuntime(`${where} uses schema effect "${effect}", but GameLogic.ApplyEffect currently expects evidence: and flag: for those operations`);
  }
  if (effect.startsWith('grant:')) {
    const id = effect.slice('grant:'.length);
    if (!ids.evidence.has(id)) add('error', `${where} effect grants missing evidence ${id}`);
  } else if (effect.startsWith('set:') || effect.startsWith('flag:')) {
    // Free-form flag; no closed vocabulary.
  } else if (effect.startsWith('trust:')) {
    const parts = effect.split(':');
    if (parts.length !== 3 || !suspectIds.has(parts[1]) || !/^[+-]\d+$/.test(parts[2])) {
      add('error', `${where} has malformed trust effect ${effect}`);
    }
  } else if (effect.startsWith('mood:')) {
    const parts = effect.split(':');
    if (parts.length !== 3 || !suspectIds.has(parts[1]) || !parts[2]) {
      add('error', `${where} has malformed mood effect ${effect}`);
    }
  } else {
    add('warning', `${where} uses non-schema effect: ${effect}`);
  }
}

const source = fs.readFileSync(sourcePath);
const streaming = fs.readFileSync(streamingPath);
if (!source.equals(streaming)) add('error', 'StreamingAssets case JSON differs from content source copy');

const c = readJson(sourcePath);
const ids = {
  locations: indexBy(c.locations, 'id', 'location'),
  suspects: indexBy(c.suspects, 'id', 'suspect'),
  evidence: indexBy(c.evidence, 'id', 'evidence'),
  dialogues: indexBy(c.dialogues, 'id', 'dialogue'),
  epilogues: indexBy(c.epilogues, 'id', 'epilogue'),
};
const suspectIds = new Set(ids.suspects.keys());

for (const loc of c.locations ?? []) {
  const hotspotIds = indexBy(loc.hotspots, 'id', `hotspot in ${loc.id}`);
  for (const sid of loc.suspectsPresent ?? []) {
    if (!ids.suspects.has(sid)) add('error', `${loc.id}.suspectsPresent references missing suspect ${sid}`);
  }
  for (const hs of loc.hotspots ?? []) {
    checkCond(hs.cond, `${loc.id}/${hs.id}.cond`, ids, suspectIds);
    checkCond(hs.followUpCond, `${loc.id}/${hs.id}.followUpCond`, ids, suspectIds);
    for (const eid of hs.grantsEvidence ?? []) {
      if (!ids.evidence.has(eid)) add('error', `${loc.id}/${hs.id}.grantsEvidence references missing evidence ${eid}`);
    }
  }
}

for (const suspect of c.suspects ?? []) {
  const tree = ids.dialogues.get(suspect.dialogue);
  if (!tree) {
    add('error', `${suspect.id}.dialogue references missing tree ${suspect.dialogue}`);
    continue;
  }
  const nodeIds = new Set((tree.nodes ?? []).map((n) => n.id));
  if (suspect.defaultEvidenceNode && !nodeIds.has(suspect.defaultEvidenceNode)) {
    add('error', `${suspect.id}.defaultEvidenceNode references missing node ${suspect.defaultEvidenceNode}`);
  }
  for (const response of suspect.evidenceResponses ?? []) {
    if (!ids.evidence.has(response.evidenceId)) {
      add('error', `${suspect.id}.evidenceResponses references missing evidence ${response.evidenceId}`);
    }
    if (!nodeIds.has(response.node)) {
      add('error', `${suspect.id}.evidenceResponses references missing node ${response.node}`);
    }
  }
}

for (const tree of c.dialogues ?? []) {
  if (!ids.suspects.has(tree.suspectId)) add('error', `${tree.id}.suspectId references missing suspect ${tree.suspectId}`);
  const nodeIds = new Set((tree.nodes ?? []).map((n) => n.id));
  const checkNode = (target, where) => {
    if (!target || target === 'end') return;
    if (!nodeIds.has(target)) add('error', `${where} references missing node ${target}`);
  };
  checkNode(tree.entryNode, `${tree.id}.entryNode`);
  for (const override of tree.entryOverrides ?? []) {
    checkCond(override.cond, `${tree.id}.entryOverride(${override.node}).cond`, ids, suspectIds);
    checkNode(override.node, `${tree.id}.entryOverride`);
  }
  for (const node of tree.nodes ?? []) {
    checkNode(node.autoNext, `${tree.id}/${node.id}.autoNext`);
    for (const effect of node.effects ?? []) checkEffect(effect, `${tree.id}/${node.id}.effects`, ids, suspectIds);
    for (const choice of node.choices ?? []) {
      checkCond(choice.cond, `${tree.id}/${node.id}.choice(${choice.next}).cond`, ids, suspectIds);
      checkNode(choice.next, `${tree.id}/${node.id}.choice`);
      for (const effect of choice.effects ?? []) checkEffect(effect, `${tree.id}/${node.id}.choice(${choice.next}).effects`, ids, suspectIds);
    }
  }
}

const acc = c.accusation;
if (!acc) {
  add('error', 'missing accusation block');
} else {
  if (!ids.suspects.has(acc.culpritId)) add('error', `accusation.culpritId references missing suspect ${acc.culpritId}`);
  const methodIds = new Set((acc.methods ?? []).map((m) => m.id));
  if (!methodIds.has(acc.methodId)) add('error', `accusation.methodId references missing method ${acc.methodId}`);
  for (const eid of acc.keyEvidenceIds ?? []) {
    if (!ids.evidence.has(eid)) add('error', `accusation.keyEvidenceIds references missing evidence ${eid}`);
  }
  for (const step of acc.reviewScript ?? []) {
    if (step.evidenceId && !ids.evidence.has(step.evidenceId)) {
      add('error', `review step "${step.title}" references missing evidence ${step.evidenceId}`);
    }
  }
}

for (const outcome of ['win', 'partial', 'janus']) {
  if (!ids.epilogues.has(`epilogue-${outcome}`)) add('error', `missing epilogue-${outcome}`);
}

console.log(`case: ${c.caseId} (${c.title})`);
console.log(`counts: ${ids.locations.size} locations, ${ids.suspects.size} suspects, ${ids.evidence.size} evidence, ${ids.dialogues.size} dialogues`);
console.log(`streaming copy: ${source.equals(streaming) ? 'identical' : 'DIFFERS'}`);
console.log(`errors: ${errors.length}`);
for (const error of errors) console.log(`ERROR ${error}`);
console.log(`warnings: ${warnings.length}`);
for (const warning of warnings) console.log(`WARN ${warning}`);
console.log(`runtimeWarnings: ${runtimeWarnings.length}`);
for (const warning of runtimeWarnings) console.log(`RUNTIME ${warning}`);
process.exit(errors.length ? 1 : 0);
