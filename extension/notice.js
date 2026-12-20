// Decide quando avvisare e cosa scrivere nella notifica.

const MAX_NAMES = 3;
const DAY_STARTS_AT = 6;

/** Il giorno comincia alle 6: chi gioca dopo mezzanotte non riceve un secondo avviso. */
export function notificationDay(now) {
  const date = new Date(now);
  date.setHours(date.getHours() - DAY_STARTS_AT);
  return date.toDateString();
}

/** Si avvisa una volta al giorno, e di nuovo solo se compare un gioco nuovo. */
export function shouldNotify(games, notified, now) {
  if (games.length === 0) return false;
  if (notified.day !== notificationDay(now)) return true;
  return games.some((game) => !notified.keys.includes(game.key));
}

export function buildNotice(games) {
  // Se qualcosa scade oggi la notifica parla di quello: il resto può aspettare.
  const lastDay = games.filter((game) => game.lastDay);
  return lastDay.length > 0
    ? { title: lastDayTitle(lastDay.length), message: describe(lastDay, games.length) }
    : { title: availableTitle(games.length), message: describe(games, games.length) };
}

const lastDayTitle = (count) =>
  count === 1 ? "1 gioco gratis scade oggi" : `${count} giochi gratis scadono oggi`;

const availableTitle = (count) =>
  count === 1 ? "1 gioco gratis da riscattare" : `${count} giochi gratis da riscattare`;

function describe(games, total) {
  const named = games.slice(0, MAX_NAMES);
  const names = named.map((game) => `${game.title} (${game.store})`).join(", ");
  const others = total - named.length;
  if (others === 0) return names;
  return others === 1 ? `${names} e un altro gioco` : `${names} e altri ${others} giochi`;
}
