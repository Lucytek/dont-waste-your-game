// Giochi di Steam a pagamento scontati del 100%, letti dalla ricerca del negozio.
import { download } from "./http.js";

// category1=998 limita la ricerca ai giochi, escludendo DLC e pacchetti.
const SEARCH_URL =
  "https://store.steampowered.com/search/results/?query&start=0&count=50" +
  "&maxprice=free&specials=1&category1=998&infinite=1&cc=IT&l=italian";

// A chi non ha effettuato l'accesso Steam mostra gli orari della sua sede.
const STEAM_TIME_ZONE = "America/Los_Angeles";
const HOUR_MS = 3_600_000;
const MONTHS = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

export const steam = {
  name: "Steam",
  official: true,
  async fetchGames(now) {
    const games = parseSteamSearch(JSON.parse(await download(SEARCH_URL)).results_html);
    return Promise.all(games.map((game) => addPageDetails(game, now)));
  },
};

export function parseSteamSearch(html) {
  const rows = html.match(/<a href="https:\/\/store\.steampowered\.com\/app\/.*?<\/a>/gs) ?? [];
  return rows
    // La ricerca include anche sconti parziali: contano solo quelli al 100%.
    .filter((row) => row.includes('data-discount="100"'))
    .map((row) => ({
      title: find(row, /class="title">([^<]+)</),
      store: "Steam",
      url: find(row, /<a href="([^"?]+)/),
      imageUrl: find(row, /<img src="([^"]+)"/),
      originalPrice: find(row, /discount_original_price">([^<]+)</),
      endsAt: null,
    }));
}

/** Legge "Free to keep when you get it before 20 Dec @ 8:00am", che non riporta l'anno. */
export function parseSteamEnd(html, now) {
  const match = html.match(/get it before (\d{1,2}) ([A-Z][a-z]{2}) @ (\d{1,2}):(\d{2})([ap])m/);
  if (!match) return null;

  const [, day, month, hour, minute, half] = match;
  const hour24 = (Number(hour) % 12) + (half === "p" ? 12 : 0);
  const inYear = (year) =>
    steamTimeToUtc(Date.UTC(year, MONTHS.indexOf(month), Number(day), hour24, Number(minute)));

  const year = new Date(now).getUTCFullYear();
  const end = inYear(year);
  return end < now - 24 * HOUR_MS ? inYear(year + 1) : end;
}

/** La ricerca dà solo miniature: la copertina grande è nella pagina del gioco. */
export const parseSteamImage = (html) => find(html, /<meta property="og:image" content="([^"]+)"/);

async function addPageDetails(game, now) {
  try {
    const page = await download(`${game.url}?l=english&cc=IT`);
    return { ...game, endsAt: parseSteamEnd(page, now), imageUrl: parseSteamImage(page) ?? game.imageUrl };
  } catch {
    // Meglio mostrare il gioco senza scadenza che perderlo.
    return game;
  }
}

/** Riceve l'ora di Steam scritta come se fosse UTC e restituisce il momento esatto. */
function steamTimeToUtc(wallClock) {
  // La sede è 8 ore indietro d'inverno e 7 d'estate: si sceglie quella che torna.
  const winter = wallClock + 8 * HOUR_MS;
  const summer = wallClock + 7 * HOUR_MS;
  return steamHour(summer) === new Date(wallClock).getUTCHours() ? summer : winter;
}

const steamHour = (time) =>
  Number(new Intl.DateTimeFormat("en-US", { timeZone: STEAM_TIME_ZONE, hour: "numeric", hourCycle: "h23" }).format(time));

function find(text, pattern) {
  const value = text.match(pattern)?.[1];
  return value ? decodeHtml(value) : null;
}

const ENTITIES = { amp: "&", lt: "<", gt: ">", quot: '"', apos: "'" };

// Qui non c'è una pagina web, quindi manca il lettore HTML del browser.
const decodeHtml = (text) =>
  text
    .replace(/&#(\d+);/g, (_, code) => String.fromCodePoint(Number(code)))
    .replace(/&(amp|lt|gt|quot|apos);/g, (_, name) => ENTITIES[name]);
