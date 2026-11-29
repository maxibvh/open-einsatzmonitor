using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Einsatzmonitor.Desktop.Controls;
using Einsatzmonitor.Desktop.Models;
using Einsatzmonitor.Desktop.Services;

using Einsatzmonitor.Quellen.Ooelfv;

namespace Einsatzmonitor.Desktop;

public partial class MainWindow : Window
{
	private static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-AT");

	private readonly FeedService _feed = new FeedService();

	// Laufende Einsätze kommen über den Poller aus dem Core: gemeinsame, getestete
	// Erkennung neuer Einsätze für Desktop und Kiosk (ersetzt die v7-NeuErkennung).
	private Einsatzmonitor.Core.EinsatzPoller? _pollerFeld;

	private Einsatzmonitor.Core.AbrufErgebnis? _letztesErgebnis;

	private Einsatzmonitor.Core.EinsatzPoller Poller => _pollerFeld ??= new Einsatzmonitor.Core.EinsatzPoller(_feed.LaufendQuelle, TimeSpan.FromSeconds(30.0));

	private readonly TrayService _tray = new TrayService();

	private readonly ObservableCollection<Einsatz> _einsaetze = new ObservableCollection<Einsatz>();

	private readonly Dictionary<string, Einsatz> _nachId = new Dictionary<string, Einsatz>();

	private readonly ObservableCollection<BezirkEintrag> _bezirke = new ObservableCollection<BezirkEintrag>
	{
		new BezirkEintrag(-1, "Alle Bezirke")
	};

	private readonly ListCollectionView _ansicht;

	private readonly DispatcherTimer _takt = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(1.0)
	};

	private readonly DispatcherTimer _speicherVerzoegerung = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(600.0)
	};

	private bool _bereit;

	private bool _ladeLaeuft;

	private bool _erneutLaden;

	private bool _beenden;

	private bool _imHintergrund;

	private int _countdown;

	private int _letzteMinute = -1;

	private DateTime _heute = DateTime.Today;

	private string _bereich = "laufend";

	private string _suche = "";

	private DateTime? _letzterErfolg;

	private DateTimeOffset? _datenStand;

	private string? _letzterFehler;

	private bool _ersteDatenDa;

	private int _laufendAnzahl;

	private BitmapSource? _offizielleKarte;

	private static readonly Regex FwVorsilbe = new Regex("^(freiwillige\\s+feuerwehr|feuerwehr|ff|fw|bf|bff)\\s+", RegexOptions.IgnoreCase);

	private Point? _zoomStart;

	private Point _zoomStartVersatz;

	private bool _zoomGezogen;

	private const double ZoomMax = 6.0;

	private bool _statistikSeite;

	private string? _statBezirk;

	private bool _statWirdGefuellt;

	private bool _einstellungenLaden;

	private AppSettings S => App.Einstellungen;

	private bool FensterSichtbar
	{
		get
		{
			if (IsVisible)
			{
				return WindowState != WindowState.Minimized;
			}
			return false;
		}
	}

	public MainWindow()
	{
		InitializeComponent();
		_ansicht = (ListCollectionView)CollectionViewSource.GetDefaultView(_einsaetze);
		_ansicht.Filter = SichtbarInListe;
		_ansicht.SortDescriptions.Add(new SortDescription("SortStart", ListSortDirection.Descending));
		EinsatzGrid.ItemsSource = _ansicht;
		BezirkAuswahl.ItemsSource = _bezirke;
		OptMeldeBezirk.ItemsSource = _bezirke;
		_takt.Tick += (object? _, EventArgs _) =>
		{
			Sekundentakt();
		};
		_speicherVerzoegerung.Tick += (object? _, EventArgs _) =>
		{
			_speicherVerzoegerung.Stop();
			S.Speichern();
		};
		ThemeManager.Geaendert += ThemeGeaendert;
		SourceInitialized += (object? _, EventArgs _) =>
		{
			ThemeGeaendert();
		};
		StateChanged += (object? _, EventArgs _) =>
		{
			FensterZustandGeaendert();
		};
		PreviewKeyDown += Tastendruck;
		Closing += FensterSchliesst;
		Application.Current.SessionEnding += (object _, SessionEndingCancelEventArgs _) =>
		{
			_beenden = true;
		};
	}

	public void Starten(bool imHintergrundStarten)
	{
		_bereich = S.Zeitraum;
		ZeitraumKnopf(_bereich).IsChecked = true;
		RechteSpalte.Width = new GridLength(S.RechteSpalteBreite);
		KartenZeile.Height = new GridLength(S.KartenAnteil, GridUnitType.Star);
		DetailZeile.Height = new GridLength(100.0 - S.KartenAnteil, GridUnitType.Star);
		foreach (KeyValuePair<int, string> item in S.BekannteBezirke)
		{
			BezirkHinzufuegen(item.Key, item.Value);
		}
		BezirkAuswahl.SelectedItem = _bezirke.FirstOrDefault((BezirkEintrag b) => b.Id == S.BezirkFilter) ?? _bezirke[0];
		KachelnAnzeigen();
		GlockeAnzeigen();
		WillkommenHinweis.Visibility = ((S.WillkommenVersion == AppInfo.Version) ? Visibility.Collapsed : Visibility.Visible);
		GruppierungAnwenden();
		AlteKartenkachelnLoeschen();
		Uhr();
		_tray.Erstellen(S.Benachrichtigungen, S.Ton);
		_tray.OeffnenGewuenscht += FensterZeigen;
		_tray.AktualisierenGewuenscht += () =>
		{
			_ = LadenAsync();
		};
		_tray.BeendenGewuenscht += Beenden;
		_tray.BenachrichtigungGeklickt += (string? id) =>
		{
			FensterZeigen();
			if (id != null && _statistikSeite)
			{
				SeiteZeigen(statistik: false);
			}
			if (id != null && _nachId.TryGetValue(id, out Einsatz value) && _ansicht.Contains(value))
			{
				EinsatzGrid.SelectedItem = value;
				EinsatzGrid.ScrollIntoView(value);
			}
		};
		_tray.BenachrichtigungenGeaendert += (bool an) =>
		{
			S.Benachrichtigungen = an;
			GlockeAnzeigen();
			Speichern();
		};
		_tray.TonGeaendert += (bool an) =>
		{
			S.Ton = an;
			OffeneEinstellungenAbgleichen();
			Speichern();
		};
		FensterpositionWiederherstellen();
		TabEinsaetze.IsChecked = true;
		Torte.StueckGeklickt += (string kategorie) =>
		{
			InListeZeigen(kategorie, _statBezirk);
		};
		_bereit = true;
		if (imHintergrundStarten && _tray.IstAktiv)
		{
			_imHintergrund = true;
		}
		else
		{
			Show();
		}
		_countdown = S.AktualisierungSekunden;
		_takt.Start();
		_ = LadenAsync();
		_ = BezirkeVorladenAsync();
	}

	private RadioButton ZeitraumKnopf(string bereich)
	{
		return bereich switch
		{
			"6stunden" => Rng6h, 
			"taeglich" => RngHeute, 
			"2tage" => Rng2Tage, 
			_ => RngLaufend, 
		};
	}

	/// <summary>
	/// Fragt die laufenden Einsätze über den Core-Poller ab. Wirft bei Fehlern wie früher,
	/// damit Statusanzeige und kürzerer Wiederholversuch unverändert funktionieren.
	/// </summary>
	private async Task<FeedSnapshot> LaufendLadenAsync()
	{
		Exception? fehler = null;
		void Merken(object? sender, Exception ex) => fehler = ex;
		Poller.FehlerAufgetreten += Merken;
		try
		{
			_letztesErgebnis = await Poller.AbrufenEinmalAsync();
		}
		finally
		{
			Poller.FehlerAufgetreten -= Merken;
		}
		if (_letztesErgebnis == null)
		{
			System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(fehler ?? new InvalidOperationException("Abruf fehlgeschlagen"));
		}
		return _feed.LaufendQuelle.LetzterSnapshot!;
	}

	/// <summary>Neue Einsätze laut Poller (beim ersten Abruf keine) mit ihren vollständigen OÖLFV-Daten.</summary>
	private List<EinsatzDaten> NeueEinsaetze(FeedSnapshot laufend)
	{
		HashSet<string> ids = (_letztesErgebnis?.Neue ?? []).Select((Einsatzmonitor.Core.Einsatz e) => e.ExterneId).ToHashSet();
		return laufend.Einsaetze.Where((EinsatzDaten d) => ids.Contains(d.Id)).ToList();
	}

	/// <summary>Hervorhebung "neu" für 15 Minuten, wie in v7.</summary>
	private bool IstNeu(string id)
	{
		return _pollerFeld != null && _pollerFeld.IstNeu(OoelfvQuelle.QuellenId + ":" + id);
	}

	private async Task LadenAsync()
	{
		if (_ladeLaeuft)
		{
			_erneutLaden = true;
			return;
		}
		_ladeLaeuft = true;
		_erneutLaden = false;
		LadeAnzeige(aktiv: true);
		string bereich = _bereich;
		bool fensterSichtbar = FensterSichtbar;
		try
		{
			Task<FeedSnapshot> task = LaufendLadenAsync();
			Task<FeedSnapshot> bereichAufgabe = (((bereich != "laufend") & fensterSichtbar) ? _feed.LadenAsync(bereich) : null);
			Task<BitmapSource?> karteAufgabe = (fensterSichtbar ? _feed.KarteLadenAsync(bereich) : null);
			FeedSnapshot laufend = await task;
			List<EinsatzDaten> neue = NeueEinsaetze(laufend);
			_laufendAnzahl = Enumerable.Count(laufend.Einsaetze, (EinsatzDaten e) => e.IstLaufend);
			_datenStand = laufend.Stand;
			if (bereich == _bereich)
			{
				if (bereich == "laufend")
				{
					DatenUebernehmen(laufend);
				}
				else if (bereichAufgabe != null)
				{
					FeedSnapshot snap = await bereichAufgabe;
					if (bereich == _bereich)
					{
						DatenUebernehmen(snap);
					}
				}
			}
			BezirkeMerken(laufend.Einsaetze);
			_letzterErfolg = DateTime.Now;
			_letzterFehler = null;
			if (neue.Count > 0)
			{
				Melden(neue);
			}
			if (karteAufgabe != null)
			{
				BitmapSource bitmapSource = await karteAufgabe;
				if (bitmapSource != null && bereich == _bereich)
				{
					OffizielleKarteSetzen(bitmapSource);
				}
				else if (bitmapSource == null && _offizielleKarte == null)
				{
					OffizielleKarteHinweisText.Text = "Übersichtskarte nicht verfügbar";
				}
			}
		}
		catch (Exception ex)
		{
			_letzterFehler = FehlerBeschreiben(ex);
			Log.Info("Laden fehlgeschlagen (" + bereich + "): " + Log.Kette(ex));
		}
		finally
		{
			_ladeLaeuft = false;
			LadeAnzeige(aktiv: false);
			_countdown = ((_letzterFehler == null) ? S.AktualisierungSekunden : Math.Min(20, S.AktualisierungSekunden));
			StatusAnzeigen();
			LeerAnzeigeAktualisieren();
			TrayHinweisAktualisieren();
		}
		if (_erneutLaden || bereich != _bereich)
		{
			_ = LadenAsync();
		}
	}

	private static string FehlerBeschreiben(Exception ex)
	{
		if (!(ex is TaskCanceledException))
		{
			if (!(ex is HttpRequestException { StatusCode: var statusCode } ex2))
			{
				if (ex is JsonException)
				{
					return "Die Daten vom Server sind unvollständig.";
				}
				return ex.Message;
			}
			if (statusCode.HasValue)
			{
				return $"Server meldet Fehler {(int)ex2.StatusCode.Value}.";
			}
			return "Keine Verbindung zum OÖLFV-Server. Ist das Internet verfügbar?";
		}
		return "Zeitüberschreitung – der Server antwortet nicht.";
	}

	private void DatenUebernehmen(FeedSnapshot snap)
	{
		bool flag = !_ersteDatenDa;
		List<string> begriffe = MeineFeuerwehrBegriffe();
		HashSet<string> gesehen = new HashSet<string>();
		foreach (EinsatzDaten item in snap.Einsaetze)
		{
			if (gesehen.Add(item.Id))
			{
				if (_nachId.TryGetValue(item.Id, out Einsatz value))
				{
					value.Aktualisieren(item);
				}
				else
				{
					value = new Einsatz(item);
					_nachId[item.Id] = value;
					_einsaetze.Add(value);
				}
				value.IstNeu = IstNeu(item.Id);
				value.IstMeine = IstMeineFeuerwehr(item, begriffe);
			}
		}
		foreach (string item2 in _nachId.Keys.Where((string k) => !gesehen.Contains(k)).ToList())
		{
			_einsaetze.Remove(_nachId[item2]);
			_nachId.Remove(item2);
		}
		BezirkeMerken(snap.Einsaetze);
		_ersteDatenDa = true;
		NachFilterAenderung(neuFiltern: false);
		if (flag && _ansicht.Count > 0)
		{
			EinsatzGrid.ScrollIntoView(_ansicht.GetItemAt(0));
		}
		StatistikAktualisieren();
		if (EinsatzGrid.SelectedItem is Einsatz einsatz)
		{
			DetailNummer.Text = "#" + einsatz.Id;
		}
	}

	private async Task BezirkeVorladenAsync()
	{
		if (S.BekannteBezirke.Count >= 15)
		{
			return;
		}
		try
		{
			BezirkeMerken((await _feed.LadenAsync("2tage")).Einsaetze);
		}
		catch (Exception ex)
		{
			Log.Info("Bezirke vorladen: " + Log.Kette(ex));
		}
	}

	private void BezirkeMerken(IEnumerable<EinsatzDaten> daten)
	{
		bool flag = false;
		foreach (EinsatzDaten item in daten)
		{
			int? bezirkId = item.BezirkId;
			if (!bezirkId.HasValue)
			{
				continue;
			}
			int valueOrDefault = bezirkId.GetValueOrDefault();
			if (!string.IsNullOrWhiteSpace(item.BezirkName))
			{
				if (!S.BekannteBezirke.TryGetValue(valueOrDefault, out string value) || value != item.BezirkName)
				{
					S.BekannteBezirke[valueOrDefault] = item.BezirkName;
					flag = true;
				}
				BezirkHinzufuegen(valueOrDefault, item.BezirkName);
			}
		}
		if (flag)
		{
			Speichern();
		}
	}

	private void BezirkHinzufuegen(int id, string name)
	{
		if (!_bezirke.Any((BezirkEintrag b) => b.Id == id))
		{
			BezirkEintrag item = new BezirkEintrag(id, name);
			int num;
			for (num = 1; num < _bezirke.Count && string.Compare(_bezirke[num].Name, name, StringComparison.CurrentCultureIgnoreCase) < 0; num++)
			{
			}
			_bezirke.Insert(num, item);
		}
	}

	private void OffizielleKarteSetzen(BitmapSource bild)
	{
		_offizielleKarte = bild;
		OffizielleKarte.Source = bild;
		KarteStand.Text = $"aktualisiert {DateTime.Now:HH:mm} Uhr";
		if (BildOverlay.Visibility == Visibility.Visible)
		{
			BildStand.Text = KarteStand.Text;
		}
		OffizielleKarteHinweis.Visibility = Visibility.Collapsed;
		if (BildOverlay.Visibility == Visibility.Visible)
		{
			BildGross.Source = bild;
		}
	}

	private void Melden(List<EinsatzDaten> neue)
	{
		List<string> begriffe = MeineFeuerwehrBegriffe();
		List<EinsatzDaten> meine = neue.Where((EinsatzDaten e) => IstMeineFeuerwehr(e, begriffe)).ToList();
		List<EinsatzDaten> list = neue.Where((EinsatzDaten e) => meine.Contains(e) || (MeldenFuerArt(e.Kategorie) && (S.MeldeBezirk < 0 || e.BezirkId == S.MeldeBezirk))).ToList();
		Log.Info($"{neue.Count} neue Einsätze, davon {list.Count} gemeldet");
		if (list.Count == 0)
		{
			return;
		}
		if (IsVisible && !IsActive)
		{
			Fenstertechnik.Blinken(this);
		}
		if (S.Ton)
		{
			string name;
			if (meine.Count > 0)
			{
				name = "alarm";
			}
			else
			{
				name = (list.Any((EinsatzDaten e) => e.Kategorie == "BRAND") ? "brand" : "neu");
			}
			Signalton.Spielen(name);
		}
		if (!S.Benachrichtigungen)
		{
			return;
		}
		EinsatzDaten einsatzDaten = meine.FirstOrDefault() ?? list[0];
		Einsatz einsatz = new Einsatz(einsatzDaten);
		string titel;
		string text;
		if (meine.Count > 0)
		{
			titel = "★ Deine Feuerwehr ist alarmiert!";
			text = $"{einsatz.KategorieText}: {einsatz.Typ}\n{einsatz.Ort} (Bezirk {einsatz.BezirkName})";
		}
		else if (list.Count == 1)
		{
			titel = ((einsatzDaten.Kategorie == "BRAND") ? "\ud83d\udd25 " : "") + einsatz.KategorieText + ": " + einsatz.Typ;
			text = $"{einsatz.Ort} (Bezirk {einsatz.BezirkName})\n{einsatz.AnzahlFeuerwehren} Feuerwehr{((einsatz.AnzahlFeuerwehren == 1) ? "" : "en")} alarmiert";
		}
		else
		{
			titel = $"{list.Count} neue Einsätze";
			text = string.Join("\n", list.Take(3).Select((EinsatzDaten e) =>
			{
				Einsatz einsatz2 = new Einsatz(e);
				return $"{einsatz2.KategorieText}: {einsatz2.Typ} – {einsatz2.Ort}";
			})) + ((list.Count > 3) ? $"\n… und {list.Count - 3} weitere" : "");
		}
		_tray.Benachrichtigen(titel, text, einsatzDaten.Id, meine.Count > 0 || einsatzDaten.Kategorie == "BRAND");
	}

	private bool MeldenFuerArt(string kategorie)
	{
		return kategorie switch
		{
			"BRAND" => S.MeldeBrand, 
			"TEE" => S.MeldeTechnisch, 
			"SELBST" => S.MeldeSelbststaendig, 
			_ => S.MeldeSonstige, 
		};
	}

	private List<string> MeineFeuerwehrBegriffe()
	{
		return (from b in (S.MeineFeuerwehr ?? "").Split(new char[2] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			select FwVorsilbe.Replace(b, "").Trim() into b
			where b.Length >= 3
			select b).ToList();
	}

	private static bool IstMeineFeuerwehr(EinsatzDaten d, List<string> begriffe)
	{
		if (begriffe.Count > 0)
		{
			return d.Feuerwehren.Any((FeuerwehrInfo f) => begriffe.Any((string b) => FeuerwehrPasst(f, b)));
		}
		return false;
	}

	private static bool FeuerwehrPasst(FeuerwehrInfo f, string begriff)
	{
		if (begriff.All(char.IsDigit))
		{
			return f.Nummer == begriff;
		}
		return Regex.IsMatch(f.Name, "(?<!\\w)" + Regex.Escape(begriff) + "(?!\\w)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
	}

	private bool ArtSichtbar(string kategorie)
	{
		return kategorie switch
		{
			"BRAND" => S.ZeigeBrand, 
			"TEE" => S.ZeigeTechnisch, 
			"SELBST" => S.ZeigeSelbststaendig, 
			_ => S.ZeigeSonstige, 
		};
	}

	private bool PasstZuBasisfilter(Einsatz e)
	{
		if (S.BezirkFilter >= 0 && e.BezirkId != S.BezirkFilter)
		{
			return false;
		}
		if (_suche.Length > 0)
		{
			string suchText = e.SuchText;
			string[] array = _suche.Split(' ', StringSplitOptions.RemoveEmptyEntries);
			foreach (string value in array)
			{
				if (!suchText.Contains(value, StringComparison.Ordinal))
				{
					return false;
				}
			}
		}
		return true;
	}

	private bool SichtbarInListe(object o)
	{
		if (o is Einsatz einsatz && ArtSichtbar(einsatz.Kategorie))
		{
			return PasstZuBasisfilter(einsatz);
		}
		return false;
	}

	private void NachFilterAenderung(bool neuFiltern = true)
	{
		if (neuFiltern)
		{
			object selectedItem = EinsatzGrid.SelectedItem;
			_ansicht.Refresh();
			if (selectedItem != null && _ansicht.Contains(selectedItem))
			{
				EinsatzGrid.SelectedItem = selectedItem;
			}
		}
		ZahlenAktualisieren();
		FilterChipsAktualisieren();
		LeerAnzeigeAktualisieren();
		TitelAktualisieren();
	}

	private void GruppierungAnwenden()
	{
		bool flag = _bereich != "laufend";
		if (flag != _ansicht.GroupDescriptions.Count > 0)
		{
			if (flag)
			{
				_ansicht.GroupDescriptions.Add(new PropertyGroupDescription("TagGruppe"));
			}
			else
			{
				_ansicht.GroupDescriptions.Clear();
			}
		}
	}

	private static void AlteKartenkachelnLoeschen()
	{
		Task.Run(() =>
		{
			try
			{
				string path = System.IO.Path.Combine(AppInfo.DatenOrdner, "Kartenkacheln");
				if (Directory.Exists(path))
				{
					Directory.Delete(path, recursive: true);
				}
			}
			catch
			{
			}
		});
	}

	private void ZahlenAktualisieren()
	{
		List<Einsatz> list = _einsaetze.Where(PasstZuBasisfilter).ToList();
		ZahlGesamt.Text = list.Count.ToString(De);
		ZahlBrand.Text = Enumerable.Count(list, (Einsatz e) => e.Kategorie == "BRAND").ToString(De);
		ZahlTee.Text = Enumerable.Count(list, (Einsatz e) => e.Kategorie == "TEE").ToString(De);
		ZahlSonst.Text = Enumerable.Count(list, (Einsatz e) => e.Kategorie == "SONSTIGE").ToString(De);
		ZahlSelbst.Text = Enumerable.Count(list, (Einsatz e) => e.Kategorie == "SELBST").ToString(De);
		ZahlFw.Text = list.Where((Einsatz e) => ArtSichtbar(e.Kategorie)).Sum((Einsatz e) => e.AnzahlFeuerwehren).ToString(De);
		TextGesamt.Text = ((list.Count == 1) ? "Einsatz" : "Einsätze");
		ListenAnzahl.Text = _ansicht.Count.ToString(De);
		int count = _ansicht.Count;
		int num = _ansicht.Cast<Einsatz>().Sum((Einsatz e) => e.AnzahlFeuerwehren);
		string value = _bereich switch
		{
			"6stunden" => "6 STUNDEN", 
			"taeglich" => "HEUTE", 
			"2tage" => "2 TAGE", 
			_ => "LIVE", 
		};
		LiveZeile.Text = $"{value}: {count} {((count == 1) ? "Einsatz" : "Einsätze")} | {num} {((num == 1) ? "Feuerwehr" : "Feuerwehren")}";
	}

	private void KachelnAnzeigen()
	{
		KachelGesamt.IsChecked = true;
		KachelBrand.IsChecked = S.ZeigeBrand;
		KachelTee.IsChecked = S.ZeigeTechnisch;
		KachelSonst.IsChecked = S.ZeigeSonstige;
		KachelSelbst.IsChecked = S.ZeigeSelbststaendig;
		Geometry geometry = (Geometry)FindResource("Icon.Eye");
		Geometry geometry2 = (Geometry)FindResource("Icon.EyeOff");
		AugeBrand.Data = (S.ZeigeBrand ? geometry : geometry2);
		AugeTee.Data = (S.ZeigeTechnisch ? geometry : geometry2);
		AugeSonst.Data = (S.ZeigeSonstige ? geometry : geometry2);
		AugeSelbst.Data = (S.ZeigeSelbststaendig ? geometry : geometry2);
	}

	private void FilterChipsAktualisieren()
	{
		FilterChips.Children.Clear();
		if (S.BezirkFilter >= 0 && BezirkAuswahl.SelectedItem is BezirkEintrag bezirkEintrag)
		{
			FilterChips.Children.Add(Chip("Bezirk: " + bezirkEintrag.Name, () =>
			{
				BezirkAuswahl.SelectedIndex = 0;
			}));
		}
		if (_suche.Length > 0)
		{
			FilterChips.Children.Add(Chip("Suche: „" + SuchBox.Text.Trim() + "“", () =>
			{
				SuchBox.Text = "";
			}));
		}
		List<string> list = new List<string>();
		if (!S.ZeigeBrand)
		{
			list.Add("Brand");
		}
		if (!S.ZeigeTechnisch)
		{
			list.Add("Technisch");
		}
		if (!S.ZeigeSonstige)
		{
			list.Add("Sonstige");
		}
		if (!S.ZeigeSelbststaendig)
		{
			list.Add("Selbstständig");
		}
		if (list.Count > 0)
		{
			FilterChips.Children.Add(Chip("Ausgeblendet: " + string.Join(", ", list), () =>
			{
				AppSettings s = S;
				AppSettings s2 = S;
				AppSettings s3 = S;
				bool flag = (S.ZeigeSelbststaendig = true);
				bool flag3 = (s3.ZeigeSonstige = flag);
				bool zeigeBrand = (s2.ZeigeTechnisch = flag3);
				s.ZeigeBrand = zeigeBrand;
				KachelnAnzeigen();
				Speichern();
				NachFilterAenderung();
			}));
		}
	}

	private FrameworkElement Chip(string text, Action entfernen)
	{
		Button button = new Button
		{
			Style = (Style)FindResource("Btn.IconKlein"),
			Width = 20.0,
			Height = 20.0,
			Margin = new Thickness(4.0, 0.0, 0.0, 0.0),
			ToolTip = "Filter entfernen",
			Content = new IconView
			{
				Data = (Geometry)FindResource("Icon.X"),
				Width = 11.0,
				Height = 11.0,
				StrokeThickness = 2.6
			}
		};
		button.Click += (object _, RoutedEventArgs _) =>
		{
			entfernen();
		};
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		stackPanel.Children.Add(new TextBlock
		{
			Text = text,
			VerticalAlignment = VerticalAlignment.Center,
			TextTrimming = TextTrimming.CharacterEllipsis,
			MaxWidth = 240.0
		});
		stackPanel.Children.Add(button);
		return new Border
		{
			Style = (Style)FindResource("Filterchip"),
			Child = stackPanel
		};
	}

	private void FilterZuruecksetzen()
	{
		AppSettings s = S;
		AppSettings s2 = S;
		AppSettings s3 = S;
		bool flag = (S.ZeigeSelbststaendig = true);
		bool flag3 = (s3.ZeigeSonstige = flag);
		bool zeigeBrand = (s2.ZeigeTechnisch = flag3);
		s.ZeigeBrand = zeigeBrand;
		KachelnAnzeigen();
		SuchBox.Text = "";
		BezirkAuswahl.SelectedIndex = 0;
		Speichern();
		NachFilterAenderung();
	}

	private void LeerAnzeigeAktualisieren()
	{
		bool flag = _ansicht.Count == 0;
		LeerAnzeige.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
		if (flag)
		{
			LeerKnopf.Visibility = Visibility.Collapsed;
			if (!_ersteDatenDa && _letzterFehler == null)
			{
				LeerSymbol.Data = (Geometry)FindResource("Icon.Refresh");
				LeerTitel.Text = "Einsätze werden geladen …";
				LeerText.Text = "Verbindung zum Oö. Landes-Feuerwehrverband wird hergestellt.";
			}
			else if (!_ersteDatenDa && _letzterFehler != null)
			{
				LeerSymbol.Data = (Geometry)FindResource("Icon.WifiOff");
				LeerTitel.Text = "Keine Verbindung";
				LeerText.Text = _letzterFehler + " Es wird automatisch erneut versucht.";
				LeerKnopf.Content = "Jetzt erneut versuchen";
				LeerKnopf.Visibility = Visibility.Visible;
			}
			else if (_einsaetze.Count > 0)
			{
				LeerSymbol.Data = (Geometry)FindResource("Icon.Filter");
				LeerTitel.Text = "Keine Treffer";
				LeerText.Text = "Für die gewählten Filter gibt es keine Einsätze. Es sind aber " + _einsaetze.Count + " Einsätze im Zeitraum vorhanden.";
				LeerKnopf.Content = "Filter zurücksetzen";
				LeerKnopf.Visibility = Visibility.Visible;
			}
			else
			{
				LeerSymbol.Data = (Geometry)FindResource("Icon.Check");
				LeerTitel.Text = ((_bereich == "laufend") ? "Derzeit keine laufenden Einsätze" : "Keine Einsätze in diesem Zeitraum");
				LeerText.Text = "Neue Einsätze erscheinen hier automatisch.";
			}
		}
	}

	private void Sekundentakt()
	{
		Uhr();
		if (!_ladeLaeuft)
		{
			_countdown--;
			if (_countdown <= 0)
			{
				_ = LadenAsync();
			}
		}
		CountdownAnzeigen();
		int minute = DateTime.Now.Minute;
		if (minute == _letzteMinute)
		{
			return;
		}
		_letzteMinute = minute;
		if (DateTime.Today != _heute)
		{
			_heute = DateTime.Today;
			NachFilterAenderung();
		}
		foreach (Einsatz item in _einsaetze)
		{
			item.ZeitAktualisieren();
			item.IstNeu = IstNeu(item.Id);
		}
		StatusAnzeigen();
	}

	private void Uhr()
	{
		DateTime now = DateTime.Now;
		UhrText.Text = now.ToString("HH:mm:ss", De);
		DatumText.Text = now.ToString("dddd, d. MMMM yyyy", De);
	}

	private void CountdownAnzeigen()
	{
		int num = Math.Max(1, (_letzterFehler == null) ? S.AktualisierungSekunden : Math.Min(20, S.AktualisierungSekunden));
		if (_ladeLaeuft)
		{
			CountdownText.Text = "Wird aktualisiert …";
			CountdownBalken.Width = CountdownSpur.Width;
			return;
		}
		int num2 = Math.Max(0, _countdown);
		CountdownText.Text = ((_letzterFehler == null) ? $"Aktualisierung in {num2} s" : $"Neuer Versuch in {num2} s");
		CountdownBalken.Width = CountdownSpur.Width * Math.Clamp((double)num2 / (double)num, 0.0, 1.0);
	}

	private void LadeAnzeige(bool aktiv)
	{
		if (aktiv)
		{
			DoubleAnimation animation = new DoubleAnimation(0.0, 360.0, TimeSpan.FromSeconds(0.9))
			{
				RepeatBehavior = RepeatBehavior.Forever
			};
			AktualisierenDrehung.BeginAnimation(RotateTransform.AngleProperty, animation);
		}
		else
		{
			AktualisierenDrehung.BeginAnimation(RotateTransform.AngleProperty, null);
		}
		CountdownAnzeigen();
	}

	private void StatusAnzeigen()
	{
		string name;
		string text2;
		string toolTip;
		if (_letzterFehler != null)
		{
			name = "Brush.Header.TextDim";
			DateTime? letzterErfolg = _letzterErfolg;
			string text;
			if (letzterErfolg.HasValue)
			{
				DateTime valueOrDefault = letzterErfolg.GetValueOrDefault();
				text = $"Offline · letzte Daten {valueOrDefault:HH:mm}";
			}
			else
			{
				text = "Offline";
			}
			text2 = text;
			toolTip = _letzterFehler;
		}
		else if (!_letzterErfolg.HasValue)
		{
			name = "Brush.Header.TextDim";
			text2 = "Verbinde …";
			toolTip = "Verbindung zum Oö. Landes-Feuerwehrverband wird aufgebaut.";
		}
		else
		{
			DateTimeOffset? value = _datenStand?.ToLocalTime();
			bool flag = value.HasValue && DateTimeOffset.Now - value.Value > TimeSpan.FromMinutes(12.0);
			name = (flag ? "Brush.Warning" : "Brush.Live");
			text2 = (flag ? "VERZÖGERT" : "LIVE") + (value.HasValue ? $" · Stand {value:HH:mm}" : "");
			toolTip = (value.HasValue ? $"Daten vom Server erstellt um {value:HH:mm:ss}. " : "") + $"Zuletzt abgerufen um {_letzterErfolg:HH:mm:ss}." + (flag ? " Der Server liefert gerade ältere Daten (Starklast)." : "");
		}
		StatusPunkt.SetResourceReference(Shape.FillProperty, name);
		StatusText.Text = text2;
		StatusPille.ToolTip = toolTip;
	}

	private void TitelAktualisieren()
	{
		Title = (_ersteDatenDa ? $"Einsatzmonitor OÖ – {_ansicht.Count} {((_ansicht.Count == 1) ? "Einsatz" : "Einsätze")}" : "Einsatzmonitor OÖ");
	}

	private void TrayHinweisAktualisieren()
	{
		if (_letzterFehler != null)
		{
			_tray.HinweisSetzen("Einsatzmonitor OÖ – keine Verbindung");
			return;
		}
		_tray.HinweisSetzen($"Einsatzmonitor OÖ – {_laufendAnzahl} laufende Einsätze");
	}

	private void GlockeAnzeigen()
	{
		GlockeSymbol.Data = (Geometry)FindResource(S.Benachrichtigungen ? "Icon.Bell" : "Icon.BellOff");
		GlockeKnopf.ToolTip = (S.Benachrichtigungen ? "Benachrichtigungen sind an – klicken zum Ausschalten" : "Benachrichtigungen sind aus – klicken zum Einschalten");
		OffeneEinstellungenAbgleichen();
	}

	private void OffeneEinstellungenAbgleichen()
	{
		if (EinstellungenOverlay.Visibility != Visibility.Visible || _einstellungenLaden)
		{
			return;
		}
		_einstellungenLaden = true;
		try
		{
			OptBenachrichtigungen.IsChecked = S.Benachrichtigungen;
			OptTon.IsChecked = S.Ton;
			(ThemeManager.IstDunkel ? OptDunkel : OptHell).IsChecked = true;
		}
		finally
		{
			_einstellungenLaden = false;
		}
	}

	private void ThemeGeaendert()
	{
		bool istDunkel = ThemeManager.IstDunkel;
		ThemeSymbol.Data = (Geometry)FindResource(istDunkel ? "Icon.Sun" : "Icon.Moon");
		ThemeKnopf.ToolTip = (istDunkel ? "Zum hellen Design wechseln" : "Zum dunklen Design wechseln");
		Fenstertechnik.DunklerRahmen(this, istDunkel);
		OffeneEinstellungenAbgleichen();
		StatistikAktualisieren();
	}

	private void DetailAnzeigen(Einsatz? e)
	{
		DetailInhalt.DataContext = e;
		DetailInhalt.Visibility = ((e == null) ? Visibility.Collapsed : Visibility.Visible);
		DetailPlatzhalter.Visibility = ((e != null) ? Visibility.Collapsed : Visibility.Visible);
		DetailNummer.Text = ((e != null) ? ("#" + e.Id) : "");
		KopierenText.Text = "Kopieren";
		if (e != null)
		{
			DetailBereich.ScrollToTop();
		}
	}

	private static void Oeffnen(string url)
	{
		try
		{
			Process.Start(new ProcessStartInfo(url)
			{
				UseShellExecute = true
			});
		}
		catch (Exception ex)
		{
			Log.Fehler("Link öffnen", ex);
		}
	}

	public void FensterZeigen()
	{
		bool num = !IsVisible || _imHintergrund;
		_imHintergrund = false;
		if (!IsVisible)
		{
			Show();
		}
		if (WindowState == WindowState.Minimized)
		{
			WindowState = (S.FensterMaximiert ? WindowState.Maximized : WindowState.Normal);
		}
		Activate();
		Topmost = true;
		Topmost = false;
		Focus();
		int num2;
		if (_letzterErfolg.HasValue)
		{
			DateTime now = DateTime.Now;
			DateTime? letzterErfolg = _letzterErfolg;
			num2 = ((now - letzterErfolg > TimeSpan.FromSeconds(20.0)) ? 1 : 0);
		}
		else
		{
			num2 = 1;
		}
		bool flag = (byte)num2 != 0;
		if (num && (flag || _offizielleKarte == null || _bereich != "laufend"))
		{
			_ = LadenAsync();
		}
	}

	private void FensterSchliesst(object? sender, CancelEventArgs e)
	{
		FensterpositionMerken();
		if (!_beenden && S.InTrayWeiterlaufen && _tray.IstAktiv)
		{
			e.Cancel = true;
			Hide();
			_imHintergrund = true;
			if (!S.TrayHinweisGezeigt)
			{
				_tray.Benachrichtigen("Der Einsatzmonitor läuft weiter", "Er bleibt als Symbol neben der Uhr aktiv und meldet neue Einsätze. Zum Beenden: Rechtsklick auf das Symbol → Beenden.", null, wichtig: false);
				S.TrayHinweisGezeigt = true;
			}
			S.Speichern();
		}
		else
		{
			_takt.Stop();
			S.Speichern();
			_tray.Dispose();
			Application.Current.Shutdown();
		}
	}

	private void Beenden()
	{
		_beenden = true;
		if (IsLoaded)
		{
			Close();
			return;
		}
		_takt.Stop();
		S.Speichern();
		_tray.Dispose();
		Application.Current.Shutdown();
	}

	private void FensterZustandGeaendert()
	{
		bool flag = WindowState == WindowState.Maximized;
		Wurzel.Margin = (flag ? Fenstertechnik.RandBeiMaximiert(this) : new Thickness(0.0));
		MaxSymbol.Data = (Geometry)FindResource(flag ? "Icon.WinRestore" : "Icon.WinMax");
		MaxKnopf.ToolTip = (flag ? "Verkleinern" : "Maximieren");
		if (WindowState != WindowState.Minimized && _bereit && _offizielleKarte == null && !_ladeLaeuft)
		{
			_ = LadenAsync();
		}
	}

	private void FensterpositionWiederherstellen()
	{
		Rect workArea = SystemParameters.WorkArea;
		if (!S.FensterBreite.HasValue && (workArea.Width < Width + 40.0 || workArea.Height < Height + 40.0))
		{
			Width = Math.Max(MinWidth, Math.Min(Width, workArea.Width - 20.0));
			Height = Math.Max(MinHeight, Math.Min(Height, workArea.Height - 20.0));
			S.FensterMaximiert = true;
		}
		double? fensterBreite = S.FensterBreite;
		if (fensterBreite.HasValue)
		{
			double valueOrDefault = fensterBreite.GetValueOrDefault();
			fensterBreite = S.FensterHoehe;
			if (fensterBreite.HasValue)
			{
				double valueOrDefault2 = fensterBreite.GetValueOrDefault();
				fensterBreite = S.FensterLinks;
				if (fensterBreite.HasValue)
				{
					double valueOrDefault3 = fensterBreite.GetValueOrDefault();
					fensterBreite = S.FensterOben;
					if (fensterBreite.HasValue)
					{
						double valueOrDefault4 = fensterBreite.GetValueOrDefault();
						Rect rect = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
						Rect rect2 = new Rect(valueOrDefault3, valueOrDefault4, Math.Max(valueOrDefault, MinWidth), Math.Max(valueOrDefault2, MinHeight));
						if (rect.IntersectsWith(new Rect(valueOrDefault3 + 50.0, valueOrDefault4, Math.Max(100.0, valueOrDefault - 100.0), 40.0)))
						{
							WindowStartupLocation = WindowStartupLocation.Manual;
							Left = rect2.Left;
							Top = rect2.Top;
							Width = rect2.Width;
							Height = rect2.Height;
						}
					}
				}
			}
		}
		if (S.FensterMaximiert)
		{
			WindowState = WindowState.Maximized;
		}
	}

	private void FensterpositionMerken()
	{
		if (WindowState != WindowState.Minimized)
		{
			Rect rect = ((WindowState == WindowState.Normal) ? new Rect(Left, Top, ActualWidth, ActualHeight) : RestoreBounds);
			if (rect.Width > 200.0 && rect.Height > 200.0 && !double.IsInfinity(rect.Left))
			{
				S.FensterLinks = rect.Left;
				S.FensterOben = rect.Top;
				S.FensterBreite = rect.Width;
				S.FensterHoehe = rect.Height;
			}
			S.FensterMaximiert = WindowState == WindowState.Maximized;
			S.RechteSpalteBreite = ((RechteSpalte.ActualWidth > 0.0) ? RechteSpalte.ActualWidth : S.RechteSpalteBreite);
		}
	}

	private void Speichern()
	{
		_speicherVerzoegerung.Stop();
		_speicherVerzoegerung.Start();
	}

	private void Tastendruck(object sender, KeyEventArgs e)
	{
		if (e.Key == Key.F5)
		{
			_ = LadenAsync();
			e.Handled = true;
			return;
		}
		Key key = e.Key;
		bool flag = ((key == Key.D1 || key == Key.NumPad1) ? true : false);
		if (flag && Keyboard.Modifiers == ModifierKeys.Control)
		{
			SeiteZeigen(statistik: false);
			e.Handled = true;
			return;
		}
		key = e.Key;
		flag = ((key == Key.D2 || key == Key.NumPad2) ? true : false);
		if (flag && Keyboard.Modifiers == ModifierKeys.Control)
		{
			SeiteZeigen(statistik: true);
			e.Handled = true;
			return;
		}
		if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
		{
			if (_statistikSeite)
			{
				SeiteZeigen(statistik: false);
			}
			SuchBox.Focus();
			SuchBox.SelectAll();
			e.Handled = true;
			return;
		}
		flag = BildOverlay.Visibility == Visibility.Visible;
		if (flag)
		{
			key = e.Key;
			bool flag2 = ((key == Key.Add || key == Key.OemPlus) ? true : false);
			flag = flag2;
		}
		if (flag)
		{
			Zoomen(1.5, ZoomMitte());
			e.Handled = true;
			return;
		}
		flag = BildOverlay.Visibility == Visibility.Visible;
		if (flag)
		{
			key = e.Key;
			bool flag2 = ((key == Key.Subtract || key == Key.OemMinus) ? true : false);
			flag = flag2;
		}
		if (flag)
		{
			Zoomen(2.0 / 3.0, ZoomMitte());
			e.Handled = true;
			return;
		}
		flag = BildOverlay.Visibility == Visibility.Visible;
		if (flag)
		{
			key = e.Key;
			bool flag2 = ((key == Key.D0 || key == Key.NumPad0) ? true : false);
			flag = flag2;
		}
		if (flag)
		{
			ZoomZuruecksetzen();
			e.Handled = true;
		}
		else if (e.Key == Key.Return && EinsatzGrid.IsKeyboardFocusWithin && EinsatzGrid.SelectedItem is Einsatz einsatz)
		{
			Oeffnen(einsatz.GoogleMapsUrl);
			e.Handled = true;
		}
		else if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control && EinsatzGrid.IsKeyboardFocusWithin && EinsatzGrid.SelectedItem != null)
		{
			DetailKopieren_Click(this, new RoutedEventArgs());
			e.Handled = true;
		}
		else
		{
			if (e.Key != Key.Escape)
			{
				return;
			}
			if (EinstellungenOverlay.Visibility == Visibility.Visible)
			{
				EinstellungenSchliessen();
			}
			else if (BildOverlay.Visibility == Visibility.Visible)
			{
				KarteGrossSchliessen();
			}
			else
			{
				if (SuchBox.Text.Length <= 0)
				{
					return;
				}
				SuchBox.Text = "";
			}
			e.Handled = true;
		}
	}

	private void Minimieren_Click(object sender, RoutedEventArgs e)
	{
		SystemCommands.MinimizeWindow(this);
	}

	private void Maximieren_Click(object sender, RoutedEventArgs e)
	{
		if (WindowState == WindowState.Maximized)
		{
			SystemCommands.RestoreWindow(this);
		}
		else
		{
			SystemCommands.MaximizeWindow(this);
		}
	}

	private void Schliessen_Click(object sender, RoutedEventArgs e)
	{
		Close();
	}

	private void ThemeKnopf_Click(object sender, RoutedEventArgs e)
	{
		S.Theme = (ThemeManager.IstDunkel ? "Hell" : "Dunkel");
		ThemeManager.Anwenden(S.Theme);
		Speichern();
	}

	private void GlockeKnopf_Click(object sender, RoutedEventArgs e)
	{
		S.Benachrichtigungen = !S.Benachrichtigungen;
		GlockeAnzeigen();
		_tray.ZustandSetzen(S.Benachrichtigungen, S.Ton);
		Speichern();
	}

	private void Zeitraum_Checked(object sender, RoutedEventArgs e)
	{
		if (_bereit && sender is RadioButton { Tag: string tag } && !(tag == _bereich))
		{
			_bereich = tag;
			S.Zeitraum = tag;
			Speichern();
			_einsaetze.Clear();
			_nachId.Clear();
			_ersteDatenDa = false;
			_offizielleKarte = null;
			OffizielleKarte.Source = null;
			OffizielleKarteHinweis.Visibility = Visibility.Visible;
			OffizielleKarteHinweisText.Text = "Karte wird geladen …";
			KarteStand.Text = "";
			GruppierungAnwenden();
			NachFilterAenderung(neuFiltern: false);
			StatistikAktualisieren();
			_ = LadenAsync();
		}
	}

	private void SuchBox_TextChanged(object sender, TextChangedEventArgs e)
	{
		bool flag = SuchBox.Text.Length == 0;
		SuchPlatzhalter.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
		SucheLeerenKnopf.Visibility = (flag ? Visibility.Collapsed : Visibility.Visible);
		SuchKuerzel.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
		if (_bereit)
		{
			_suche = SuchBox.Text.Trim().ToLowerInvariant();
			NachFilterAenderung();
		}
	}

	private void SucheLeeren_Click(object sender, RoutedEventArgs e)
	{
		SuchBox.Text = "";
		SuchBox.Focus();
	}

	private void BezirkAuswahl_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (_bereit)
		{
			S.BezirkFilter = (BezirkAuswahl.SelectedItem as BezirkEintrag)?.Id ?? (-1);
			Speichern();
			NachFilterAenderung();
		}
	}

	private void Aktualisieren_Click(object sender, RoutedEventArgs e)
	{
		_ = LadenAsync();
	}

	private void KachelGesamt_Click(object sender, RoutedEventArgs e)
	{
		FilterZuruecksetzen();
	}

	private void KachelArt_Click(object sender, RoutedEventArgs e)
	{
		if (sender is ToggleButton { Tag: string tag, IsChecked: var isChecked })
		{
			bool valueOrDefault = isChecked == true;
			switch (tag)
			{
			case "BRAND":
				S.ZeigeBrand = valueOrDefault;
				break;
			case "TEE":
				S.ZeigeTechnisch = valueOrDefault;
				break;
			case "SELBST":
				S.ZeigeSelbststaendig = valueOrDefault;
				break;
			default:
				S.ZeigeSonstige = valueOrDefault;
				break;
			}
			KachelnAnzeigen();
			Speichern();
			NachFilterAenderung();
		}
	}

	private void WillkommenSchliessen_Click(object sender, RoutedEventArgs e)
	{
		WillkommenHinweis.Visibility = Visibility.Collapsed;
		S.WillkommenVersion = AppInfo.Version;
		Speichern();
	}

	private void EinsatzGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		DetailAnzeigen(EinsatzGrid.SelectedItem as Einsatz);
	}

	private void EinsatzGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
	{
		DependencyObject dependencyObject = e.OriginalSource as DependencyObject;
		while (dependencyObject != null && !(dependencyObject is ListBoxItem))
		{
			dependencyObject = VisualTreeHelper.GetParent(dependencyObject);
		}
		if (dependencyObject is ListBoxItem listBoxItem && listBoxItem.DataContext is Einsatz einsatz)
		{
			Oeffnen(einsatz.GoogleMapsUrl);
		}
	}

	private void LeerKnopf_Click(object sender, RoutedEventArgs e)
	{
		if (!_ersteDatenDa && _letzterFehler != null)
		{
			_ = LadenAsync();
		}
		else
		{
			FilterZuruecksetzen();
		}
	}

	private void Trenner_DragCompleted(object sender, DragCompletedEventArgs e)
	{
		S.RechteSpalteBreite = RechteSpalte.ActualWidth;
		Speichern();
	}

	private void OffizielleKarte_Click(object sender, MouseButtonEventArgs e)
	{
		KarteGrossZeigen();
	}

	private void KarteGross_Click(object sender, RoutedEventArgs e)
	{
		KarteGrossZeigen();
	}

	private void TrennerKarte_DragCompleted(object sender, DragCompletedEventArgs e)
	{
		double actualHeight = KartenZeile.ActualHeight;
		double actualHeight2 = DetailZeile.ActualHeight;
		if (!(actualHeight + actualHeight2 <= 0.0))
		{
			S.KartenAnteil = Math.Round(100.0 * actualHeight / (actualHeight + actualHeight2), 1);
			KartenZeile.Height = new GridLength(S.KartenAnteil, GridUnitType.Star);
			DetailZeile.Height = new GridLength(100.0 - S.KartenAnteil, GridUnitType.Star);
			Speichern();
		}
	}

	private void KarteGrossZeigen()
	{
		if (_offizielleKarte != null)
		{
			BildGross.Source = _offizielleKarte;
			BildStand.Text = KarteStand.Text;
			ZoomZuruecksetzen();
			BildOverlay.Visibility = Visibility.Visible;
			BildOverlay.Focus();
		}
	}

	private void KarteGrossSchliessen()
	{
		BildOverlay.Visibility = Visibility.Collapsed;
		EinsatzGrid.Focus();
	}

	private void BildOverlay_Klick(object sender, MouseButtonEventArgs e)
	{
		if (e.OriginalSource == BildOverlay)
		{
			KarteGrossSchliessen();
		}
	}

	private void BildSchliessen_Click(object sender, RoutedEventArgs e)
	{
		KarteGrossSchliessen();
	}

	private void ZoomZuruecksetzen()
	{
		ScaleTransform zoomSkala = ZoomSkala;
		double scaleX = (ZoomSkala.ScaleY = 1.0);
		zoomSkala.ScaleX = scaleX;
		TranslateTransform zoomVersatz = ZoomVersatz;
		scaleX = (ZoomVersatz.Y = 0.0);
		zoomVersatz.X = scaleX;
		ZoomTextAnzeigen();
	}

	private void Zoomen(double faktor, Point um)
	{
		double scaleX = ZoomSkala.ScaleX;
		double num = Math.Clamp(scaleX * faktor, 1.0, 6.0);
		if (!(Math.Abs(num - scaleX) < 0.001))
		{
			double num2 = (um.X - ZoomVersatz.X) / scaleX;
			double num3 = (um.Y - ZoomVersatz.Y) / scaleX;
			ScaleTransform zoomSkala = ZoomSkala;
			double scaleX2 = (ZoomSkala.ScaleY = num);
			zoomSkala.ScaleX = scaleX2;
			ZoomVersatz.X = um.X - num2 * num;
			ZoomVersatz.Y = um.Y - num3 * num;
			ZoomBegrenzen();
			ZoomTextAnzeigen();
		}
	}

	private void ZoomBegrenzen()
	{
		double scaleX = ZoomSkala.ScaleX;
		double actualWidth = BildGross.ActualWidth;
		double actualHeight = BildGross.ActualHeight;
		ZoomVersatz.X = Math.Clamp(ZoomVersatz.X, actualWidth * (1.0 - scaleX), 0.0);
		ZoomVersatz.Y = Math.Clamp(ZoomVersatz.Y, actualHeight * (1.0 - scaleX), 0.0);
	}

	private void ZoomTextAnzeigen()
	{
		ZoomText.Text = $"{ZoomSkala.ScaleX * 100.0:0} %";
	}

	private Point ZoomMitte()
	{
		return new Point(BildGross.ActualWidth / 2.0, BildGross.ActualHeight / 2.0);
	}

	private void ZoomRein_Click(object sender, RoutedEventArgs e)
	{
		Zoomen(1.5, ZoomMitte());
	}

	private void ZoomRaus_Click(object sender, RoutedEventArgs e)
	{
		Zoomen(2.0 / 3.0, ZoomMitte());
	}

	private void ZoomZurueck_Click(object sender, RoutedEventArgs e)
	{
		ZoomZuruecksetzen();
	}

	private void Zoom_Mausrad(object sender, MouseWheelEventArgs e)
	{
		Zoomen((e.Delta > 0) ? 1.25 : 0.8, e.GetPosition(BildGross));
		e.Handled = true;
	}

	private void Zoom_Runter(object sender, MouseButtonEventArgs e)
	{
		if (e.ClickCount == 2)
		{
			if (ZoomSkala.ScaleX > 1.01)
			{
				ZoomZuruecksetzen();
			}
			else
			{
				Zoomen(2.5, e.GetPosition(BildGross));
			}
			e.Handled = true;
		}
		else
		{
			_zoomStart = e.GetPosition(ZoomFlaeche);
			_zoomStartVersatz = new Point(ZoomVersatz.X, ZoomVersatz.Y);
			_zoomGezogen = false;
			ZoomFlaeche.CaptureMouse();
			e.Handled = true;
		}
	}

	private void Zoom_Bewegt(object sender, MouseEventArgs e)
	{
		Point? zoomStart = _zoomStart;
		if (!zoomStart.HasValue)
		{
			return;
		}
		Point valueOrDefault = zoomStart.GetValueOrDefault();
		if (e.LeftButton == MouseButtonState.Pressed)
		{
			Point position = e.GetPosition(ZoomFlaeche);
			double num = position.X - valueOrDefault.X;
			double num2 = position.Y - valueOrDefault.Y;
			if (_zoomGezogen || !(Math.Abs(num) + Math.Abs(num2) < 3.0))
			{
				_zoomGezogen = true;
				ZoomVersatz.X = _zoomStartVersatz.X + num;
				ZoomVersatz.Y = _zoomStartVersatz.Y + num2;
				ZoomBegrenzen();
			}
		}
	}

	private void Zoom_Hoch(object sender, MouseButtonEventArgs e)
	{
		_zoomStart = null;
		ZoomFlaeche.ReleaseMouseCapture();
		e.Handled = true;
	}

	private void GoogleMaps_Click(object sender, RoutedEventArgs e)
	{
		if (EinsatzGrid.SelectedItem is Einsatz einsatz)
		{
			Oeffnen(einsatz.GoogleMapsUrl);
		}
	}

	private void DetailKopieren_Click(object sender, RoutedEventArgs e)
	{
		if (!(EinsatzGrid.SelectedItem is Einsatz einsatz))
		{
			return;
		}
		try
		{
			Clipboard.SetText(einsatz.AlsText());
			KopierenText.Text = "Kopiert ✓";
		}
		catch (Exception ex)
		{
			Log.Fehler("Zwischenablage", ex);
			KopierenText.Text = "Nicht möglich";
		}
	}

	private void Seite_Checked(object sender, RoutedEventArgs e)
	{
		if (_bereit)
		{
			SeiteZeigen(TabStatistik.IsChecked == true);
		}
	}

	private void SeiteZeigen(bool statistik)
	{
		if (TabStatistik.IsChecked != statistik)
		{
			(statistik ? TabStatistik : TabEinsaetze).IsChecked = true;
			if (_bereit)
			{
				return;
			}
		}
		bool statistikSeite = _statistikSeite;
		_statistikSeite = statistik;
		EinsatzAnsicht.Visibility = (statistik ? Visibility.Collapsed : Visibility.Visible);
		StatistikAnsicht.Visibility = ((!statistik) ? Visibility.Collapsed : Visibility.Visible);
		KachelLeiste.Visibility = (statistik ? Visibility.Collapsed : Visibility.Visible);
		SuchRahmen.Visibility = (statistik ? Visibility.Hidden : Visibility.Visible);
		BezirkAuswahl.Visibility = (statistik ? Visibility.Hidden : Visibility.Visible);
		StatistikHinweis.Visibility = ((!statistik) ? Visibility.Collapsed : Visibility.Visible);
		SeitenTitel.Text = (statistik ? "Einsatzstatistik" : "Einsatzübersicht");
		if (statistik)
		{
			StatistikAktualisieren(!statistikSeite);
		}
		else
		{
			EinsatzGrid.Focus();
		}
	}

	private static string ZeitraumBezeichnung(string bereich)
	{
		return bereich switch
		{
			"6stunden" => "Letzte 6 Stunden", 
			"taeglich" => "Heute", 
			"2tage" => "Letzte 2 Tage", 
			_ => "Laufende Einsätze", 
		};
	}

	private void StatistikAktualisieren(bool animieren = false)
	{
		if (!_statistikSeite)
		{
			return;
		}
		List<Einsatz> list = _einsaetze.ToList();
		if (_statBezirk != null && !list.Any((Einsatz e) => BezirkSchluessel(e) == _statBezirk))
		{
			_statBezirk = null;
		}
		Statistik statistik = Statistik.Berechnen(list, _statBezirk);
		StatGesamt.Text = statistik.Gesamt.ToString(De);
		StatGesamtText.Text = ((statistik.Gesamt == 1) ? "Einsatz" : "Einsätze");
		StatLaufend.Text = statistik.Laufend.ToString(De);
		StatFeuerwehren.Text = statistik.Feuerwehren.ToString(De);
		TextBlock statDauer = StatDauer;
		double? dauerSchnitt = statistik.DauerSchnitt;
		string text;
		if (dauerSchnitt.HasValue)
		{
			double valueOrDefault = dauerSchnitt.GetValueOrDefault();
			text = Einsatz.DauerFormatieren((int)Math.Round(valueOrDefault));
		}
		else
		{
			text = "–";
		}
		statDauer.Text = text;
		BezirkStatistik spitze = statistik.Bezirke.FirstOrDefault();
		int num = ((spitze != null) ? Enumerable.Count(statistik.Bezirke, (BezirkStatistik b) => b.Anzahl == spitze.Anzahl) : 0);
		StatSpitze.Text = spitze?.Name ?? "–";
		TextBlock statSpitzeText = StatSpitzeText;
		string text2;
		if (spitze == null)
		{
			text2 = "Meiste Einsätze";
		}
		else
		{
			text2 = ((num > 1) ? $"Meiste Einsätze ({spitze.Anzahl}, gleichauf mit {num - 1} weiteren)" : $"Meiste Einsätze ({spitze.Anzahl})");
		}
		statSpitzeText.Text = text2;
		StatTipp.Visibility = ((!(_bereich == "laufend")) ? Visibility.Collapsed : Visibility.Visible);
		string text3 = ZeitraumBezeichnung(_bereich);
		TextBlock statArtUntertitel = StatArtUntertitel;
		string text4;
		if (_ersteDatenDa)
		{
			text4 = ((_statBezirk == null) ? (text3 + " · ganz Oberösterreich") : (text3 + " · nur Bezirk " + _statBezirk));
		}
		else
		{
			text4 = "Daten werden geladen …";
		}
		statArtUntertitel.Text = text4;
		StatBezirkChip.Visibility = ((_statBezirk == null) ? Visibility.Collapsed : Visibility.Visible);
		StatBezirkChipText.Text = "Bezirk: " + _statBezirk;
		Torte.Setzen(statistik.Arten, animieren);
		StatLegende.ItemsSource = statistik.Arten;
		StatLegendeGesamt.Text = statistik.Gesamt.ToString(De);
		StatGruende.ItemsSource = statistik.Gruende;
		StatGruendeLeer.Visibility = ((statistik.Gruende.Count != 0) ? Visibility.Collapsed : Visibility.Visible);
		_statWirdGefuellt = true;
		try
		{
			StatBezirke.ItemsSource = statistik.Bezirke;
			StatBezirke.SelectedItem = ((_statBezirk == null) ? null : statistik.Bezirke.FirstOrDefault((BezirkStatistik b) => b.Name == _statBezirk));
		}
		finally
		{
			_statWirdGefuellt = false;
		}
		StatBezirkeLeer.Visibility = ((statistik.Bezirke.Count != 0) ? Visibility.Collapsed : Visibility.Visible);
		StatBezirkeLeer.Text = (_ersteDatenDa ? "Keine Einsätze im gewählten Zeitraum." : "Daten werden geladen …");
	}

	private static string BezirkSchluessel(Einsatz e)
	{
		if (!string.IsNullOrWhiteSpace(e.Daten.BezirkName))
		{
			return e.Daten.BezirkName.Trim();
		}
		return "Ohne Bezirksangabe";
	}

	private void StatBezirke_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (!_statWirdGefuellt)
		{
			_statBezirk = (StatBezirke.SelectedItem as BezirkStatistik)?.Name;
			StatistikAktualisieren();
		}
	}

	private void StatBezirke_MouseDoubleClick(object sender, MouseButtonEventArgs e)
	{
		DependencyObject dependencyObject = e.OriginalSource as DependencyObject;
		while (dependencyObject != null && !(dependencyObject is ListBoxItem))
		{
			dependencyObject = VisualTreeHelper.GetParent(dependencyObject);
		}
		if (dependencyObject is ListBoxItem listBoxItem && listBoxItem.DataContext is BezirkStatistik bezirkStatistik)
		{
			InListeZeigen(null, bezirkStatistik.Name);
		}
	}

	private void StatBezirkAlle_Click(object sender, RoutedEventArgs e)
	{
		_statBezirk = null;
		StatistikAktualisieren();
	}

	private void StatZweiTage_Click(object sender, RoutedEventArgs e)
	{
		Rng2Tage.IsChecked = true;
	}

	private void Legende_Click(object sender, RoutedEventArgs e)
	{
		if (sender is FrameworkElement { Tag: string tag })
		{
			InListeZeigen(tag, _statBezirk);
		}
	}

	private void Legende_MouseEnter(object sender, MouseEventArgs e)
	{
		if (sender is FrameworkElement { Tag: string tag })
		{
			Torte.Hervorheben(tag);
		}
	}

	private void Legende_MouseLeave(object sender, MouseEventArgs e)
	{
		Torte.Hervorheben(null);
	}

	private void InListeZeigen(string? kategorie, string? bezirk)
	{
		AppSettings s = S;
		bool zeigeBrand = ((kategorie == null || kategorie == "BRAND") ? true : false);
		s.ZeigeBrand = zeigeBrand;
		AppSettings s2 = S;
		zeigeBrand = ((kategorie == null || kategorie == "TEE") ? true : false);
		s2.ZeigeTechnisch = zeigeBrand;
		AppSettings s3 = S;
		zeigeBrand = ((kategorie == null || kategorie == "SONSTIGE") ? true : false);
		s3.ZeigeSonstige = zeigeBrand;
		AppSettings s4 = S;
		zeigeBrand = ((kategorie == null || kategorie == "SELBST") ? true : false);
		s4.ZeigeSelbststaendig = zeigeBrand;
		KachelnAnzeigen();
		SuchBox.Text = "";
		BezirkEintrag bezirkEintrag = ((bezirk == null) ? null : _bezirke.FirstOrDefault((BezirkEintrag b) => string.Equals(b.Name, bezirk, StringComparison.Ordinal)));
		BezirkAuswahl.SelectedItem = bezirkEintrag ?? _bezirke[0];
		S.BezirkFilter = (BezirkAuswahl.SelectedItem as BezirkEintrag)?.Id ?? (-1);
		Speichern();
		SeiteZeigen(statistik: false);
		NachFilterAenderung();
		if (_ansicht.Count > 0)
		{
			EinsatzGrid.ScrollIntoView(_ansicht.GetItemAt(0));
		}
	}

	private void Einstellungen_Click(object sender, RoutedEventArgs e)
	{
		_einstellungenLaden = true;
		(ThemeManager.IstDunkel ? OptDunkel : OptHell).IsChecked = true;
		OptBenachrichtigungen.IsChecked = S.Benachrichtigungen;
		OptTon.IsChecked = S.Ton;
		OptMeldeBrand.IsChecked = S.MeldeBrand;
		OptMeldeTee.IsChecked = S.MeldeTechnisch;
		OptMeldeSonst.IsChecked = S.MeldeSonstige;
		OptMeldeSelbst.IsChecked = S.MeldeSelbststaendig;
		OptMeldeBezirk.SelectedItem = _bezirke.FirstOrDefault((BezirkEintrag b) => b.Id == S.MeldeBezirk) ?? _bezirke[0];
		OptMeineFw.Text = S.MeineFeuerwehr;
		OptTray.IsChecked = S.InTrayWeiterlaufen;
		OptTray.IsEnabled = _tray.IstAktiv;
		OptAutostart.IsChecked = Autostart.IstAktiv();
		(S.AktualisierungSekunden switch
		{
			30 => (ToggleButton)Opt30, 
			120 => Opt120, 
			_ => Opt60, 
		}).IsChecked = true;
		InfoVersion.Text = "Einsatzmonitor OÖ · Version " + AppInfo.Version + "\nDaten: Oö. Landes-Feuerwehrverband (öffentliche Schnittstelle webext2)\nNur zur Information – ersetzt keine Alarmierung.";
		_einstellungenLaden = false;
		EinstellungenOverlay.Visibility = Visibility.Visible;
		EinstellungenOverlay.Focus();
	}

	private void EinstellungenSchliessen()
	{
		EinstellungenOverlay.Visibility = Visibility.Collapsed;
		S.Speichern();
	}

	private void EinstellungenSchliessen_Click(object sender, RoutedEventArgs e)
	{
		EinstellungenSchliessen();
	}

	private void Overlay_Klick(object sender, MouseButtonEventArgs e)
	{
		EinstellungenSchliessen();
	}

	private void OptTheme_Checked(object sender, RoutedEventArgs e)
	{
		if (!_einstellungenLaden && _bereit)
		{
			S.Theme = ((OptHell.IsChecked == true) ? "Hell" : "Dunkel");
			ThemeManager.Anwenden(S.Theme);
			Speichern();
		}
	}

	private void Opt_Geaendert(object sender, RoutedEventArgs e)
	{
		if (!_einstellungenLaden && _bereit)
		{
			S.Benachrichtigungen = OptBenachrichtigungen.IsChecked == true;
			S.Ton = OptTon.IsChecked == true;
			S.MeldeBrand = OptMeldeBrand.IsChecked == true;
			S.MeldeTechnisch = OptMeldeTee.IsChecked == true;
			S.MeldeSonstige = OptMeldeSonst.IsChecked == true;
			S.MeldeSelbststaendig = OptMeldeSelbst.IsChecked == true;
			S.InTrayWeiterlaufen = OptTray.IsChecked == true;
			GlockeAnzeigen();
			_tray.ZustandSetzen(S.Benachrichtigungen, S.Ton);
			Speichern();
		}
	}

	private void OptMeldeBezirk_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (!_einstellungenLaden && _bereit)
		{
			S.MeldeBezirk = (OptMeldeBezirk.SelectedItem as BezirkEintrag)?.Id ?? (-1);
			Speichern();
		}
	}

	private void OptMeineFw_TextChanged(object sender, TextChangedEventArgs e)
	{
		if (_einstellungenLaden || !_bereit)
		{
			return;
		}
		S.MeineFeuerwehr = OptMeineFw.Text.Trim();
		Speichern();
		List<string> begriffe = MeineFeuerwehrBegriffe();
		foreach (Einsatz item in _einsaetze)
		{
			item.IstMeine = IstMeineFeuerwehr(item.Daten, begriffe);
		}
	}

	private void OptAutostart_Geaendert(object sender, RoutedEventArgs e)
	{
		if (!_einstellungenLaden && _bereit && !Autostart.Setzen(OptAutostart.IsChecked == true))
		{
			_einstellungenLaden = true;
			OptAutostart.IsChecked = Autostart.IstAktiv();
			_einstellungenLaden = false;
		}
	}

	private void OptIntervall_Checked(object sender, RoutedEventArgs e)
	{
		if (!_einstellungenLaden && _bereit && sender is RadioButton { Tag: string tag })
		{
			S.AktualisierungSekunden = int.Parse(tag, CultureInfo.InvariantCulture);
			_countdown = Math.Min(_countdown, S.AktualisierungSekunden);
			Speichern();
		}
	}

	private void TestBenachrichtigung_Click(object sender, RoutedEventArgs e)
	{
		if (S.Ton)
		{
			Signalton.Spielen("brand");
		}
		if (_tray.IstAktiv)
		{
			_tray.Benachrichtigen("\ud83d\udd25 Brand: Testmeldung", "So sieht eine Benachrichtigung bei einem neuen Einsatz aus.", null, wichtig: true);
		}
		else
		{
			MessageBox.Show("Das Symbol im Infobereich konnte nicht erstellt werden – Benachrichtigungen sind deshalb nicht möglich.", "Einsatzmonitor OÖ", MessageBoxButton.OK, MessageBoxImage.Asterisk);
		}
	}

	private void Link_Click(object sender, RoutedEventArgs e)
	{
		if (sender is FrameworkElement { Tag: string tag })
		{
			Oeffnen(tag);
		}
	}

	private void ProtokollOeffnen_Click(object sender, RoutedEventArgs e)
	{
		try
		{
			Directory.CreateDirectory(AppInfo.DatenOrdner);
			Process.Start(new ProcessStartInfo(AppInfo.DatenOrdner)
			{
				UseShellExecute = true
			});
		}
		catch (Exception ex)
		{
			Log.Fehler("Ordner öffnen", ex);
		}
	}
}
