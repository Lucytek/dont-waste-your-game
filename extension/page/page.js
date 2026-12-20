// La stessa pagina serve per il riquadro dell'icona e per la scheda aperta dalla notifica.
import { groupByLauncher } from "../launchers.js";
import { getActiveGames } from "../offers.js";
import { readState } from "../state.js";
import { copyTemplate, createEnding, createGroup, createHero } from "./cards.js";
import { createLogo, findLogo } from "./logos.js";
import { formatDay, formatTime, linkText, summaryText } from "./text.js";

const STALE_AFTER_MS = 60 * 60 * 1000;
const MAX_ENDING_TODAY = 3;
const ALL = "Tutti";
const APP_LOGO = "../icons/logo.svg";

let selectedLauncher = ALL;
let showClaimed = false;

const byId = (id) => document.getElementById(id);
const isHome = () => selectedLauncher === ALL;
const onlyToClaim = (games) => games.filter((game) => !game.claimed);

function createLauncherButton(name, count) {
  const button = copyTemplate("launcher-template");
  button.prepend(createLogo(name, name === ALL ? APP_LOGO : findLogo(name)));
  button.querySelector(".name").textContent = name;
  button.querySelector(".count").textContent = count;
  button.setAttribute("aria-pressed", String(name === selectedLauncher));
  button.addEventListener("click", async () => {
    selectedLauncher = name;
    await render();
    // I pulsanti sono stati ricreati: chi usa la tastiera deve restare su quello scelto.
    byId("launchers").querySelector('[aria-pressed="true"]').focus();
  });
  return button;
}

function renderLaunchers(groups, games) {
  byId("launchers").replaceChildren(
    createLauncherButton(ALL, onlyToClaim(games).length),
    ...groups.map((group) => createLauncherButton(group.name, onlyToClaim(group.games).length)),
  );
}

/** Mette in cima il primo gioco a scadere e gli altri all'ultimo giorno. I giochi arrivano già ordinati. */
function renderHighlights(games, now) {
  const [hero, ...others] = isHome() ? onlyToClaim(games) : [];
  byId("hero").replaceChildren(...(hero ? [createHero(hero, now)] : []));

  const ending = others.filter((game) => game.lastDay).slice(0, MAX_ENDING_TODAY);
  byId("ending").hidden = ending.length === 0;
  byId("ending-games").replaceChildren(...ending.map(createEnding));
}

function renderGroups(groups) {
  const visible = groups
    .map((group) => ({ ...group, games: showClaimed ? group.games : onlyToClaim(group.games) }))
    .filter((group) => group.games.length > 0);
  byId("groups").replaceChildren(...visible.map((group) => createGroup(group, isHome())));
  byId("empty").hidden = visible.length > 0;
}

function renderClaimedButton(claimedCount) {
  byId("show-claimed").hidden = claimedCount === 0;
  byId("show-claimed").textContent =
    showClaimed ? "Nascondi quelli già presi" : `Mostra quelli già presi (${claimedCount})`;
}

async function render() {
  const now = Date.now();
  const state = await readState();
  const games = getActiveGames(state, now);
  const groups = groupByLauncher(games);
  if (!groups.some((group) => group.name === selectedLauncher)) selectedLauncher = ALL;
  const selected = groups.filter((group) => isHome() || group.name === selectedLauncher);

  byId("heading").textContent = isHome() ? `Gratis oggi, ${formatDay(now)}` : selectedLauncher;
  byId("summary").textContent = summaryText(selected.flatMap((group) => group.games), state.lastUpdate);
  renderLaunchers(groups, games);
  renderHighlights(games, now);
  renderGroups(selected);
  renderClaimedButton(games.length - onlyToClaim(games).length);
  byId("updated").textContent = state.lastUpdate ? `Ultimo controllo alle ${formatTime(state.lastUpdate)}.` : "";
  byId("linked").textContent = state.linked === null ? "" : linkText(state.linked);
}

async function checkNow() {
  const button = byId("check");
  button.disabled = true;
  button.textContent = "Controllo…";
  const before = (await readState()).lastUpdate;
  await chrome.runtime.sendMessage("check");
  const failed = (await readState()).lastUpdate === before;
  button.disabled = false;
  button.textContent = "Aggiorna";
  if (failed) byId("summary").textContent = "I negozi non rispondono. Controlla la connessione.";
}

byId("show-claimed").addEventListener("click", () => {
  showClaimed = !showClaimed;
  render();
});
byId("check").addEventListener("click", checkNow);
chrome.storage.onChanged.addListener(render);
// Tornando sulla scheda si ritrova ciò che nel frattempo è stato segnato nel programma.
window.addEventListener("focus", () => chrome.runtime.sendMessage("sync"));

await render();
const { lastUpdate } = await readState();
// Il controllo dei negozi comprende già la sincronizzazione.
if (!lastUpdate || Date.now() - lastUpdate > STALE_AFTER_MS) await checkNow();
else await chrome.runtime.sendMessage("sync");
