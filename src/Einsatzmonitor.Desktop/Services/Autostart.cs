using System;
using Microsoft.Win32;

namespace Einsatzmonitor.Desktop.Services;

public static class Autostart
{
	private const string RunSchluessel = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

	private const string Name = "FeuerwehrOOE_Einsatzmonitor";

	public static bool IstAktiv()
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run");
			return registryKey?.GetValue("FeuerwehrOOE_Einsatzmonitor") is string;
		}
		catch
		{
			return false;
		}
	}

	public static bool Setzen(bool an)
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run");
			if (an)
			{
				string processPath = Environment.ProcessPath;
				if (string.IsNullOrEmpty(processPath))
				{
					return false;
				}
				registryKey.SetValue("FeuerwehrOOE_Einsatzmonitor", "\"" + processPath + "\" --tray");
			}
			else
			{
				registryKey.DeleteValue("FeuerwehrOOE_Einsatzmonitor", throwOnMissingValue: false);
			}
			return true;
		}
		catch (Exception ex)
		{
			Log.Fehler("Autostart", ex);
			return false;
		}
	}
}
