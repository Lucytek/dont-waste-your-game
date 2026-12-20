// Test delle regole: si eseguono aprendo tests.html da un server locale (vedi README).
import { changeClaim, mergeClaims } from "../extension/claims.js";
import { groupByLauncher, normalizeLauncher } from "../extension/launchers.js";
import { getActiveGames, mergeResults } from "../extension/offers.js";
import { buildNotice, notificationDay, shouldNotify } from "../extension/notice.js";
import { parseEpic } from "../extension/sources/epic.js";
import { parseSteamEnd, parseSteamImage, parseSteamSearch } from "../extension/sources/steam.js";
import { parseGamerPower } from "../extension/sources/gamerpower.js";
import { findLogo } from "../extension/page/logos.js";
import { formatDeadlineWithTimeLeft, heroLabel, summaryText, timeLeft } from "../extension/page/text.js";

const NOW = new Date(2026, 11, 20, 12, 0).getTime();
const HOUR = 3_600_000;
const EMPTY = { results: {}, officialEnds: {}, claims: {} };

const game = (title, endsAt = null, url = "https://example.test") => ({ title, store: "Epic Games", url, endsAt });
const official = (...games) => ({ name: "Epic", official: true, games });
const collected = (...games) => ({ name: "GamerPower", official: false, games });

const epicGame = (title, discountPercentage, startDate, endDate) => ({
  title,
  productSlug: "[]",
  offerMappings: [{ pageSlug: `${title.toLowerCase()}-123` }],
  promotions: {
    promotionalOffers: [{ promotionalOffers: [{ startDate, endDate, discountSetting: { discountPercentage } }] }],
  },
});

const steamRow = (id, title, discount) => `
  <a href="https://store.steampowered.com/app/${id}/X/?snr=1"><img src="https://example.test/i.jpg">
  <span class="title">${title}</span>
  <div data-discount="${discount}"><div class="discount_original_price">1,69€</div></div></a>`;

const giveaway = (title, published_date, end_date) => ({
  title,
  published_date,
  end_date,
  status: "Active",
  worth: "$8.99",
  image: "",
  open_giveaway_url: "https://example.test",
});

const tests = {
  "Epic: solo promozioni gratuite e in corso"() {
    const elements = [
      epicGame("Gratis", 0, "2026-12-19T16:00:00Z", "2026-12-21T16:00:00Z"),
      epicGame("Scontato", 50, "2026-12-19T16:00:00Z", "2026-12-21T16:00:00Z"),
      epicGame("Futuro", 0, "2026-12-22T16:00:00Z", "2026-12-23T16:00:00Z"),
      { title: "Nessuna promozione", promotions: null },
    ];
    const games = parseEpic({ data: { Catalog: { searchStore: { elements } } } }, NOW);
    equal(games.map((found) => found.url), ["https://store.epicgames.com/it/p/gratis-123"]);
  },

  "Steam: ignora gli sconti parziali"() {
    const [found, ...others] = parseSteamSearch(steamRow(1, "Pagato", 80) + steamRow(2, "Gratis &amp; Bello", 100));
    equal(others, []);
    equal([found.title, found.url, found.originalPrice],
      ["Gratis & Bello", "https://store.steampowered.com/app/2/X/", "1,69€"]);
  },

  "Steam: scadenza con ora solare, legale e cambio d'anno"() {
    const end = (text, now) => new Date(parseSteamEnd(`get it before ${text}.`, now)).toISOString();
    equal(end("20 Dec @ 8:00am", NOW), "2026-12-20T16:00:00.000Z");
    equal(end("2 Jan @ 12:30pm", NOW), "2027-01-02T20:30:00.000Z");
    equal(end("10 Jul @ 10:00am", Date.UTC(2026, 6, 9)), "2026-07-10T17:00:00.000Z");
    equal(parseSteamEnd("<html></html>", NOW), null);
  },

  "Steam: copertina grande dalla pagina del gioco"() {
    equal(parseSteamImage('<meta property="og:image" content="https://example.test/g.jpg?a=1&amp;b=2">'),
      "https://example.test/g.jpg?a=1&b=2");
    equal(parseSteamImage("<html></html>"), null);
  },

  "GamerPower: pulisce i titoli e tiene tutto l'ultimo giorno"() {
    const data = [giveaway("Circle Empires (GOG) Giveaway", "2026-12-18 09:14:15", "2026-12-21 23:59:00")];
    const [found] = parseGamerPower(data, NOW);
    equal([found.title, found.store, found.endsAt],
      ["Circle Empires", "GOG", new Date(2026, 11, 21, 23, 59, 59).getTime()]);
  },

  "GamerPower: senza scadenza solo offerte recenti"() {
    const data = [
      giveaway("Nuovo (Xbox) Giveaway", "2026-12-19 18:55:28", "N/A"),
      giveaway("Vecchio (Steam) Key Giveaway", "2026-07-16 13:15:06", "N/A"),
    ];
    equal(parseGamerPower(data, NOW).map((found) => found.title), ["Nuovo"]);
    equal(parseGamerPower({ status: 0 }, NOW), []);
  },

  "Doppioni: vince il negozio, la scadenza mancante arriva dall'altra fonte"() {
    const state = mergeResults(EMPTY, [
      collected(game("1000x Resist!", NOW + HOUR, "copia")),
      official(game("1000xRESIST", null, "ufficiale")),
    ], NOW);
    equal(getActiveGames(state, NOW).map((found) => [found.url, found.endsAt]), [["ufficiale", NOW + HOUR]]);
  },

  "Un'offerta finita nel negozio non ricompare da GamerPower"() {
    const first = mergeResults(EMPTY, [
      collected(game("Gioco", NOW + 11 * HOUR)),
      official(game("Gioco", NOW + 5 * HOUR)),
    ], NOW);
    const later = mergeResults(first, [official()], NOW + 6 * HOUR);
    equal(getActiveGames(later, NOW + 6 * HOUR), []);
  },

  "Se una fonte non risponde restano le offerte precedenti"() {
    const first = mergeResults(EMPTY, [collected(game("Gioco"))], NOW);
    equal(getActiveGames(mergeResults(first, [official()], NOW), NOW).length, 1);
  },

  "Ordine per scadenza, ultimo giorno e giochi già presi"() {
    const state = mergeResults(EMPTY, [
      official(game("Mai"), game("Anche mai"), game("Dopo", NOW + 48 * HOUR), game("Oggi", NOW + HOUR)),
    ], NOW);
    const games = getActiveGames({ ...state, claims: { "Epic Games:dopo": { claimed: true, changedAt: 1 } } }, NOW);
    equal(games.map((found) => [found.title, found.lastDay, found.claimed]), [
      ["Oggi", true, false],
      ["Dopo", false, true],
      ["Anche mai", false, false],
      ["Mai", false, false],
    ]);
  },

  "Giochi già presi: vince la scelta più recente"() {
    const claim = (claimed, changedAt) => ({ claimed, changedAt });
    equal(
      mergeClaims(
        { a: claim(true, 10), b: claim(true, 10), c: claim(false, 10) },
        { a: claim(false, 20), b: claim(false, 5), c: claim(true, 10), d: claim(true, 1) },
      ),
      { a: claim(false, 20), b: claim(true, 10), c: claim(true, 10), d: claim(true, 1) },
    );
    equal(changeClaim({ a: claim(true, NOW) }, "a", false, NOW), { a: claim(false, NOW + 1) });
  },

  "Notifica una volta al giorno, o se c'è un gioco nuovo"() {
    const notified = { day: notificationDay(NOW), keys: ["a"] };
    const oneInTheMorning = NOW + 13 * HOUR;
    equal(shouldNotify([{ key: "a" }], notified, NOW), false);
    equal(shouldNotify([{ key: "a" }, { key: "b" }], notified, NOW), true);
    equal(shouldNotify([{ key: "a" }], notified, oneInTheMorning), false);
    equal(shouldNotify([{ key: "a" }], notified, NOW + 20 * HOUR), true);
    equal(shouldNotify([], { day: null, keys: [] }, NOW), false);
  },

  "Divisione per launcher, con i principali sempre presenti"() {
    const games = ["Xbox", "Altri", "GOG", "Epic Games", "Epic Games"].map((store) => ({ store }));
    equal(groupByLauncher(games).map((group) => [group.name, group.games.length]),
      [["Epic Games", 2], ["Steam", 0], ["GOG", 1], ["Xbox", 1], ["Altri", 1]]);
  },

  "Nomi dei launcher uniformati"() {
    equal(["itchio", "Epic Games Store", "steam", " Stove ", undefined].map(normalizeLauncher),
      ["itch.io", "Epic Games", "Steam", "Stove", "Altri"]);
  },

  "Logo di ogni launcher, se disponibile"() {
    equal(["Epic Games", "EA", "EA App", "Early Games", "Altri"].map(findLogo),
      ["../icons/launchers/epic.svg", "../icons/launchers/ea.svg", "../icons/launchers/ea.svg", null, null]);
  },

  "Tempo rimasto, solo l'ultimo giorno"() {
    equal([5.5 * HOUR, 1.3 * HOUR, HOUR / 2, HOUR / 60].map(timeLeft),
      ["mancano 5 ore", "manca poco più di un'ora", "mancano 30 minuti", "sta per finire"]);
    equal(formatDeadlineWithTimeLeft({ endsAt: NOW + 5 * HOUR, lastDay: true }, NOW), "Scade oggi alle 17:00, mancano 5 ore");
    equal(formatDeadlineWithTimeLeft({ endsAt: NOW + 24 * HOUR, lastDay: false }, NOW), "Fino a lunedì 21 dicembre");
  },

  "Titolo del riquadro in evidenza e riepilogo"() {
    equal([{ endsAt: 1, lastDay: true }, { endsAt: 1 }, { endsAt: null }].map(heroLabel),
      ["Da prendere subito", "Il primo a scadere", "In evidenza"]);
    equal(summaryText([{ lastDay: true }, { claimed: true }], NOW), "1 gioco da riscattare, 1 scade oggi");
    equal(summaryText([{ claimed: true }], NOW), "Niente da riscattare per ora.");
  },

  "Testo della notifica"() {
    const named = (title, lastDay = false) => ({ title, store: "Steam", lastDay });
    equal(buildNotice([named("A", true), named("B"), named("C")]),
      { title: "1 gioco gratis scade oggi", message: "A (Steam) e altri 2 giochi" });
    equal(buildNotice([named("A"), named("B"), named("C"), named("D")]),
      { title: "4 giochi gratis da riscattare", message: "A (Steam), B (Steam), C (Steam) e un altro gioco" });
  },
};

function equal(actual, expected) {
  const [found, wanted] = [actual, expected].map((value) => JSON.stringify(value));
  if (found !== wanted) throw new Error(`ottenuto ${found}, atteso ${wanted}`);
}

function runTest([name, test]) {
  try {
    test();
    return `OK - ${name}`;
  } catch (error) {
    return `ERRORE - ${name}: ${error.message}`;
  }
}

for (const line of Object.entries(tests).map(runTest)) {
  const item = document.createElement("li");
  item.textContent = line;
  document.getElementById("results").append(item);
}
