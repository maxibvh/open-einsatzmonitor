"use strict";

// ---------- Uhr ----------
const uhrzeit = document.getElementById("uhrzeit");
const datum = document.getElementById("datum");

function uhrAktualisieren() {
  const jetzt = new Date();
  uhrzeit.textContent = jetzt.toLocaleTimeString("de-AT");
  datum.textContent = jetzt.toLocaleDateString("de-AT", { weekday: "long", day: "numeric", month: "long", year: "numeric" });
}
uhrAktualisieren();
setInterval(uhrAktualisieren, 1000);

// ---------- Farben je Einsatzart ----------
function farbeFuer(art) {
  const a = (art || "").toLowerCase();
  if (a.includes("brandmelde")) return "var(--bma)";
  if (a.includes("brand")) return "var(--brand)";
  if (a.includes("techn")) return "var(--technisch)";
  if (a.includes("person")) return "var(--person)";
  return "var(--sonstige)";
}

// ---------- Liste ----------
const liste = document.getElementById("einsaetze");
const leer = document.getElementById("leer");
const anzahl = document.getElementById("anzahl");
const stand = document.getElementById("stand");

function element(tag, klasse, text) {
  const el = document.createElement(tag);
  if (klasse) el.className = klasse;
  if (text !== undefined) el.textContent = text; // textContent: kein HTML aus fremden Daten
  return el;
}

function anzeigen(daten) {
  const neueSchluessel = new Set(
    (daten.istErstabruf ? [] : daten.aenderungen)
      .filter(a => a.art === "Neu" || a.art === 0)
      .map(a => `${a.einsatz.quelleId}:${a.einsatz.externeId}`));

  liste.replaceChildren();
  for (const e of daten.aktive) {
    const li = element("li", "einsatz");
    li.style.setProperty("--farbe", farbeFuer(e.art));
    if (neueSchluessel.has(`${e.quelleId}:${e.externeId}`)) li.classList.add("neu");

    const kopf = element("div", "kopf");
    kopf.append(
      element("span", "badge", e.art),
      element("span", "stufe", `Stufe ${e.stufe}`),
      element("span", "zeit", new Date(e.beginn).toLocaleTimeString("de-AT", { hour: "2-digit", minute: "2-digit" })));

    li.append(kopf, element("div", "ort", e.ort));
    if (e.bezirk) li.append(element("div", "bezirk", `Bezirk ${e.bezirk}`));
    if (e.feuerwehren?.length) li.append(element("div", "ff", e.feuerwehren.join(" · ")));
    liste.append(li);
  }

  anzahl.textContent = daten.aktive.length;
  leer.hidden = daten.aktive.length > 0;
  stand.textContent = `Stand ${new Date(daten.zeitpunkt).toLocaleTimeString("de-AT")}`;
}

// ---------- Konfiguration & Karte ----------
async function konfigLaden() {
  const k = await (await fetch("api/konfig")).json();
  document.getElementById("titel").textContent = k.titel;
  document.title = k.titel;
  document.getElementById("quelle").textContent = `Quelle: ${k.quelle} · alle ${k.intervallSekunden} s · v${k.version}`;

  const karte = document.getElementById("karte");
  if (k.karteUrl) {
    karte.src = k.karteUrl;
  } else {
    karte.hidden = true;
    document.getElementById("karte-hinweis").hidden = false;
  }

  // Karte stündlich neu laden, damit sie im Dauerbetrieb nicht einschläft
  if (k.karteUrl) setInterval(() => { karte.src = k.karteUrl; }, 60 * 60 * 1000);
}

// ---------- Live-Verbindung ----------
const verbindung = document.getElementById("verbindung");

const hub = new signalR.HubConnectionBuilder()
  .withUrl("hub/einsaetze")
  .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
  .build();

hub.on("Aktualisierung", anzeigen);
hub.onreconnecting(() => verbindung.classList.remove("ok"));
hub.onreconnected(async () => { verbindung.classList.add("ok"); await ersterStand(); });

async function ersterStand() {
  try {
    const r = await fetch("api/einsaetze");
    if (r.status === 200) anzeigen(await r.json());
  } catch { /* Server noch nicht erreichbar */ }
}

async function starten() {
  try {
    await hub.start();
    verbindung.classList.add("ok");
    await ersterStand();
  } catch {
    verbindung.classList.remove("ok");
    setTimeout(starten, 5000);
  }
}

// Fallback: ohne Live-Verbindung alle 30 s per HTTP nachladen
setInterval(() => { if (hub.state !== signalR.HubConnectionState.Connected) ersterStand(); }, 30000);

konfigLaden();
ersterStand();
starten();
