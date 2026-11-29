using System;
using System.Drawing;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Resources;

namespace Einsatzmonitor.Desktop.Services;

public sealed class TrayService : IDisposable
{
	private NotifyIcon? _symbol;

	private ToolStripMenuItem? _menueBenachrichtigungen;

	private ToolStripMenuItem? _menueTon;

	private string? _letzteEinsatzId;

	public bool IstAktiv => _symbol != null;

	public event Action? OeffnenGewuenscht;

	public event Action? AktualisierenGewuenscht;

	public event Action? BeendenGewuenscht;

	public event Action<string?>? BenachrichtigungGeklickt;

	public event Action<bool>? BenachrichtigungenGeaendert;

	public event Action<bool>? TonGeaendert;

	public void Erstellen(bool benachrichtigungen, bool ton)
	{
		try
		{
			StreamResourceInfo resourceStream = System.Windows.Application.GetResourceStream(new Uri("Assets/app.ico", UriKind.Relative));
			if (resourceStream == null)
			{
				return;
			}
			Icon icon;
			using (resourceStream.Stream)
			{
				icon = new Icon(resourceStream.Stream, SystemInformation.SmallIconSize);
			}
			ContextMenuStrip contextMenuStrip = new ContextMenuStrip
			{
				ShowImageMargin = false,
				ShowCheckMargin = true
			};
			ToolStripMenuItem toolStripMenuItem = new ToolStripMenuItem("Einsatzmonitor öffnen");
			toolStripMenuItem.Font = new Font(toolStripMenuItem.Font, System.Drawing.FontStyle.Bold);
			toolStripMenuItem.Click += (object? _, EventArgs _) =>
			{
				OeffnenGewuenscht?.Invoke();
			};
			ToolStripMenuItem toolStripMenuItem2 = new ToolStripMenuItem("Jetzt aktualisieren");
			toolStripMenuItem2.Click += (object? _, EventArgs _) =>
			{
				AktualisierenGewuenscht?.Invoke();
			};
			_menueBenachrichtigungen = new ToolStripMenuItem("Benachrichtigungen")
			{
				CheckOnClick = true,
				Checked = benachrichtigungen
			};
			_menueBenachrichtigungen.CheckedChanged += (object? _, EventArgs _) =>
			{
				BenachrichtigungenGeaendert?.Invoke(_menueBenachrichtigungen.Checked);
			};
			_menueTon = new ToolStripMenuItem("Ton bei neuen Einsätzen")
			{
				CheckOnClick = true,
				Checked = ton
			};
			_menueTon.CheckedChanged += (object? _, EventArgs _) =>
			{
				TonGeaendert?.Invoke(_menueTon.Checked);
			};
			ToolStripMenuItem toolStripMenuItem3 = new ToolStripMenuItem("Beenden");
			toolStripMenuItem3.Click += (object? _, EventArgs _) =>
			{
				BeendenGewuenscht?.Invoke();
			};
			contextMenuStrip.Items.Add(toolStripMenuItem);
			contextMenuStrip.Items.Add(toolStripMenuItem2);
			contextMenuStrip.Items.Add(new ToolStripSeparator());
			contextMenuStrip.Items.Add(_menueBenachrichtigungen);
			contextMenuStrip.Items.Add(_menueTon);
			contextMenuStrip.Items.Add(new ToolStripSeparator());
			contextMenuStrip.Items.Add(toolStripMenuItem3);
			_symbol = new NotifyIcon
			{
				Icon = icon,
				Text = "Einsatzmonitor OÖ",
				ContextMenuStrip = contextMenuStrip,
				Visible = true
			};
			_symbol.MouseClick += (object? _, MouseEventArgs e) =>
			{
				if (e.Button == MouseButtons.Left)
				{
					OeffnenGewuenscht?.Invoke();
				}
			};
			_symbol.BalloonTipClicked += (object? _, EventArgs _) =>
			{
				BenachrichtigungGeklickt?.Invoke(_letzteEinsatzId);
			};
		}
		catch (Exception ex)
		{
			Log.Fehler("Infobereich-Symbol", ex);
			_symbol?.Dispose();
			_symbol = null;
		}
	}

	public void HinweisSetzen(string text)
	{
		if (_symbol == null)
		{
			return;
		}
		try
		{
			_symbol.Text = Kuerzen(text, 120);
		}
		catch
		{
		}
	}

	public void ZustandSetzen(bool benachrichtigungen, bool ton)
	{
		if (_menueBenachrichtigungen != null && _menueBenachrichtigungen.Checked != benachrichtigungen)
		{
			_menueBenachrichtigungen.Checked = benachrichtigungen;
		}
		if (_menueTon != null && _menueTon.Checked != ton)
		{
			_menueTon.Checked = ton;
		}
	}

	public void Benachrichtigen(string titel, string text, string? einsatzId, bool wichtig)
	{
		if (_symbol == null)
		{
			return;
		}
		try
		{
			_letzteEinsatzId = einsatzId;
			_symbol.ShowBalloonTip(8000, Kuerzen(titel, 60), Kuerzen(text, 250), (!wichtig) ? ToolTipIcon.Info : ToolTipIcon.Warning);
		}
		catch (Exception ex)
		{
			Log.Fehler("Benachrichtigung", ex);
		}
	}

	private static string Kuerzen(string s, int max)
	{
		if (s.Length > max)
		{
			return s.Substring(0, max - 1) + "…";
		}
		return s;
	}

	public void Dispose()
	{
		if (_symbol != null)
		{
			try
			{
				_symbol.Visible = false;
				_symbol.ContextMenuStrip?.Dispose();
				_symbol.Icon?.Dispose();
				_symbol.Dispose();
			}
			catch
			{
			}
			_symbol = null;
		}
	}
}
