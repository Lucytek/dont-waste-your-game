// Testi mostrati nella pagina: date, scadenze e riepiloghi.

const MINUTE_MS = 60_000;

export const formatTime = (time) =>
  new Date(time).toLocaleTimeString("it-IT", { hour: "2-digit", minute: "2-digit" });

export const formatDay = (time) =>
  new Date(time).toLocaleDateString("it-IT", { weekday: "long", day: "numeric", month: "long" });

export function formatDeadline(game) {
  if (!game.endsAt) return "Scadenza non dichiarata";
  return game.lastDay ? `Scade oggi alle ${formatTime(game.endsAt)}` : `Fino a ${formatDay(game.endsAt)}`;
}

/** Scadenza con il tempo rimasto, solo per l'ultimo giorno. */
export const formatDeadlineWithTimeLeft = (game, now) =>
  game.lastDay ? `${formatDeadline(game)}, ${timeLeft(game.endsAt - now)}` : formatDeadline(game);

export function timeLeft(milliseconds) {
  const minutes = Math.floor(milliseconds / MINUTE_MS);
  if (minutes >= 120) return `mancano ${Math.floor(minutes / 60)} ore`;
  if (minutes >= 60) return "manca poco più di un'ora";
  return minutes >= 2 ? `mancano ${minutes} minuti` : "sta per finire";
}

/** Titolo del riquadro in evidenza. */
export function heroLabel(game) {
  if (game.lastDay) return "Da prendere subito";
  return game.endsAt ? "Il primo a scadere" : "In evidenza";
}

export const linkText = (linked) =>
  linked
    ? "I giochi già presi sono sincronizzati con il programma per Windows."
    : "Per sincronizzare i giochi già presi con il programma per Windows, aprilo una volta.";

export const countText = (count) => (count === 1 ? "1 gioco" : `${count} giochi`);

export function summaryText(games, lastUpdate) {
  const toClaim = games.filter((game) => !game.claimed);
  if (!lastUpdate) return "Controllo i negozi…";
  if (toClaim.length === 0) return "Niente da riscattare per ora.";

  const total = `${countText(toClaim.length)} da riscattare`;
  const lastDay = toClaim.filter((game) => game.lastDay).length;
  if (lastDay === 0) return total;
  return lastDay === 1 ? `${total}, 1 scade oggi` : `${total}, ${lastDay} scadono oggi`;
}
