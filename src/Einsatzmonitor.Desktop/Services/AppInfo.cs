using System;
using System.IO;
using System.Reflection;

namespace Einsatzmonitor.Desktop.Services;

public static class AppInfo
{
	public static string Version
	{
		get
		{
			Version version = Assembly.GetExecutingAssembly().GetName().Version;
			if (!(version == null))
			{
				return $"{version.Major}.{version.Minor}";
			}
			return "6.0";
		}
	}

	public static string EinstellungsOrdner => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FeuerwehrOOE");

	public static string DatenOrdner => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FeuerwehrOOE");
}
