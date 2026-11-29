using System;
using System.Collections.Generic;
using System.Linq;
using Einsatzmonitor.Desktop.Models;

using Einsatzmonitor.Quellen.Ooelfv;

namespace Einsatzmonitor.Desktop.Services;

public sealed class NeuErkennung
{
	public static readonly TimeSpan HervorhebungsDauer = TimeSpan.FromMinutes(15.0);

	private readonly Dictionary<string, DateTime> _erstGesehen = new Dictionary<string, DateTime>();

	private DateTime? _basis;

	public List<EinsatzDaten> Verarbeiten(IEnumerable<EinsatzDaten> laufend)
	{
		DateTime jetzt = DateTime.Now;
		List<EinsatzDaten> list = new List<EinsatzDaten>();
		foreach (EinsatzDaten item in laufend)
		{
			if (!string.IsNullOrEmpty(item.Id) && !_erstGesehen.ContainsKey(item.Id))
			{
				_erstGesehen[item.Id] = jetzt;
				if (_basis.HasValue)
				{
					list.Add(item);
				}
			}
		}
		DateTime valueOrDefault = _basis.GetValueOrDefault();
		if (!_basis.HasValue)
		{
			valueOrDefault = jetzt;
			_basis = valueOrDefault;
		}
		if (_erstGesehen.Count > 3000)
		{
			foreach (string item2 in (from p in _erstGesehen
				where jetzt - p.Value > TimeSpan.FromDays(3.0)
				select p.Key).ToList())
			{
				_erstGesehen.Remove(item2);
			}
		}
		return list;
	}

	public bool IstNeu(string id)
	{
		DateTime? basis = _basis;
		if (basis.HasValue)
		{
			DateTime valueOrDefault = basis.GetValueOrDefault();
			if (_erstGesehen.TryGetValue(id, out var value) && value > valueOrDefault)
			{
				return DateTime.Now - value < HervorhebungsDauer;
			}
		}
		return false;
	}
}
