using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;

namespace Einsatzmonitor.Desktop.Models;

public sealed class BezirkStatistik
{
	public int Rang { get; init; }

	public int? Id { get; init; }

	public string Name { get; init; } = "";

	public int Anzahl { get; init; }

	public int Brand { get; init; }

	public int Technisch { get; init; }

	public int Sonstige { get; init; }

	public int Selbststaendig { get; init; }

	public int Feuerwehren { get; init; }

	public int Hoechstwert { get; init; }

	public bool IstErster => Rang == 1;

	public bool IstPodest
	{
		get
		{
			int rang = Rang;
			if ((uint)(rang - 2) <= 1u)
			{
				return true;
			}
			return false;
		}
	}

	public string RangText => Rang.ToString(CultureInfo.InvariantCulture);

	public string AnzahlText => Anzahl.ToString(CultureInfo.InvariantCulture);

	public double Anteil { get; init; }

	public string AnteilText => Statistik.Prozent(Anteil);

	public GridLength BrandBreite => new GridLength(Brand, GridUnitType.Star);

	public GridLength TechnischBreite => new GridLength(Technisch, GridUnitType.Star);

	public GridLength SonstigeBreite => new GridLength(Sonstige, GridUnitType.Star);

	public GridLength SelbstBreite => new GridLength(Selbststaendig, GridUnitType.Star);

	public GridLength RestBreite => new GridLength(Math.Max(0, Hoechstwert - Anzahl), GridUnitType.Star);

	public string Aufteilung
	{
		get
		{
			List<string> list = new List<string>();
			if (Brand > 0)
			{
				list.Add($"{Brand} Brand");
			}
			if (Technisch > 0)
			{
				list.Add($"{Technisch} Technisch");
			}
			if (Sonstige > 0)
			{
				list.Add($"{Sonstige} Sonstige");
			}
			if (Selbststaendig > 0)
			{
				list.Add($"{Selbststaendig} Selbstständig");
			}
			return string.Join(" · ", list);
		}
	}

	public string Hinweis => $"Bezirk {Name}: {Anzahl} {((Anzahl == 1) ? "Einsatz" : "Einsätze")} ({AnteilText} aller Einsätze)\n{Aufteilung}\n{Feuerwehren} Feuerwehr-Alarmierungen\n\nKlick: Aufteilung im Tortendiagramm · Doppelklick: in der Liste zeigen";
}
