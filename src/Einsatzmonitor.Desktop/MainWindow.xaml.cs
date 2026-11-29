using System.Reflection;
using System.Windows;
using Einsatzmonitor.Core;
using Einsatzmonitor.Quellen.Ooelfv;

namespace Einsatzmonitor.Desktop;

public partial class MainWindow : Window
{
    private readonly CancellationTokenSource _cts = new();
    private readonly EinsatzPoller _poller;

    public MainWindow()
    {
        InitializeComponent();

        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.0.0";
        // TODO (Migration Schritt 8): Bereich und Intervall aus den Einstellungen (wie v7: 30/60/120 s)
        var quelle = new OoelfvQuelle(OoelfvQuelle.ErstelleHttpClient(version), new OoelfvOptionen());
        _poller = new EinsatzPoller(quelle, TimeSpan.FromSeconds(60));
        _poller.AbrufAbgeschlossen += (_, ergebnis) => Dispatcher.Invoke(() => Anzeigen(ergebnis));
        _poller.FehlerAufgetreten += (_, ex) => Dispatcher.Invoke(() => StatusText.Text = $"Fehler: {ex.Message}");

        Loaded += (_, _) => _ = _poller.LaufenAsync(_cts.Token);
        Closed += (_, _) => _cts.Cancel();
    }

    private void Anzeigen(AbrufErgebnis ergebnis)
    {
        EinsatzListe.ItemsSource = ergebnis.Einsaetze
            .Where(e => e.IstAktiv)
            .OrderByDescending(e => e.Beginn)
            .ToList();

        StatusText.Text = $"Quelle: {_poller.Quelle.Anzeigename} · Stand {ergebnis.Zeitpunkt:HH:mm:ss}";

        // TODO (aus v7): bei neuen Einsätzen Toast + Signalton, aber nicht beim Erstabruf
        // if (!ergebnis.IstErstabruf && ergebnis.Aenderungen.Any(a => a.Art == AenderungsArt.Neu)) { ... }
    }
}
