using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Einsatzmonitor.Desktop.Services;

public sealed class AppSettings
{
	private static readonly JsonSerializerOptions Optionen = new JsonSerializerOptions
	{
		WriteIndented = true
	};

	public string Theme { get; set; } = "Hell";

	public string Zeitraum { get; set; } = "laufend";

	public double RechteSpalteBreite { get; set; } = 460.0;

	public double KartenAnteil { get; set; } = 50.0;

	public bool ZeigeBrand { get; set; } = true;

	public bool ZeigeTechnisch { get; set; } = true;

	public bool ZeigeSonstige { get; set; } = true;

	public bool ZeigeSelbststaendig { get; set; } = true;

	public int BezirkFilter { get; set; } = -1;

	public bool Benachrichtigungen { get; set; } = true;

	public bool Ton { get; set; } = true;

	public bool MeldeBrand { get; set; } = true;

	public bool MeldeTechnisch { get; set; } = true;

	public bool MeldeSonstige { get; set; } = true;

	public bool MeldeSelbststaendig { get; set; }

	public int MeldeBezirk { get; set; } = -1;

	public string MeineFeuerwehr { get; set; } = "";

	public bool InTrayWeiterlaufen { get; set; } = true;

	public int AktualisierungSekunden { get; set; } = 60;

	public bool TrayHinweisGezeigt { get; set; }

	public string WillkommenVersion { get; set; } = "";

	public double? FensterLinks { get; set; }

	public double? FensterOben { get; set; }

	public double? FensterBreite { get; set; }

	public double? FensterHoehe { get; set; }

	public bool FensterMaximiert { get; set; }

	public Dictionary<int, string> BekannteBezirke { get; set; } = new Dictionary<int, string>();

	private static string Datei => Path.Combine(AppInfo.EinstellungsOrdner, "einstellungen.json");

	[JsonIgnore]
	public bool IstErsterStart { get; private set; }

	public static AppSettings Laden()
	{
		try
		{
			if (File.Exists(Datei))
			{
				AppSettings appSettings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(Datei), Optionen);
				if (appSettings != null)
				{
					appSettings.Pruefen();
					return appSettings;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Fehler("Einstellungen laden", ex);
		}
		return new AppSettings
		{
			IstErsterStart = true
		};
	}

	public void Speichern()
	{
		try
		{
			Directory.CreateDirectory(AppInfo.EinstellungsOrdner);
			string text = Datei + ".tmp";
			File.WriteAllText(text, JsonSerializer.Serialize(this, Optionen));
			File.Move(text, Datei, overwrite: true);
		}
		catch (Exception ex)
		{
			Log.Fehler("Einstellungen speichern", ex);
		}
	}

	private void Pruefen()
	{
		bool flag;
		switch (Zeitraum)
		{
		case "laufend":
		case "6stunden":
		case "taeglich":
		case "2tage":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag)
		{
			Zeitraum = "laufend";
		}
		int aktualisierungSekunden = AktualisierungSekunden;
		if ((aktualisierungSekunden != 30 && aktualisierungSekunden != 60 && aktualisierungSekunden != 120) || 1 == 0)
		{
			AktualisierungSekunden = 60;
		}
		if (RechteSpalteBreite < 340.0 || RechteSpalteBreite > 1000.0)
		{
			RechteSpalteBreite = 460.0;
		}
		if (double.IsNaN(KartenAnteil) || KartenAnteil < 20.0 || KartenAnteil > 85.0)
		{
			KartenAnteil = 50.0;
		}
		if (BekannteBezirke == null)
		{
			Dictionary<int, string> dictionary = (BekannteBezirke = new Dictionary<int, string>());
		}
		if (MeineFeuerwehr == null)
		{
			string text = (MeineFeuerwehr = "");
		}
	}
}
