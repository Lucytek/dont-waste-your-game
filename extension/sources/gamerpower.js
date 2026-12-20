// Raccolta di GamerPower.com: copre GOG, itch.io e gli altri negozi senza un elenco proprio.
import { normalizeLauncher } from "../launchers.js";
import { download } from "./http.js";

const LIST_URL = "https://www.gamerpower.com/api/giveaways?platform=pc&type=game";

// Senza scadenza dichiarata si mostra solo ciò che è recente: il resto è gratis da mesi.
const MAX_AGE_WITHOUT_END_MS = 7 * 24 * 3_600_000;

export const gamerPower = {
  name: "GamerPower",
  official: false,
  fetchGames: async (now) => parseGamerPower(JSON.parse(await download(LIST_URL)), now),
};

export function parseGamerPower(data, now) {
  // Quando non ci sono offerte GamerPower risponde con un oggetto invece che con un elenco.
  if (!Array.isArray(data)) return [];
  return data.filter((giveaway) => giveaway.status === "Active" && isCurrent(giveaway, now)).map(toGame);
}

function isCurrent(giveaway, now) {
  if (endOfDay(giveaway.end_date)) return true;
  const published = endOfDay(giveaway.published_date);
  return published !== null && now - published <= MAX_AGE_WITHOUT_END_MS;
}

function toGame(giveaway) {
  // Esempio: "Circle Empires (GOG) Giveaway" oppure "Dwarven Realms (Steam) Key Giveaway".
  const match = giveaway.title.match(/^(.+?)\s*(?:\(([^()]+)\))?\s*(?:Key\s+)?Giveaway$/i);
  return {
    title: match?.[1] ?? giveaway.title,
    store: normalizeLauncher(match?.[2]),
    url: giveaway.open_giveaway_url,
    imageUrl: giveaway.image,
    originalPrice: giveaway.worth === "N/A" ? null : giveaway.worth,
    endsAt: endOfDay(giveaway.end_date),
  };
}

/** GamerPower conosce solo il giorno (l'ora è sempre 23:59), quindi vale fino a mezzanotte. */
function endOfDay(text) {
  const match = text.match(/^(\d{4})-(\d{2})-(\d{2})/);
  return match ? new Date(Number(match[1]), Number(match[2]) - 1, Number(match[3]), 23, 59, 59).getTime() : null;
}
