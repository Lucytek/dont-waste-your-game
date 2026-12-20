// Parte con il browser, controlla i negozi ogni ora e mostra la notifica.
import { getActiveGames, mergeResults } from "./offers.js";
import { buildNotice, notificationDay, shouldNotify } from "./notice.js";
import { readState, saveState } from "./state.js";
import { sources } from "./sources/index.js";
import { syncClaims } from "./sync.js";

const HOURLY = "hourly";
const RETRY = "retry";
const NOTIFICATION_ID = "free-games";

let runningCheck = null;

chrome.runtime.onInstalled.addListener(start);
chrome.runtime.onStartup.addListener(start);
chrome.alarms.onAlarm.addListener(checkOnce);
chrome.storage.onChanged.addListener((changes) => {
  if (changes.claims) updateBadge();
});
chrome.notifications.onClicked.addListener((id) => {
  chrome.notifications.clear(id);
  chrome.tabs.create({ url: "page/page.html" });
});
chrome.runtime.onMessage.addListener((message, sender, reply) => {
  const action = { check: checkOnce, sync: syncClaims }[message];
  if (!action) return false;
  action().then(() => reply());
  return true; // La risposta arriva più tardi.
});

async function start() {
  // I negozi cambiano offerta all'ora esatta: si controlla due minuti dopo.
  const nextHour = new Date();
  nextHour.setHours(nextHour.getHours() + 1, 2, 0, 0);
  await chrome.alarms.create(HOURLY, { when: nextHour.getTime(), periodInMinutes: 60 });
  await checkOnce();
}

// All'avvio possono arrivare più richieste insieme: ne basta una, o la notifica sarebbe doppia.
function checkOnce() {
  runningCheck ??= check().finally(() => (runningCheck = null));
  return runningCheck;
}

async function check() {
  // Prima della notifica: non deve parlare di giochi già presi nel programma.
  await syncClaims();
  const results = await fetchAll();
  if (results.length === 0) {
    // Nessuna risposta: probabilmente la rete non è ancora pronta.
    await chrome.alarms.create(RETRY, { delayInMinutes: 1 });
    return;
  }

  const { results: merged, officialEnds, lastUpdate } = mergeResults(await readState(), results, Date.now());
  // Non si riscrive "claims": potrebbe annullare un clic fatto durante il controllo.
  await saveState({ results: merged, officialEnds, lastUpdate });
  await updateBadge();
  await notifyIfNeeded();
}

async function fetchAll() {
  const answers = await Promise.allSettled(
    sources.map(async (source) => ({
      name: source.name,
      official: source.official,
      games: await source.fetchGames(Date.now()),
    })),
  );
  answers.filter((answer) => answer.status === "rejected").forEach((answer) => console.warn(answer.reason));
  return answers.filter((answer) => answer.status === "fulfilled").map((answer) => answer.value);
}

async function notifyIfNeeded() {
  const now = Date.now();
  const state = await readState();
  const games = getActiveGames(state, now).filter((game) => !game.claimed);
  if (!shouldNotify(games, state.notified, now)) return;

  await chrome.notifications.create(NOTIFICATION_ID, {
    type: "basic",
    iconUrl: chrome.runtime.getURL("icons/128.png"),
    ...buildNotice(games),
  });
  await saveState({ notified: { day: notificationDay(now), keys: games.map((game) => game.key) } });
}

/** Mostra sull'icona quanti giochi restano da riscattare. */
async function updateBadge() {
  const games = getActiveGames(await readState(), Date.now()).filter((game) => !game.claimed);
  await chrome.action.setBadgeBackgroundColor({ color: "#0b6b57" });
  await chrome.action.setBadgeTextColor({ color: "#ffffff" });
  await chrome.action.setBadgeText({ text: games.length > 0 ? String(games.length) : "" });
}
