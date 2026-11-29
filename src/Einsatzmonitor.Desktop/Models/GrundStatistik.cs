using System.Globalization;

namespace Einsatzmonitor.Desktop.Models;

public sealed class GrundStatistik
{
	public string Typ { get; init; } = "";

	public string Kategorie { get; init; } = "";

	public int Anzahl { get; init; }

	public string AnzahlText => Anzahl.ToString(CultureInfo.InvariantCulture);

	public string Farbe => Statistik.FarbeVon(Kategorie);
}
