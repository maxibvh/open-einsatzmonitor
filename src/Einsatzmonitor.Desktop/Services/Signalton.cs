using System;
using System.Media;
using System.Windows;
using System.Windows.Resources;

namespace Einsatzmonitor.Desktop.Services;

public static class Signalton
{
	private static SoundPlayer? _spieler;

	public static void Spielen(string name)
	{
		try
		{
			StreamResourceInfo resourceStream = Application.GetResourceStream(new Uri("Assets/" + name + ".wav", UriKind.Relative));
			if (resourceStream != null)
			{
				_spieler?.Stop();
				_spieler?.Dispose();
				_spieler = new SoundPlayer(resourceStream.Stream);
				_spieler.Load();
				_spieler.Play();
			}
		}
		catch (Exception ex)
		{
			Log.Info("Ton konnte nicht abgespielt werden: " + ex.Message);
		}
	}
}
