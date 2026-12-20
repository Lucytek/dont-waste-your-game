// Costruisce i riquadri dei giochi a partire dai modelli in page.html.
import { setClaimed } from "../state.js";
import { createLogo } from "./logos.js";
import { countText, formatDeadline, formatDeadlineWithTimeLeft, heroLabel } from "./text.js";

export const copyTemplate = (id) => document.getElementById(id).content.firstElementChild.cloneNode(true);

/** Parti comuni alla scheda di un gioco e al riquadro in evidenza. */
function fillGame(element, game) {
  setImage(element, game);
  element.querySelector(".title").textContent = game.title;
  element.querySelector(".full-price").textContent = game.originalPrice ?? "";
  element.querySelector(".price").hidden = !game.originalPrice;

  const claim = element.querySelector(".claim");
  claim.href = game.url;
  claim.setAttribute("aria-label", `Riscatta ${game.title}`);

  const toggle = element.querySelector(".toggle");
  toggle.textContent = game.claimed ? "Non l'ho preso" : "Già preso";
  toggle.addEventListener("click", async () => {
    await setClaimed(game.key, !game.claimed);
    await chrome.runtime.sendMessage("sync");
  });
}

function setImage(element, game) {
  const image = element.querySelector(".cover");
  if (game.imageUrl) image.src = game.imageUrl;
}

export function createCard(game) {
  const card = copyTemplate("game-template");
  fillGame(card, game);
  card.querySelector(".deadline").textContent = formatDeadline(game);
  card.classList.toggle("claimed", game.claimed);
  card.classList.toggle("last-day", game.lastDay);
  return card;
}

/** Riquadro grande in cima alla pagina. */
export function createHero(game, now) {
  const hero = copyTemplate("hero-template");
  fillGame(hero, game);
  hero.querySelector(".label").textContent = heroLabel(game);
  hero.querySelector(".deadline").textContent = formatDeadlineWithTimeLeft(game, now);
  hero.querySelector(".launcher-name").textContent = game.store;
  hero.querySelector(".launcher-name").before(createLogo(game.store));
  return hero;
}

/** Riga compatta per gli altri giochi che scadono oggi. */
export function createEnding(game) {
  const item = copyTemplate("ending-template");
  setImage(item, game);
  item.querySelector(".title").textContent = game.title;
  item.querySelector(".deadline").textContent = formatDeadline(game);
  item.querySelector("a").href = game.url;
  item.querySelector("a").setAttribute("aria-label", `Riscatta ${game.title}. ${formatDeadline(game)}`);
  return item;
}

/** @param showName Falso quando il nome del launcher è già nel titolo della pagina. */
export function createGroup({ name, games }, showName) {
  const group = copyTemplate("group-template");
  group.querySelector(".name").textContent = name;
  group.querySelector(".name").before(createLogo(name));
  group.querySelector(".count").textContent = countText(games.length);
  group.querySelector("h2").hidden = !showName;
  group.querySelector("ul").append(...games.map(createCard));
  return group;
}
