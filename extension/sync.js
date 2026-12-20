// Scambia i giochi già presi con il programma per Windows, se è installato.
import { receiveClaims, readState, saveState } from "./state.js";

const PROGRAM = "com.lucytek.dont_waste_your_game";

let lastSync = Promise.resolve();

/** Le richieste si mettono in fila: l'ultima deve vedere anche i clic arrivati durante la precedente. */
export function syncClaims() {
  lastSync = lastSync.then(exchange);
  return lastSync;
}

async function exchange() {
  try {
    const { claims } = await readState();
    // Il browser avvia il programma senza finestra, che risponde con l'elenco unito e si chiude.
    const answer = await chrome.runtime.sendNativeMessage(PROGRAM, { claims });
    await receiveClaims(answer.claims);
    await saveState({ linked: true });
  } catch (error) {
    // Il programma non c'è o è stato spostato: l'estensione continua da sola.
    console.warn("Sincronizzazione non riuscita:", error.message);
    await saveState({ linked: false });
  }
}
