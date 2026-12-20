// Logo di ogni launcher. I marchi appartengono ai rispettivi proprietari.

// Inizio del nome del launcher e file in icons/launchers.
const LOGOS = [
  ["epic games", "epic.svg"],
  ["steam", "steam.svg"],
  ["gog", "gog.svg"],
  ["itch.io", "itch.svg"],
  ["xbox", "xbox.svg"],
  ["stove", "stove.png"],
  ["ubisoft", "ubisoft.svg"],
  ["ea ", "ea.svg"],
  ["battle.net", "battlenet.svg"],
];

export function findLogo(launcher) {
  const name = `${launcher.toLowerCase()} `;
  const file = LOGOS.find(([start]) => name.startsWith(start))?.[1];
  return file ? `../icons/launchers/${file}` : null;
}

/** Immagine del logo, o l'iniziale del launcher se il logo non c'è. Il nome è sempre scritto accanto. */
export function createLogo(launcher, url = findLogo(launcher)) {
  const logo = document.createElement(url ? "img" : "span");
  logo.className = "logo";
  if (url) {
    logo.src = url;
    logo.alt = "";
  } else {
    logo.textContent = launcher.charAt(0).toUpperCase();
    logo.setAttribute("aria-hidden", "true");
  }
  return logo;
}
