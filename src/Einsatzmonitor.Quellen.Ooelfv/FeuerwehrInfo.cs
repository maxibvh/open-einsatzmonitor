using System;

namespace Einsatzmonitor.Quellen.Ooelfv;

public sealed record FeuerwehrInfo(string Name, string Nummer)
{
	public bool HatNummer => Nummer.Length > 0;

	public string Anzeige
	{
		get
		{
			if (!Name.StartsWith("BtF", StringComparison.OrdinalIgnoreCase) && !Name.StartsWith("BF ", StringComparison.OrdinalIgnoreCase) && !Name.StartsWith("FF ", StringComparison.OrdinalIgnoreCase) && !Name.StartsWith("Feuerwehr", StringComparison.OrdinalIgnoreCase))
			{
				return "FF " + Name;
			}
			return Name;
		}
	}
}
