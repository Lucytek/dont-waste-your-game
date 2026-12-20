const TIMEOUT_MS = 30_000;

/** Scarica una pagina senza inviare i cookie: i negozi non vedono l'account dell'utente. */
export async function download(url) {
  const response = await fetch(url, {
    credentials: "omit",
    cache: "no-store",
    signal: AbortSignal.timeout(TIMEOUT_MS),
  });
  if (!response.ok) throw new Error(`${new URL(url).host} ha risposto ${response.status}`);
  return response.text();
}
