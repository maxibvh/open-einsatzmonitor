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
  if (a.includes("selbst")) return "var(--selbst)";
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
    kopf.append(element("span", "badge", e.art));
    if (e.stufe) kopf.append(element("span", "stufe", `AS ${e.stufe}`));
    kopf.append(element("span", "zeit", new Date(e.beginn).toLocaleTimeString("de-AT", { hour: "2-digit", minute: "2-digit" })));
    li.append(kopf);

    // Typ · Subtyp (Subtyp nur, wenn er etwas Neues sagt)
    const typ = [e.typ, e.subtyp && e.subtyp !== e.typ ? e.subtyp : null].filter(Boolean).join(" · ");
    if (typ) li.append(element("div", "typ", typ));

    li.append(element("div", "ort", e.ort));
    const zeile2 = [e.strasse, e.bezirk ? `Bezirk ${e.bezirk}` : null].filter(Boolean).join(" · ");
    if (zeile2) li.append(element("div", "bezirk", zeile2));
    if (e.feuerwehren?.length) li.append(element("div", "ff", e.feuerwehren.join(" · ")));
    liste.append(li);
  }

  anzahl.textContent = daten.aktive.length;
  leer.hidden = daten.aktive.length > 0;
  stand.textContent = `Stand ${new Date(daten.zeitpunkt).toLocaleTimeString("de-AT")}`;
  karteNeuLaden();
}

// ---------- Konfiguration & Karte ----------
const karte = document.getElementById("karte");
let karteAktiv = false;

// Das Bild kommt vom eigenen Server (zwischengespeichert), nicht direkt vom OÖLFV.
function karteNeuLaden() {
  if (karteAktiv) karte.src = `api/karte?t=${Date.now()}`;
}

async function konfigLaden() {
  const k = await (await fetch("api/konfig")).json();
  document.getElementById("titel").textContent = k.titel;
  document.title = k.titel;
  document.getElementById("quelle").textContent = `Quelle: ${k.quelle} · alle ${k.intervallSekunden} s · v${k.version}`;

  karteAktiv = k.karte;
  karte.hidden = !k.karte;
  document.getElementById("karte-hinweis").hidden = k.karte;
  karteNeuLaden();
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
