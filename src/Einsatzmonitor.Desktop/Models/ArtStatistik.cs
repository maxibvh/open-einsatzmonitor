namespace Einsatzmonitor.Desktop.Models;

public sealed class ArtStatistik
{
	public string Kategorie { get; init; } = "";

	public string Bezeichnung { get; init; } = "";

	public int Anzahl { get; init; }

	public double Anteil { get; init; }

	public string AnteilText
	{
		get
		{
			if (Anzahl != 0)
			{
				return Statistik.Prozent(Anteil);
			}
			return "–";
		}
	}

	public string Farbe => Statistik.FarbeVon(Kategorie);

	public string TextFarbe => Kategorie switch
	{
		"BRAND" => "Brush.Brand.On", 
		"TEE" => "Brush.Tee.On", 
		"SELBST" => "Brush.Selbst.On", 
		_ => "Brush.Sonst.On", 
	};

	public string Hinweis => $"{Bezeichnung}: {Anzahl} {((Anzahl == 1) ? "Einsatz" : "Einsätze")} ({AnteilText}) – klicken, um sie in der Liste zu zeigen";

	public bool HatEinsaetze => Anzahl > 0;
}
