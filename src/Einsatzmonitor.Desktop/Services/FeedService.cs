using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using Einsatzmonitor.Quellen.Ooelfv;

namespace Einsatzmonitor.Desktop.Services;

/// <summary>
/// Dünne WPF-Schicht über der gemeinsamen OÖLFV-Bibliothek: Abruf, Parser und Adressen
/// kommen aus Einsatzmonitor.Quellen.Ooelfv, hier wird nur das Kartenbild für WPF umgewandelt.
/// </summary>
public sealed class FeedService
{
	private readonly HttpClient _http = OoelfvQuelle.ErstelleHttpClient(AppInfo.Version);

	/// <summary>Zum Testen gegen einen anderen Server: Umgebungsvariable FWOOE_BASE_URL (wie in v7).</summary>
	public string BasisUrl { get; } = (Environment.GetEnvironmentVariable("FWOOE_BASE_URL") ?? new OoelfvOptionen().BasisUrl).TrimEnd('/');

	private OoelfvOptionen Optionen(string bereich) => new() { BasisUrl = BasisUrl, Bereich = bereich };

	private OoelfvQuelle? _laufend;

	/// <summary>Quelle für die laufenden Einsätze – wird vom EinsatzPoller des Core abgefragt.</summary>
	public OoelfvQuelle LaufendQuelle => _laufend ??= new OoelfvQuelle(_http, Optionen("laufend"));

	public string JsonUrl(string bereich) => Optionen(bereich).JsonUrl;

	public string KartenUrl(string bereich) => Optionen(bereich).KartenUrl;

	public async Task<FeedSnapshot> LadenAsync(string bereich, CancellationToken ct = default)
	{
		var snapshot = FeedParser.Lesen(await OoelfvQuelle.HolenAsync(_http, JsonUrl(bereich), ct).ConfigureAwait(false), bereich);
		foreach (var fehler in snapshot.Fehler)
			Log.Info(fehler);
		return snapshot;
	}

	public async Task<BitmapSource?> KarteLadenAsync(string bereich, CancellationToken ct = default)
	{
		try
		{
			return BildAusBytes(await OoelfvQuelle.HolenAsync(_http, KartenUrl(bereich), ct).ConfigureAwait(false));
		}
		catch (Exception ex)
		{
			Log.Info("Übersichtskarte nicht geladen: " + Log.Kette(ex));
			return null;
		}
	}

	public static BitmapSource BildAusBytes(byte[] bytes)
	{
		var bild = new BitmapImage();
		bild.BeginInit();
		bild.CacheOption = BitmapCacheOption.OnLoad;
		bild.StreamSource = new MemoryStream(bytes);
		bild.EndInit();
		bild.Freeze();
		return bild;
	}
}
