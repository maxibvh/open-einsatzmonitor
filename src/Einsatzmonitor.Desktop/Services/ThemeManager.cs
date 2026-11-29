using System;
using System.Collections.ObjectModel;
using System.Windows;

namespace Einsatzmonitor.Desktop.Services;

public static class ThemeManager
{
	public static bool IstDunkel { get; private set; } = true;

	public static event Action? Geaendert;

	public static void Anwenden(string theme)
	{
		bool flag = !string.Equals(theme, "Hell", StringComparison.OrdinalIgnoreCase);
		Collection<ResourceDictionary> mergedDictionaries = Application.Current.Resources.MergedDictionaries;
		ResourceDictionary resourceDictionary = new ResourceDictionary
		{
			Source = new Uri(flag ? "Themes/Dark.xaml" : "Themes/Light.xaml", UriKind.Relative)
		};
		if (mergedDictionaries.Count > 0)
		{
			mergedDictionaries[0] = resourceDictionary;
		}
		else
		{
			mergedDictionaries.Insert(0, resourceDictionary);
		}
		IstDunkel = flag;
		Geaendert?.Invoke();
	}
}
