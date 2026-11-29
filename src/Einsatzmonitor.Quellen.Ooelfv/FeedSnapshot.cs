using System;
using System.Collections.Generic;

namespace Einsatzmonitor.Quellen.Ooelfv;

public sealed class FeedSnapshot
{
	public string Bereich = "";

	public DateTimeOffset? Stand;

	public int AnzahlEinsaetze;

	public int AnzahlFeuerwehren;

	public List<EinsatzDaten> Einsaetze = new List<EinsatzDaten>();

	/// <summary>Einträge, die nicht gelesen werden konnten (übersprungen).</summary>
	public List<string> Fehler = new List<string>();
}
