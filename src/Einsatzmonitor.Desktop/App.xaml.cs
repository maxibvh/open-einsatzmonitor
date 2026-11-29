using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Einsatzmonitor.Desktop.Services;

namespace Einsatzmonitor.Desktop;

public partial class App : Application
{
	private const string MutexName = "Local\\FeuerwehrOOE.Einsatzmonitor";

	private const string ZeigenSignalName = "Local\\FeuerwehrOOE.Einsatzmonitor.Zeigen";

	private Mutex? _mutex;

	private bool _besitztMutex;

	private EventWaitHandle? _zeigenSignal;

	private bool _fehlerDialogOffen;

	public static AppSettings Einstellungen { get; private set; } = new AppSettings();

	protected override void OnStartup(StartupEventArgs e)
	{
		_mutex = new Mutex(initiallyOwned: true, "Local\\FeuerwehrOOE.Einsatzmonitor", out _besitztMutex);
		if (!_besitztMutex)
		{
			try
			{
				using EventWaitHandle eventWaitHandle = EventWaitHandle.OpenExisting("Local\\FeuerwehrOOE.Einsatzmonitor.Zeigen");
				eventWaitHandle.Set();
			}
			catch
			{
			}
			Shutdown();
			return;
		}
		_zeigenSignal = new EventWaitHandle(initialState: false, EventResetMode.AutoReset, "Local\\FeuerwehrOOE.Einsatzmonitor.Zeigen");
		Thread thread = new Thread(() =>
		{
			while (_zeigenSignal.WaitOne())
			{
				Dispatcher.BeginInvoke((Action)(() =>
				{
					(MainWindow as MainWindow)?.FensterZeigen();
				}));
			}
		});
		thread.IsBackground = true;
		thread.Name = "Einzelinstanz";
		thread.Start();
		DispatcherUnhandledException += UnbehandelterFehler;
		AppDomain.CurrentDomain.UnhandledException += (object _, UnhandledExceptionEventArgs ex) =>
		{
			Log.Fehler("Unbehandelt", ex.ExceptionObject as Exception);
		};
		TaskScheduler.UnobservedTaskException += (object? _, UnobservedTaskExceptionEventArgs ex) =>
		{
			Log.Fehler("Hintergrundaufgabe", ex.Exception);
			ex.SetObserved();
		};
		base.OnStartup(e);
		Log.Info("Start v" + AppInfo.Version);
		Einstellungen = AppSettings.Laden();
		ThemeManager.Anwenden(Einstellungen.Theme);
		bool imHintergrundStarten = e.Args.Any((string a) => string.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase));
		MainWindow mainWindow = (MainWindow)(MainWindow = new MainWindow());
		mainWindow.Starten(imHintergrundStarten);
	}

	private void UnbehandelterFehler(object sender, DispatcherUnhandledExceptionEventArgs e)
	{
		Log.Fehler("Oberfläche", e.Exception);
		e.Handled = true;
		if (!_fehlerDialogOffen)
		{
			_fehlerDialogOffen = true;
			MessageBox.Show("Es ist ein unerwarteter Fehler aufgetreten. Das Programm läuft weiter.\n\n" + e.Exception.Message + "\n\nDetails stehen im Protokoll:\n" + Log.Datei, "Einsatzmonitor OÖ", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			_fehlerDialogOffen = false;
		}
	}

	protected override void OnExit(ExitEventArgs e)
	{
		try
		{
			if (_besitztMutex)
			{
				_mutex?.ReleaseMutex();
			}
		}
		catch
		{
		}
		_mutex?.Dispose();
		base.OnExit(e);
	}
}
