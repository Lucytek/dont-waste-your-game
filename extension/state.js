// Dati conservati nel browser, sul PC dell'utente.
import { changeClaim, mergeClaims } from "./claims.js";

const EMPTY_STATE = {
  results: {}, // Ultima risposta di ogni fonte.
  officialEnds: {}, // Scadenze dichiarate dai negozi, per gioco.
  claims: {}, // Giochi già presi: vedi claims.js.
  linked: null, // Vero se l'ultima sincronizzazione con il programma è riuscita.
  lastUpdate: null,
  notified: { day: null, keys: [] }, // Ultima notifica mostrata.
};

export const readState = () => chrome.storage.local.get(EMPTY_STATE);

export const saveState = (changes) => chrome.storage.local.set(changes);

export const setClaimed = (key, claimed) =>
  updateClaims((claims) => changeClaim(claims, key, claimed, Date.now()));

export const receiveClaims = (received) => updateClaims((claims) => mergeClaims(claims, received));

/** Pagina e sincronizzazione possono scrivere insieme: si va uno alla volta, o un clic andrebbe perso. */
const updateClaims = (change) =>
  navigator.locks.request("claims", async () => {
    const { claims } = await readState();
    await saveState({ claims: change(claims) });
  });
