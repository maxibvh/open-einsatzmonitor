using System;
using System.Collections.Generic;
using System.IO;

namespace Einsatzmonitor.Desktop.Services;

public static class Log
{
	private static readonly object Sperre = new object();

	public static string Datei => Path.Combine(AppInfo.DatenOrdner, "protokoll.log");

	public static void Info(string text)
	{
		Schreiben("INFO", text);
	}

	public static void Fehler(string wo, Exception? ex)
	{
		Schreiben("FEHLER", $"{wo}: {ex}");
	}

	public static string Kette(Exception ex)
	{
		List<string> list = new List<string>();
		Exception ex2 = ex;
		while (ex2 != null && list.Count < 6)
		{
			list.Add(ex2.GetType().Name + ": " + ex2.Message);
			ex2 = ex2.InnerException;
		}
		return string.Join(" → ", list);
	}

	private static void Schreiben(string stufe, string text)
	{
		try
		{
			lock (Sperre)
			{
				Directory.CreateDirectory(AppInfo.DatenOrdner);
				FileInfo fileInfo = new FileInfo(Datei);
				if (fileInfo.Exists && fileInfo.Length > 1000000)
				{
					File.Move(Datei, Datei + ".alt", overwrite: true);
				}
				File.AppendAllText(Datei, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{stufe}] {text}{Environment.NewLine}");
			}
		}
		catch
		{
		}
	}
}
