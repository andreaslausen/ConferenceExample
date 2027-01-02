// Klickt den Ablauf des Benutzerhandbuchs im Browser durch und nimmt dabei alle Screenshots auf.
//
// Aufruf:     node user-guide/walkthrough.js <Ausgabeordner>
// Braucht:    Backend und Frontend laufen mit einer LEEREN Datenbank, und Playwright ist installiert
//             (in Claude-Code-Cloud-Sitzungen vorhanden, sonst: cd user-guide && npm install --no-save playwright
//             && npx playwright install chromium).
// Ergebnis:   Die Bilder landen im Ausgabeordner, nicht in screenshots/: erst vergleichen, dann übernehmen.
//
// Ändert sich in der Oberfläche eine Seite, eine Beschriftung oder der Ablauf, muss dieses Skript mitgeändert werden.
// Was das Handbuch über Fehlermeldungen und Sperren behauptet, prüft das Skript nicht.
const fs = require("fs");
const path = require("path");
const { chromium } = require("playwright");

const BASE = process.env.APP_URL || "http://localhost:5173";
const OUT = process.argv[2];
if (!OUT) {
  console.error("Aufruf: node user-guide/walkthrough.js <Ausgabeordner>");
  process.exit(2);
}

// ── Beispieldaten ────────────────────────────────────────────────────────────
// Die Konferenz findet im Mai statt, die Einreichungsfrist endet am 31.03. Beides muss in der Zukunft liegen.
const now = new Date();
const YEAR = now < new Date(now.getFullYear(), 2, 31) ? now.getFullYear() : now.getFullYear() + 1;
const DAY1 = `${YEAR}-05-18`;
const DAY2 = `${YEAR}-05-19`;
const NORD = `DevConf Nord ${YEAR}`;
const SUED = `DevConf Süd ${YEAR}`;

const PASSWORD = "Passwort1";
const EMAIL = {
  olivia: "olivia.organizer@example.com",
  sven: "sven.speaker@example.com",
  sophie: "sophie.speaker@example.com",
  mehmet: "mehmet.speaker@example.com",
};

const ES = "Event Sourcing in der Praxis";
const DDD = "Domain-Driven Design für Einsteiger";
const OUTBOX = "Outbox statt Hoffnung";
const SHORTCUTS = "Meine Lieblings-Shortcuts";
const FORMS = "Barrierefreie Formulare";
const GRID = "CSS Grid für Fortgeschrittene";

const SVEN_TALKS = [
  {
    title: ES,
    type: "Vortrag",
    abstract:
      "Was wir in drei Jahren Event Sourcing gelernt haben: Schnitt der Aggregate, Projektionen, Versionierung von Events und die Stolpersteine im Betrieb.",
    tags: "Architecture, CQRS",
    level: "Fortgeschritten",
    notes: "Ich brauche einen Beamer mit HDMI-Anschluss. Am 19.05. bin ich nur bis 15 Uhr da.",
  },
  { title: DDD, type: "Workshop", abstract: "Von der Fachsprache zum Aggregat: ein Workshop mit vielen Übungen.", tags: "DDD", level: "Einsteiger" },
  { title: OUTBOX, type: "Vortrag", abstract: "Wie Events sicher ankommen, auch wenn der Prozess dazwischen abstürzt.", tags: "Messaging", level: "Fortgeschritten" },
  { title: SHORTCUTS, type: "Lightning Talk", abstract: "Zehn Tastenkürzel, die mir jeden Tag Zeit sparen.", level: "Einsteiger" },
];
const MEHMET_TALKS = [
  { title: FORMS, type: "Vortrag", abstract: "Labels, Fehlermeldungen und Tastaturbedienung richtig umsetzen.", tags: "Web, Accessibility", level: "Einsteiger" },
  { title: GRID, type: "Vortrag", abstract: "Layouts, die ohne Hilfscontainer auskommen.", tags: "Web", level: "Experte" },
];

// ── Hilfsfunktionen ──────────────────────────────────────────────────────────
let browser;
const taken = new Set();

/** Ein neuer Browserkontext, auf Wunsch angemeldet. */
async function open(user, { viewport = { width: 1280, height: 800 }, scale = 2, mobile = false } = {}) {
  const context = await browser.newContext({
    viewport,
    deviceScaleFactor: scale,
    isMobile: mobile,
    locale: "de-DE",
    timezoneId: "Europe/Berlin",
  });
  const page = await context.newPage();
  page.setDefaultTimeout(15000);
  page.on("dialog", (dialog) => dialog.accept());
  if (user) {
    await go(page, "/login");
    await fillAccount(page, EMAIL[user]);
    await main(page).getByRole("button", { name: "Anmelden" }).click();
    await page.waitForURL((url) => url.pathname !== "/login");
  }
  return page;
}

const pause = (page, ms = 900) => page.waitForTimeout(ms);
const main = (page) => page.getByRole("main");
const button = (page, name) => page.getByRole("button", { name });
const dialog = (page) => page.getByRole("dialog");

async function settle(page) {
  await page.waitForLoadState("networkidle");
  await pause(page, 700);
}

async function go(page, route) {
  await page.goto(BASE + route);
  await settle(page);
}

/** viewportOnly: für Overlays und für Seiten, die sonst höher als das Fenster wären (min-h-screen). */
async function shot(page, name, { viewportOnly = false } = {}) {
  await pause(page, 500);
  await page.screenshot({ path: path.join(OUT, `${name}.png`), fullPage: !viewportOnly });
  taken.add(`${name}.png`);
  console.log(name);
}

async function fillAccount(page, email, password = PASSWORD) {
  await page.fill("input[type=email]", email);
  await page.fill("input[type=password]", password);
}

async function fillIds(page, values) {
  for (const [id, value] of Object.entries(values)) await page.fill(`#${id}`, value);
}

async function register(user, { organizer = false, picture } = {}) {
  const page = await open();
  await go(page, "/register");
  await fillAccount(page, EMAIL[user]);
  if (organizer) await page.getByText("Organizer", { exact: true }).click();
  await page.locator("h1").click(); // Fokus aus den Feldern nehmen
  if (picture) await shot(page, picture, { viewportOnly: true });
  await button(page, "Konto erstellen").click();
  await page.waitForURL((url) => url.pathname !== "/register"); // schlägt fehl, wenn die Datenbank nicht leer ist
  await settle(page);
  return page;
}

async function createConference(page, values, picture) {
  await go(page, "/organizer/conferences/new");
  await fillIds(page, values);
  if (picture) {
    await page.locator("h1").click();
    await shot(page, picture);
  }
  await button(page, "Erstellen").click();
  await page.waitForURL(/conferences\/(?!new)[^/]+$/);
  await settle(page);
  return page.url().split("/").pop();
}

async function addTalkType(page, name, minutes) {
  await page.getByLabel("Name des neuen Talk-Typs").fill(name);
  await page.getByLabel("Dauer in Minuten", { exact: true }).fill(minutes);
  await button(page, "Hinzufügen").click();
  await page.getByLabel(`Talk-Typ ${name} löschen`).waitFor();
}

async function addRoom(page, name, seats) {
  await page.getByLabel("Name des neuen Raums").fill(name);
  await page.getByLabel("Kapazität des neuen Raums").fill(seats);
  await button(page, "Hinzufügen").click();
  await page.getByLabel(`Raum ${name} löschen`).waitFor();
}

/** Wechselt den Konferenzstatus über "Weiter zu …" und wartet auf den neuen Status. */
async function advance(page, status) {
  await button(page, `Weiter zu "${status}"`).click();
  await page.getByText(`Status auf "${status}" gesetzt.`, { exact: true }).waitFor();
  await pause(page);
}

async function fillProfile(page, values, link) {
  await go(page, "/profile");
  await fillIds(page, values);
  if (link) {
    await button(page, "Link hinzufügen").click();
    await page.getByLabel("Weiterer Link 1").fill(link);
  }
}

async function saveProfile(page) {
  await button(page, "Speichern").click();
  await page.getByRole("heading", { name: "Profil bearbeiten" }).waitFor();
  await pause(page);
}

async function createTalk(page, talk, pictures = {}) {
  await go(page, "/my-talks/new");
  await fillIds(page, { title: talk.title, abstract: talk.abstract });
  if (talk.tags) await page.fill("#tags", talk.tags);
  await page.selectOption("#language", { label: "Deutsch" });
  await page.selectOption("#level", { label: talk.level });
  if (talk.notes) await page.fill("#organizerNotes", talk.notes);
  if (pictures.form) await shot(page, pictures.form);
  await button(page, "Talk anlegen").click();
  await page.waitForURL(/my-talks$/);
  await settle(page);
}

async function openTalk(page, title) {
  await go(page, "/my-talks");
  await main(page).getByRole("link", { name: title, exact: true }).click();
  await settle(page);
  return new URL(page.url()).pathname;
}

async function submitTalk(page, talk, conference, pictures = {}) {
  const route = await openTalk(page, talk.title);
  await go(page, `${route}/submit`);
  await page.selectOption("#conference", { label: conference });
  const option = page.locator("#talkType option").filter({ hasText: talk.type });
  await option.waitFor({ state: "attached" });
  await page.selectOption("#talkType", await option.getAttribute("value"));
  if (pictures.form) await shot(page, pictures.form);
  await button(page, "Einreichen").click();
  await page.waitForURL((url) => !url.pathname.endsWith("/submit"));
  await pause(page);
  if (pictures.result) await shot(page, pictures.result);
}

async function addSlot(page, day, from, to) {
  await fillIds(page, { "slot-day": day, "slot-from": from, "slot-to": to });
  await button(page, "Zeitslot hinzufügen").click();
  await pause(page);
}

/** Zieht einen Talk in die Zelle (Zeile = Zeitslot, Spalte = Raum), mit der Maus wie ein Mensch. */
async function drag(page, title, row, column, during) {
  const from = await button(page, `Talk ${title} verschieben`).boundingBox();
  const to = await page.locator("tbody tr").nth(row).locator("td, th").nth(column + 1).boundingBox();
  await page.mouse.move(from.x + 30, from.y + 12);
  await page.mouse.down();
  await page.mouse.move(from.x + 45, from.y + 20, { steps: 3 });
  await page.mouse.move(to.x + to.width / 2, to.y + to.height / 2, { steps: 12 });
  if (during) await during();
  await page.mouse.up();
  await pause(page, 1200);
}

// ── Ablauf ───────────────────────────────────────────────────────────────────
// Die Reihenfolge zählt: Jedes Bild zeigt den Stand, den die Schritte davor aufgebaut haben.
async function walkThrough() {
  // Organizer: Konferenz vorbereiten
  const olivia = await register("olivia", { organizer: true, picture: "02-registrierung-organizer" });
  await go(olivia, "/organizer/conferences");
  await shot(olivia, "03-organizer-konferenzliste-leer");

  const nord = await createConference(
    olivia,
    { name: NORD, start: DAY1, end: DAY2, locationName: "Kulturwerk Hamburg", street: "Hafenstraße 12", postalCode: "20457", city: "Hamburg", state: "Hamburg", country: "Deutschland" },
    "04-konferenz-erstellen",
  );
  const manage = `/organizer/conferences/${nord}`;
  await shot(olivia, "05-konferenz-uebersicht-entwurf");

  await go(olivia, `${manage}/talk-types`);
  await addTalkType(olivia, "Vortrag", "45");
  await addTalkType(olivia, "Workshop", "120");
  await addTalkType(olivia, "Lightning Talk", "10");
  await pause(olivia, 6000); // Meldungen ausblenden lassen
  await shot(olivia, "06-talk-typen");

  await go(olivia, `${manage}/rooms`);
  for (const [name, seats] of [["Saal Elbe", "300"], ["Saal Alster", "120"], ["Raum Speicher", "40"], ["Foyer", ""]]) {
    await addRoom(olivia, name, seats);
  }
  await pause(olivia, 6000);
  await shot(olivia, "07-raeume");

  await go(olivia, `${manage}/edit`);
  await fillIds(olivia, {
    description: "Zwei Tage Softwarearchitektur, Backend und Web in Hamburg – mit Vorträgen, Workshops und Lightning Talks.",
    website: "https://devconf-nord.example.org",
    submissionDeadline: `${YEAR}-03-31T23:59`,
    speakerNotes: "Wir freuen uns über Praxisberichte. Bitte beschreibe im Abstract, was das Publikum mitnimmt.",
  });
  await button(olivia, "Speichern").click();
  await olivia.waitForURL(/conferences\/[^/]+$/);
  await go(olivia, `${manage}/edit`);
  await olivia.locator("#end").focus();
  await shot(olivia, "42-konferenz-bearbeiten");
  await olivia.fill("#end", `${YEAR}-05-17`);
  await olivia.locator("#end").focus();
  await shot(olivia, "43-konferenz-bearbeiten-fehler");

  await go(olivia, manage);
  await advance(olivia, "Call for Speakers");
  await shot(olivia, "08-call-for-speakers-geoeffnet");

  const sued = await createConference(olivia, { name: SUED });
  await go(olivia, "/organizer/conferences");
  await shot(olivia, "41-organizer-konferenzliste");

  // Besucher und Anmeldung
  const visitor = await open();
  await go(visitor, "/");
  await shot(visitor, "09-oeffentliche-konferenzliste");
  await go(visitor, "/login");
  await shot(visitor, "19-login", { viewportOnly: true });
  await fillAccount(visitor, EMAIL.sven, "Falsches1");
  await main(visitor).getByRole("button", { name: "Anmelden" }).click();
  await visitor.getByText("E-Mail oder Passwort ungültig.").waitFor();
  await shot(visitor, "40-login-fehler", { viewportOnly: true });

  // Speaker: Profil, Talk, Co-Speaker, Einreichen
  const sven = await register("sven", { picture: "10-registrierung-speaker" });
  await fillProfile(
    sven,
    { firstName: "Sven", lastName: "Sommer", biography: "Softwarearchitekt aus Hamburg. Baut seit zehn Jahren ereignisbasierte Systeme.", company: "Nordlicht Software", website: "https://sven-sommer.example.org" },
    "https://github.com/example-sven",
  );
  await shot(sven, "11-speaker-profil-anlegen");
  await saveProfile(sven);
  await shot(sven, "12-speaker-profil-gespeichert");
  await go(sven, "/my-talks");
  await shot(sven, "13-meine-talks-leer");
  const [es, ...otherTalks] = SVEN_TALKS;
  await createTalk(sven, es, { form: "14-talk-anlegen" });
  await pause(sven, 6000);
  await shot(sven, "15-meine-talks-mit-entwurf");

  const sophie = await register("sophie");
  await fillProfile(sophie, { firstName: "Sophie", lastName: "Berger", biography: "Entwicklerin und Trainerin für Domain-Driven Design.", company: "Berger Training" });
  await saveProfile(sophie);

  await openTalk(sven, ES);
  await sven.fill("#co-speaker-search", "Soph");
  const invite = sven.getByLabel("Sophie Berger als Co-Speaker einladen");
  await invite.waitFor();
  await shot(sven, "20-co-speaker-suche");
  await invite.click();
  await sven.getByText("Einladung offen").waitFor();
  await shot(sven, "21-co-speaker-hinzugefuegt");
  await go(sophie, "/my-talks");
  await shot(sophie, "21a-einladung-annehmen");
  await button(sophie, `Einladung zu „${ES}“ annehmen`).click();
  await pause(sophie, 1500);

  await submitTalk(sven, es, NORD, { form: "16-talk-einreichen", result: "17-nach-einreichung" });
  for (const talk of otherTalks) {
    await createTalk(sven, talk);
    await submitTalk(sven, talk, NORD);
  }
  await go(sven, "/my-talks");
  await shot(sven, "18-meine-talks-eingereicht");

  const mehmet = await register("mehmet");
  await fillProfile(mehmet, { firstName: "Mehmet", lastName: "Kaya", biography: "Frontend-Entwickler mit Schwerpunkt Barrierefreiheit." });
  await saveProfile(mehmet);
  for (const talk of MEHMET_TALKS) {
    await createTalk(mehmet, talk);
    await submitTalk(mehmet, talk, NORD);
  }

  // Organizer: Einreichungen entscheiden
  await go(olivia, `${manage}/proposals`);
  await shot(olivia, "22-einreichungen-uebersicht");
  const openDetails = async (title) => {
    await olivia.locator("tbody tr").filter({ hasText: title }).locator("td").first().click();
    await dialog(olivia).waitFor();
  };
  const rate = async (stars, comment) => {
    await dialog(olivia).getByRole("button", { name: `${stars} Sterne` }).click();
    if (comment) await dialog(olivia).locator("#review-comment").fill(comment);
    await dialog(olivia).getByRole("button", { name: "Bewertung speichern" }).click();
    await pause(olivia);
  };
  const closeDetails = () => dialog(olivia).getByRole("button", { name: "Schließen" }).click();

  await openDetails(ES);
  await shot(olivia, "22a-einreichung-details", { viewportOnly: true });
  await rate(5, "Starker Praxisbezug, unbedingt ins Programm.");
  await shot(olivia, "22b-interne-bewertung", { viewportOnly: true });
  await closeDetails();
  for (const [title, stars] of [[DDD, 4], [FORMS, 4], [GRID, 2]]) {
    await openDetails(title);
    await rate(stars);
    await closeDetails();
  }
  for (const title of [ES, DDD, OUTBOX, FORMS]) {
    await button(olivia, `${title} annehmen`).click();
    await pause(olivia);
  }
  await pause(olivia, 6000);
  await button(olivia, `${GRID} auf die Warteliste setzen`).click();
  await pause(olivia);
  await button(olivia, `${SHORTCUTS} ablehnen`).click();
  await olivia.fill("#rejection-reason", "Für das Programm zu wenig Tiefe – bitte reiche gern etwas Ausführlicheres ein.");
  await shot(olivia, "23-einreichung-ablehnen", { viewportOnly: true });
  await dialog(olivia).getByRole("button", { name: "Ablehnen" }).click();
  await pause(olivia);
  await go(olivia, `${manage}/proposals`);
  await shot(olivia, "24-einreichungen-entschieden");

  await go(visitor, `/conferences/${nord}`);
  await shot(visitor, "29-programm-nicht-veroeffentlicht");
  await go(olivia, manage);
  await advance(olivia, "Call for Speakers geschlossen");
  await shot(olivia, "30-call-for-speakers-geschlossen");

  // Speaker: Entscheidung sehen
  await go(sven, "/my-talks");
  await shot(sven, "31-meine-talks-nach-entscheidung");
  await main(sven).getByRole("link", { name: SHORTCUTS }).click();
  await settle(sven);
  await shot(sven, "31a-ablehnung-mit-begruendung");
  await go(mehmet, `${await openTalk(mehmet, FORMS)}/submit`);
  await shot(mehmet, "32-einreichen-nach-cfs-ende");

  // Organizer: Zeit- und Raumplan
  const schedule = `${manage}/schedule`;
  await go(olivia, schedule);
  await shot(olivia, "25-zeitplan-leer");
  for (const [day, from, to] of [[DAY1, "09:00", "10:00"], [DAY1, "10:00", "11:00"], [DAY1, "11:00", "13:00"], [DAY2, "09:00", "10:00"], [DAY2, "10:00", "10:05"]]) {
    await addSlot(olivia, day, from, to);
  }
  await go(olivia, schedule);
  await shot(olivia, "25a-zeitplan-mit-zeitslots");
  await drag(olivia, ES, 0, 0, () => shot(olivia, "27-zeitplan-drag"));
  await go(olivia, schedule);
  await drag(olivia, FORMS, 0, 0); // belegt: wird abgelehnt
  await olivia.getByText("Einplanen fehlgeschlagen.", { exact: true }).waitFor();
  await shot(olivia, "26-zeitplan-doppelbelegung-abgelehnt");
  await go(olivia, schedule);
  await drag(olivia, FORMS, 1, 0);
  await drag(olivia, DDD, 2, 2);
  await drag(olivia, OUTBOX, 3, 0);
  await go(olivia, schedule);
  await shot(olivia, "28-zeitplan-nach-drop");

  await go(sven, "/my-talks"); // Neuigkeiten als gesehen markieren
  await openTalk(sven, ES);
  await shot(sven, "33-talk-angenommen-speaker-sicht");

  // Organizer: Veröffentlichen
  await go(olivia, manage);
  await shot(olivia, "34-vor-veroeffentlichung");
  await advance(olivia, "Programm veröffentlicht");
  await shot(olivia, "35-programm-veroeffentlicht");

  // Eine zweite veröffentlichte Konferenz für die öffentliche Liste
  await go(olivia, `/organizer/conferences/${sued}/edit`);
  await fillIds(olivia, { start: `${YEAR}-09-07`, end: `${YEAR}-09-07`, locationName: "Werksviertel", street: "Atelierstraße 1", city: "München", state: "Bayern", postalCode: "81671", country: "Deutschland" });
  await button(olivia, "Speichern").click();
  await olivia.waitForURL(/conferences\/[^/]+$/);
  await go(olivia, `/organizer/conferences/${sued}/talk-types`);
  await addTalkType(olivia, "Vortrag", "45");
  await go(olivia, `/organizer/conferences/${sued}/rooms`);
  await addRoom(olivia, "Halle 1", "");
  await go(olivia, `/organizer/conferences/${sued}`);
  await advance(olivia, "Call for Speakers");
  await submitTalk(mehmet, MEHMET_TALKS[1], SUED);
  await go(olivia, `/organizer/conferences/${sued}/proposals`);
  await button(olivia, `${GRID} annehmen`).click();
  await pause(olivia);
  await go(olivia, `/organizer/conferences/${sued}/schedule`);
  await addSlot(olivia, `${YEAR}-09-07`, "09:00", "10:00");
  await go(olivia, `/organizer/conferences/${sued}/schedule`);
  await drag(olivia, GRID, 0, 0);
  await go(olivia, `/organizer/conferences/${sued}`);
  await advance(olivia, "Call for Speakers geschlossen");
  await advance(olivia, "Programm veröffentlicht");

  // Besucher: Programm
  await go(visitor, "/");
  await shot(visitor, "36-oeffentliche-liste-veroeffentlicht");
  await go(visitor, `/conferences/${nord}`);
  await shot(visitor, "37-oeffentliches-programm");
  await main(visitor).getByText(ES).click();
  await dialog(visitor).waitFor();
  await shot(visitor, "37a-programm-talk-details", { viewportOnly: true });

  const phone = await open(null, { viewport: { width: 390, height: 844 }, scale: 3, mobile: true });
  await go(phone, `/conferences/${nord}`);
  await main(phone)
    .getByText("Zwei Tage")
    .evaluate((element) => window.scrollTo(0, element.getBoundingClientRect().top + window.scrollY - 20));
  await shot(phone, "44-programm-mobil", { viewportOnly: true });

  // Zugriffsschutz
  const stranger = await open();
  await go(stranger, "/organizer/conferences");
  await shot(stranger, "38-login-erforderlich", { viewportOnly: true });
  await go(sven, "/organizer/conferences");
  await shot(sven, "39-kein-zugriff", { viewportOnly: true });
}

/** Jedes Bild, das das Handbuch zeigt, muss auch aufgenommen worden sein, und umgekehrt. */
function compareWithGuide() {
  const guide = fs.readFileSync(path.join(__dirname, "Benutzerhandbuch.md"), "utf8");
  const used = new Set([...guide.matchAll(/\]\(screenshots\/([^)]+)\)/g)].map((match) => match[1]));
  const missing = [...used].filter((name) => !taken.has(name));
  const extra = [...taken].filter((name) => !used.has(name));
  if (missing.length) console.error(`Im Handbuch, aber nicht aufgenommen: ${missing.join(", ")}`);
  if (extra.length) console.error(`Aufgenommen, aber nicht im Handbuch: ${extra.join(", ")}`);
  if (missing.length || extra.length) process.exitCode = 1;
  console.log(`${taken.size} Bilder in ${OUT}`);
}

(async () => {
  fs.mkdirSync(OUT, { recursive: true });
  // Ohne diese Variablen zeigen Datums- und Zeitfelder das US-Format, trotz locale "de-DE".
  browser = await chromium.launch({
    env: { ...process.env, LANG: "de_DE.UTF-8", LANGUAGE: "de_DE", LC_ALL: "de_DE.UTF-8" },
  });
  try {
    await walkThrough();
    compareWithGuide();
  } catch (error) {
    console.error(error.message);
    const page = browser.contexts().at(-1)?.pages().at(-1);
    if (page) {
      await page.screenshot({ path: path.join(OUT, "_fehler.png") });
      console.error(`Stand beim Abbruch: ${page.url()} (${path.join(OUT, "_fehler.png")})`);
    }
    process.exitCode = 1;
  } finally {
    await browser.close();
  }
})();
