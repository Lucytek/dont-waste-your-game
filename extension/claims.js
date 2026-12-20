// Regole dei giochi già presi. Ogni scelta ricorda quando è stata fatta: { claimed, changedAt }.
// Le stesse regole sono nel programma per Windows, in ClaimStore.cs.

export const isClaimed = (claims, key) => claims[key]?.claimed === true;

export function changeClaim(claims, key, claimed, now) {
  // Anche con due clic nello stesso istante, o l'orologio spostato indietro, vale l'ultimo.
  const changedAt = Math.max(now, (claims[key]?.changedAt ?? 0) + 1);
  return { ...claims, [key]: { claimed, changedAt } };
}

/** Unisce due elenchi tenendo per ogni gioco la scelta più recente. */
export function mergeClaims(ours, theirs) {
  const merged = { ...ours };
  for (const [key, claim] of Object.entries(theirs)) {
    if (!merged[key] || isNewer(claim, merged[key])) merged[key] = claim;
  }
  return merged;
}

/** A parità di orario il gioco resta preso. */
const isNewer = (a, b) => a.changedAt > b.changedAt || (a.changedAt === b.changedAt && a.claimed && !b.claimed);
