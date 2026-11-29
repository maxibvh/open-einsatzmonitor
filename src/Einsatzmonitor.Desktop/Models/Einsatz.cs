using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

using Einsatzmonitor.Quellen.Ooelfv;

namespace Einsatzmonitor.Desktop.Models;

public sealed class Einsatz : INotifyPropertyChanged
{
	private static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-AT");

	private EinsatzDaten _d;

	private bool _istNeu;

	private bool _istMeine;

	public EinsatzDaten Daten => _d;

	public string Id => _d.Id;

	public string Kategorie => _d.Kategorie;

	public string KategorieText => Kategorie switch
	{
		"BRAND" => "Brand", 
		"TEE" => "Technisch", 
		"SELBST" => "Selbstständig", 
		_ => "Sonstige", 
	};

	public string KategorieKurz => Kategorie switch
	{
		"BRAND" => "Brand", 
		"TEE" => "Technisch", 
		"SELBST" => "Selbstst.", 
		_ => "Sonstige", 
	};

	public string Typ
	{
		get
		{
			if (string.IsNullOrWhiteSpace(_d.Typ))
			{
				return KategorieText + "einsatz";
			}
			return _d.Typ;
		}
	}

	public string Subtyp => _d.Subtyp;

	public bool HatSubtyp
	{
		get
		{
			if (!string.IsNullOrWhiteSpace(_d.Subtyp))
			{
				return !string.Equals(_d.Subtyp, _d.Typ, StringComparison.OrdinalIgnoreCase);
			}
			return false;
		}
	}

	public int Alarmstufe => _d.Alarmstufe;

	public bool HatAlarmstufe => _d.Alarmstufe > 0;

	public string AlarmstufeRoemisch => _d.Alarmstufe switch
	{
		1 => "I", 
		2 => "II", 
		3 => "III", 
		4 => "IV", 
		5 => "V", 
		_ => _d.Alarmstufe.ToString(De), 
	};

	public string AlarmstufeText => "Alarmstufe " + AlarmstufeRoemisch;

	public string AlarmstufeKurz => "AS " + AlarmstufeRoemisch;

	public string AlarmstufeZahl => _d.Alarmstufe.ToString(De);

	public string GlockeHinweis
	{
		get
		{
			if (!HatAlarmstufe)
			{
				return KategorieText;
			}
			return KategorieText + " · " + AlarmstufeText;
		}
	}

	public string TypZeile
	{
		get
		{
			if (!HatSubtyp)
			{
				return Typ;
			}
			return Typ + " · " + Subtyp;
		}
	}

	public string Ort
	{
		get
		{
			if (!string.IsNullOrWhiteSpace(_d.Gemeinde))
			{
				return _d.Gemeinde;
			}
			string text = _d.EinsatzOrt ?? "";
			int num = text.IndexOf(" - ", StringComparison.Ordinal);
			if (num < 0 || num > 4)
			{
				if (text.Length <= 0)
				{
					return "–";
				}
				return text;
			}
			string text2 = text;
			int num2 = num + 3;
			return text2.Substring(num2, text2.Length - num2).Trim();
		}
	}

	public int? BezirkId => _d.BezirkId;

	public string BezirkName
	{
		get
		{
			if (!string.IsNullOrWhiteSpace(_d.BezirkName))
			{
				return _d.BezirkName;
			}
			return "–";
		}
	}

	public string BezirkGross
	{
		get
		{
			if (!string.IsNullOrWhiteSpace(_d.BezirkName))
			{
				return _d.BezirkName.ToUpper(De);
			}
			return "";
		}
	}

	public string Strasse => _d.Strasse;

	public bool HatStrasse => !string.IsNullOrWhiteSpace(_d.Strasse);

	public string OrtZeile2
	{
		get
		{
			if (!HatStrasse)
			{
				return "Bezirk " + BezirkName;
			}
			return _d.Strasse + " · " + BezirkName;
		}
	}

	public string AdresseVoll
	{
		get
		{
			if (!HatStrasse)
			{
				return Ort;
			}
			return _d.Strasse + ", " + Ort;
		}
	}

	public DateTimeOffset SortStart => _d.Start ?? DateTimeOffset.MinValue;

	public string StartZeit => _d.Start?.ToLocalTime().ToString("HH:mm", De) ?? "–";

	public string StartTag
	{
		get
		{
			DateTimeOffset? start = _d.Start;
			if (start.HasValue)
			{
				DateTimeOffset valueOrDefault = start.GetValueOrDefault();
				DateTime date = valueOrDefault.ToLocalTime().Date;
				DateTime today = DateTime.Today;
				if (date == today)
				{
					return "heute";
				}
				if (date == today.AddDays(-1.0))
				{
					return "gestern";
				}
				return valueOrDefault.ToLocalTime().ToString("ddd dd.MM.", De);
			}
			return "";
		}
	}

	public string TagGruppe
	{
		get
		{
			DateTimeOffset? start = _d.Start;
			if (!start.HasValue)
			{
				return "Ohne Zeitangabe";
			}
			DateTime date = start.GetValueOrDefault().ToLocalTime().Date;
			if (date == DateTime.Today)
			{
				return "Heute";
			}
			if (date == DateTime.Today.AddDays(-1.0))
			{
				return "Gestern";
			}
			return date.ToString("dddd, dd.MM.yyyy", De);
		}
	}

	public string StartVoll
	{
		get
		{
			DateTimeOffset? start = _d.Start;
			if (!start.HasValue)
			{
				return "unbekannt";
			}
			DateTimeOffset dateTimeOffset = start.GetValueOrDefault().ToLocalTime();
			string? text;
			if (dateTimeOffset.Date == DateTime.Today)
			{
				text = "heute";
			}
			else
			{
				text = ((dateTimeOffset.Date == DateTime.Today.AddDays(-1.0)) ? "gestern" : dateTimeOffset.ToString("ddd dd.MM.yyyy", De));
			}
			return text + ", " + dateTimeOffset.ToString("HH:mm", De) + " Uhr";
		}
	}

	public bool HatEnde => _d.Ende.HasValue;

	public string EndeVoll => _d.Ende?.ToLocalTime().ToString("dd.MM.yyyy · HH:mm 'Uhr'", De) ?? "";

	public bool IstLaufend => _d.IstLaufend;

	public string StatusText
	{
		get
		{
			if (!IstLaufend)
			{
				return "Beendet";
			}
			return "Laufend";
		}
	}

	public string StatusLang
	{
		get
		{
			if (!IstLaufend)
			{
				return "Beendeter Einsatz";
			}
			return "Laufender Einsatz";
		}
	}

	public string ZeitZeile
	{
		get
		{
			DateTimeOffset? start = _d.Start;
			if (!start.HasValue)
			{
				return "Zeit unbekannt";
			}
			DateTimeOffset dateTimeOffset = start.GetValueOrDefault().ToLocalTime();
			string text;
			if (dateTimeOffset.Date == DateTime.Today)
			{
				text = "heute";
			}
			else
			{
				text = ((dateTimeOffset.Date == DateTime.Today.AddDays(-1.0)) ? "gestern" : dateTimeOffset.ToString("ddd dd.MM.yyyy", De));
			}
			DateTimeOffset? dateTimeOffset2 = _d.Ende?.ToLocalTime();
			if (!dateTimeOffset2.HasValue)
			{
				return text + ", " + dateTimeOffset.ToString("HH:mm", De) + " Uhr";
			}
			string value = ((dateTimeOffset2.Value.Date == dateTimeOffset.Date) ? dateTimeOffset2.Value.ToString("HH:mm", De) : dateTimeOffset2.Value.ToString("dd.MM. HH:mm", De));
			return $"{text}, {dateTimeOffset.ToString("HH:mm", De)} – {value} Uhr";
		}
	}

	public int DauerMinuten
	{
		get
		{
			DateTimeOffset? start = _d.Start;
			if (start.HasValue)
			{
				DateTimeOffset valueOrDefault = start.GetValueOrDefault();
				DateTimeOffset dateTimeOffset = _d.Ende ?? DateTimeOffset.Now;
				return Math.Max(0, (int)(dateTimeOffset - valueOrDefault).TotalMinutes);
			}
			return 0;
		}
	}

	public string DauerText
	{
		get
		{
			if (_d.Start.HasValue)
			{
				return DauerFormatieren(DauerMinuten);
			}
			return "–";
		}
	}

	public string DauerZeile2
	{
		get
		{
			if (!IstLaufend)
			{
				return "beendet";
			}
			return "läuft";
		}
	}

	public double? Lat => _d.Lat;

	public double? Lng => _d.Lng;

	public bool HatKoordinaten
	{
		get
		{
			if (_d.Lat.HasValue)
			{
				return _d.Lng.HasValue;
			}
			return false;
		}
	}

	public string KoordinatenText
	{
		get
		{
			if (!HatKoordinaten)
			{
				return "keine Angabe";
			}
			return string.Format(CultureInfo.InvariantCulture, "{0:0.0000}° N, {1:0.0000}° O", _d.Lat, _d.Lng);
		}
	}

	public string GoogleMapsUrl
	{
		get
		{
			if (!HatKoordinaten)
			{
				return "https://www.google.com/maps/search/?api=1&query=" + Uri.EscapeDataString(Ort + ", Oberösterreich");
			}
			return string.Format(CultureInfo.InvariantCulture, "https://www.google.com/maps/search/?api=1&query={0},{1}", _d.Lat, _d.Lng);
		}
	}

	public IReadOnlyList<FeuerwehrInfo> Feuerwehren => _d.Feuerwehren;

	public int AnzahlFeuerwehren => Math.Max(_d.AnzahlFeuerwehren, _d.Feuerwehren.Count);

	public string AnzahlFeuerwehrenText
	{
		get
		{
			if (AnzahlFeuerwehren <= 0)
			{
				return "–";
			}
			return AnzahlFeuerwehren.ToString(De);
		}
	}

	public string FeuerwehrenUeberschrift
	{
		get
		{
			if (AnzahlFeuerwehren != 1)
			{
				return $"ALARMIERTE FEUERWEHREN ({AnzahlFeuerwehren})";
			}
			return "ALARMIERTE FEUERWEHR";
		}
	}

	public string FeuerwehrenText => string.Join(", ", _d.Feuerwehren.Select((FeuerwehrInfo f) => f.Name));

	public bool HatFeuerwehren => _d.Feuerwehren.Count > 0;

	public string FeuerwehrenKurz => "Feuerwehren: " + AnzahlFeuerwehrenText;

	public string FeuerwehrenImEinsatz
	{
		get
		{
			if (AnzahlFeuerwehren != 0)
			{
				if (AnzahlFeuerwehren != 1)
				{
					return $"{AnzahlFeuerwehren} Feuerwehren im Einsatz:";
				}
				return "1 Feuerwehr im Einsatz:";
			}
			return "Keine Feuerwehren angegeben";
		}
	}

	public string FeuerwehrenZeile
	{
		get
		{
			if (HatFeuerwehren)
			{
				return $"{AnzahlFeuerwehren} Feuerwehr{((AnzahlFeuerwehren == 1) ? "" : "en")}: {FeuerwehrenText}";
			}
			if (AnzahlFeuerwehren <= 0)
			{
				return "Keine Feuerwehren angegeben";
			}
			return $"{AnzahlFeuerwehren} Feuerwehr{((AnzahlFeuerwehren == 1) ? "" : "en")} alarmiert";
		}
	}

	public bool IstNeu
	{
		get
		{
			return _istNeu;
		}
		set
		{
			if (_istNeu != value)
			{
				_istNeu = value;
				Melden("IstNeu");
			}
		}
	}

	public bool IstMeine
	{
		get
		{
			return _istMeine;
		}
		set
		{
			if (_istMeine != value)
			{
				_istMeine = value;
				Melden("IstMeine");
			}
		}
	}

	public string SuchText => string.Join(" ", Typ, Subtyp, Ort, _d.EinsatzOrt, _d.Strasse, BezirkName, KategorieText, _d.Id, FeuerwehrenText).ToLowerInvariant();

	public event PropertyChangedEventHandler? PropertyChanged;

	public Einsatz(EinsatzDaten daten)
	{
		_d = daten;
	}

	public void Aktualisieren(EinsatzDaten daten)
	{
		_d = daten;
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
	}

	public void ZeitAktualisieren()
	{
		Melden("DauerText");
		Melden("DauerZeile2");
		Melden("DauerMinuten");
		Melden("StartTag");
		Melden("StartVoll");
		Melden("ZeitZeile");
	}

	public static string DauerFormatieren(int minuten)
	{
		if (minuten < 1)
		{
			return "< 1 min";
		}
		if (minuten >= 60)
		{
			if (minuten >= 1440)
			{
				return $"{minuten / 1440} Tg. {minuten % 1440 / 60} h";
			}
			return $"{minuten / 60} h {minuten % 60:00} min";
		}
		return $"{minuten} min";
	}

	public string AlsText()
	{
		StringBuilder stringBuilder = new StringBuilder();
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder3 = stringBuilder2;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(3, 2, stringBuilder2);
		handler.AppendFormatted(KategorieText);
		handler.AppendLiteral(" – ");
		handler.AppendFormatted(Typ);
		stringBuilder3.AppendLine(ref handler);
		if (HatSubtyp)
		{
			stringBuilder.AppendLine(Subtyp);
		}
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder4 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(15, 2, stringBuilder2);
		handler.AppendLiteral("Ort: ");
		handler.AppendFormatted(AdresseVoll);
		handler.AppendLiteral(" (Bezirk ");
		handler.AppendFormatted(BezirkName);
		handler.AppendLiteral(")");
		stringBuilder4.AppendLine(ref handler);
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder5 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(24, 3, stringBuilder2);
		handler.AppendLiteral("Alarmiert: ");
		handler.AppendFormatted(StartVoll);
		handler.AppendLiteral(" · Dauer: ");
		handler.AppendFormatted(DauerText);
		handler.AppendLiteral(" (");
		handler.AppendFormatted(DauerZeile2);
		handler.AppendLiteral(")");
		stringBuilder5.AppendLine(ref handler);
		if (HatAlarmstufe)
		{
			stringBuilder.AppendLine(AlarmstufeText);
		}
		if (HatFeuerwehren)
		{
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder6 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(16, 2, stringBuilder2);
			handler.AppendLiteral("Feuerwehren (");
			handler.AppendFormatted(AnzahlFeuerwehren);
			handler.AppendLiteral("): ");
			handler.AppendFormatted(FeuerwehrenText);
			stringBuilder6.AppendLine(ref handler);
		}
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder7 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(15, 1, stringBuilder2);
		handler.AppendLiteral("Einsatznummer: ");
		handler.AppendFormatted(Id);
		stringBuilder7.AppendLine(ref handler);
		if (HatKoordinaten)
		{
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder8 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(7, 1, stringBuilder2);
			handler.AppendLiteral("Karte: ");
			handler.AppendFormatted(GoogleMapsUrl);
			stringBuilder8.AppendLine(ref handler);
		}
		stringBuilder.Append("Quelle: einsaetze.ooelfv.at");
		return stringBuilder.ToString();
	}

	private void Melden([CallerMemberName] string? name = null)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
	}
}
