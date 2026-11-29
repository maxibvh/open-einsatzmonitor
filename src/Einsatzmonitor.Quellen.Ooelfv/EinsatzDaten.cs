using System;
using System.Collections.Generic;

namespace Einsatzmonitor.Quellen.Ooelfv;

public sealed class EinsatzDaten
{
	public string Id = "";

	public string Art = "";

	public string Typ = "";

	public string Subtyp = "";

	public string EinsatzOrt = "";

	public string Gemeinde = "";

	public string Strasse = "";

	public string AdresseStandard = "";

	public int? BezirkId;

	public string BezirkName = "";

	public int Alarmstufe;

	public string Status = "";

	public DateTimeOffset? Start;

	public DateTimeOffset? Ende;

	public double? Lat;

	public double? Lng;

	public List<FeuerwehrInfo> Feuerwehren = new List<FeuerwehrInfo>();

	public int AnzahlFeuerwehren;

	public string Kategorie => Art switch
	{
		"BRAND" => "BRAND", 
		"TEE" => "TEE", 
		"SELBST" => "SELBST", 
		_ => "SONSTIGE", 
	};

	public bool IstLaufend
	{
		get
		{
			if (string.IsNullOrWhiteSpace(Status))
			{
				return !Ende.HasValue;
			}
			return string.Equals(Status.Trim(), "offen", StringComparison.OrdinalIgnoreCase);
		}
	}
}
