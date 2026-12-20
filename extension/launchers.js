// Nomi dei launcher, ordine in cui compaiono e divisione dei giochi.

const OTHER = "Altri";

// Sempre visibili, anche nei giorni in cui non regalano niente.
const MAIN = ["Epic Games", "Steam", "GOG"];

/** Uniforma i nomi usati dalle raccolte di offerte. */
export function normalizeLauncher(name) {
  const trimmed = (name ?? "").trim();
  const lower = trimmed.toLowerCase();
  if (!lower) return OTHER;
  if (lower.startsWith("epic")) return "Epic Games";
  if (lower.startsWith("itch")) return "itch.io";
  if (lower === "steam") return "Steam";
  if (lower === "gog" || lower === "gog.com") return "GOG";
  return trimmed;
}

/** Divide i giochi per launcher: prima i principali, poi gli altri in ordine alfabetico. */
export function groupByLauncher(games) {
  const names = [...new Set([...MAIN, ...games.map((game) => game.store)])].sort(compareLaunchers);
  return names.map((name) => ({ name, games: games.filter((game) => game.store === name) }));
}

function compareLaunchers(a, b) {
  return rank(a) - rank(b) || a.localeCompare(b);
}

function rank(name) {
  if (name === OTHER) return MAIN.length + 1;
  return MAIN.includes(name) ? MAIN.indexOf(name) : MAIN.length;
}
