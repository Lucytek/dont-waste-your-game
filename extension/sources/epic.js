// Giochi gratis dell'Epic Games Store, dall'elenco usato dal negozio stesso.
import { download } from "./http.js";

const LIST_URL =
  "https://store-site-backend-static.ak.epicgames.com/freeGamesPromotions?locale=it&country=IT&allowCountries=IT";
const STORE_URL = "https://store.epicgames.com/it";

export const epic = {
  name: "Epic Games",
  official: true,
  fetchGames: async (now) => parseEpic(JSON.parse(await download(LIST_URL)), now),
};

export function parseEpic(data, now) {
  return data.data.Catalog.searchStore.elements.flatMap((element) => {
    const endsAt = findFreePromotionEnd(element, now);
    return endsAt ? [toGame(element, endsAt)] : [];
  });
}

/** Fine della promozione gratuita in corso, o undefined se il gioco ora non è gratis. */
function findFreePromotionEnd(element, now) {
  return (element.promotions?.promotionalOffers ?? [])
    .flatMap((group) => group.promotionalOffers)
    // Epic indica la percentuale da pagare: 0 vuol dire gratis.
    .filter((offer) => offer.discountSetting.discountPercentage === 0)
    .map((offer) => ({ start: Date.parse(offer.startDate), end: Date.parse(offer.endDate) }))
    .find(({ start, end }) => start <= now && now < end)?.end;
}

function toGame(element, endsAt) {
  const price = element.price?.totalPrice?.fmtPrice?.originalPrice;
  return {
    title: element.title,
    store: "Epic Games",
    url: buildUrl(element),
    imageUrl: findImage(element),
    // Durante gli eventi natalizi Epic dichiara 0 come prezzo pieno: meglio non mostrarlo.
    originalPrice: price && price !== "0" ? price : null,
    endsAt,
  };
}

function buildUrl(element) {
  const mappings = [...(element.offerMappings ?? []), ...(element.catalogNs?.mappings ?? [])];
  const slugs = [element.productSlug, ...mappings.map((mapping) => mapping.pageSlug)];
  // Epic scrive "[]" quando il nome della pagina manca e a volte aggiunge "/home" in coda.
  const slug = slugs.find((value) => value && value !== "[]")?.replace("/home", "");
  if (!slug) return `${STORE_URL}/free-games`;

  const isBundle = element.categories?.some((category) => category.path === "bundles");
  return `${STORE_URL}/${isBundle ? "bundles" : "p"}/${slug}`;
}

function findImage(element) {
  const images = element.keyImages ?? [];
  const wide = images.find((image) => ["OfferImageWide", "DieselStoreFrontWide"].includes(image.type));
  return (wide ?? images[0])?.url ?? null;
}
