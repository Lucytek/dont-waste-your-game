// Unisce le offerte delle varie fonti: doppioni, scadenze e ordine.
import { isClaimed } from "./claims.js";

/** Riconosce lo stesso gioco anche se due fonti ne scrivono il titolo in modo diverso. Deve dare lo stesso
    risultato di FreeGame.Key nel programma per Windows, o la sincronizzazione non lo ritrova. */
const gameKey = (game) => `${game.store}:${game.title.toLowerCase().replace(/[^\p{L}\p{Nd}]/gu, "")}`;

/** Aggiorna le fonti che hanno risposto. Per le altre restano le offerte precedenti. */
export function mergeResults(state, results, now) {
  const next = {
    ...state,
    results: { ...state.results },
    officialEnds: { ...state.officialEnds },
    lastUpdate: now,
  };
  for (const { name, official, games } of results) {
    next.results[name] = { official, games };
    if (official) rememberEnds(next.officialEnds, games);
  }
  return next;
}

/** Offerte valide adesso, senza doppioni, a partire da quelle che scadono prima. */
export function getActiveGames(state, now) {
  return removeDuplicates(Object.values(state.results))
    .filter((game) => !isOver(game.endsAt, now) && !isOver(state.officialEnds[game.key], now))
    .map((game) => ({ ...game, claimed: isClaimed(state.claims, game.key), lastDay: isSameDay(game.endsAt, now) }))
    .sort((a, b) => compareEnds(a.endsAt, b.endsAt) || a.title.localeCompare(b.title));
}

// Le scadenze dei negozi servono anche dopo che il negozio ha tolto l'offerta,
// perché GamerPower conosce solo il giorno e la terrebbe visibile fino a mezzanotte.
function rememberEnds(ends, games) {
  for (const game of games) {
    if (game.endsAt) ends[gameKey(game)] = game.endsAt;
  }
}

function removeDuplicates(results) {
  const byKey = new Map();
  const officialFirst = [...results].sort((a, b) => Number(b.official) - Number(a.official));
  for (const game of officialFirst.flatMap((result) => result.games)) {
    const key = gameKey(game);
    const known = byKey.get(key);
    if (!known) byKey.set(key, { ...game, key });
    // Se il negozio non dice la scadenza, si usa quella dell'altra fonte.
    else known.endsAt ??= game.endsAt;
  }
  return [...byKey.values()];
}

/** Le offerte senza scadenza vanno in fondo. */
function compareEnds(a, b) {
  if (!a || !b) return Number(!a) - Number(!b);
  return a - b;
}

const isOver = (endsAt, now) => Boolean(endsAt) && endsAt <= now;

const isSameDay = (endsAt, now) =>
  Boolean(endsAt) && new Date(endsAt).toDateString() === new Date(now).toDateString();
