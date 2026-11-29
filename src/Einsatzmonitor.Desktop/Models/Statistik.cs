using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Einsatzmonitor.Desktop.Models;

public sealed class Statistik
{
	private static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-AT");

	public int Gesamt { get; private set; }

	public int Laufend { get; private set; }

	public int Feuerwehren { get; private set; }

	public double? DauerSchnitt { get; private set; }

	public List<ArtStatistik> Arten { get; } = new List<ArtStatistik>();

	public List<BezirkStatistik> Bezirke { get; } = new List<BezirkStatistik>();

	public List<GrundStatistik> Gruende { get; } = new List<GrundStatistik>();

	public static string FarbeVon(string kategorie)
	{
		return kategorie switch
		{
			"BRAND" => "Brush.Brand.Strong", 
			"TEE" => "Brush.Tee.Strong", 
			"SELBST" => "Brush.Selbst.Strong", 
			_ => "Brush.Sonst.Strong", 
		};
	}

	public static string Prozent(double anteil)
	{
		double num = anteil * 100.0;
		if (!(num > 0.0) || !(num < 1.0))
		{
			return Math.Round(num).ToString("0", De) + " %";
		}
		return num.ToString("0.0", De) + " %";
	}

	public static Statistik Berechnen(IReadOnlyCollection<Einsatz> alle, string? nurBezirk)
	{
		Statistik statistik = new Statistik();
		var list = (from e in alle
			group e by (!string.IsNullOrWhiteSpace(e.Daten.BezirkName)) ? e.Daten.BezirkName.Trim() : "Ohne Bezirksangabe" into g
			select new
			{
				Name = g.Key,
				Id = g.Select((Einsatz e) => e.BezirkId).FirstOrDefault((int? i) => i.HasValue),
				Anzahl = g.Count(),
				Brand = g.Count((Einsatz e) => e.Kategorie == "BRAND"),
				Technisch = g.Count((Einsatz e) => e.Kategorie == "TEE"),
				Sonstige = g.Count((Einsatz e) => e.Kategorie == "SONSTIGE"),
				Selbst = g.Count((Einsatz e) => e.Kategorie == "SELBST"),
				Feuerwehren = g.Sum((Einsatz e) => e.AnzahlFeuerwehren)
			} into g
			orderby g.Anzahl descending, g.Brand descending
			select g).ThenBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
		int hoechstwert = ((list.Count > 0) ? list[0].Anzahl : 0);
		int rang = 0;
		int num = -1;
		int num2 = 0;
		foreach (var item2 in list)
		{
			num2++;
			if (item2.Anzahl != num)
			{
				rang = num2;
			}
			num = item2.Anzahl;
			statistik.Bezirke.Add(new BezirkStatistik
			{
				Rang = rang,
				Id = item2.Id,
				Name = item2.Name,
				Anzahl = item2.Anzahl,
				Brand = item2.Brand,
				Technisch = item2.Technisch,
				Sonstige = item2.Sonstige,
				Selbststaendig = item2.Selbst,
				Feuerwehren = item2.Feuerwehren,
				Hoechstwert = hoechstwert,
				Anteil = ((alle.Count > 0) ? ((double)item2.Anzahl / (double)alle.Count) : 0.0)
			});
		}
		List<Einsatz> list2 = ((nurBezirk == null) ? alle.ToList() : alle.Where((Einsatz e) => string.Equals(string.IsNullOrWhiteSpace(e.Daten.BezirkName) ? "Ohne Bezirksangabe" : e.Daten.BezirkName.Trim(), nurBezirk, StringComparison.Ordinal)).ToList());
		statistik.Gesamt = list2.Count;
		statistik.Laufend = Enumerable.Count(list2, (Einsatz e) => e.IstLaufend);
		statistik.Feuerwehren = list2.Sum((Einsatz e) => e.AnzahlFeuerwehren);
		List<Einsatz> list3 = list2.Where((Einsatz e) => e.HatEnde && e.DauerMinuten > 0).ToList();
		statistik.DauerSchnitt = ((list3.Count > 0) ? new double?(list3.Average((Einsatz e) => e.DauerMinuten)) : ((double?)null));
		(string, string)[] array = new (string, string)[4]
		{
			("BRAND", "Brand"),
			("TEE", "Technisch"),
			("SONSTIGE", "Sonstige"),
			("SELBST", "Selbstständig")
		};
		for (int num3 = 0; num3 < array.Length; num3++)
		{
			(string, string) tuple = array[num3];
			string kat = tuple.Item1;
			string item = tuple.Item2;
			int num4 = Enumerable.Count(list2, (Einsatz e) => e.Kategorie == kat);
			statistik.Arten.Add(new ArtStatistik
			{
				Kategorie = kat,
				Bezeichnung = item,
				Anzahl = num4,
				Anteil = ((list2.Count > 0) ? ((double)num4 / (double)list2.Count) : 0.0)
			});
		}
		statistik.Gruende.AddRange((from g in list2.GroupBy((Einsatz e) => e.Typ.Trim(), StringComparer.CurrentCultureIgnoreCase)
			select new GrundStatistik
			{
				Typ = g.First().Typ.Trim(),
				Anzahl = g.Count(),
				Kategorie = (from e in g
					group e by e.Kategorie into k
					orderby k.Count() descending
					select k).First().Key
			} into g
			orderby g.Anzahl descending
			select g).ThenBy((GrundStatistik g) => g.Typ, StringComparer.CurrentCultureIgnoreCase).Take(5));
		return statistik;
	}
}
