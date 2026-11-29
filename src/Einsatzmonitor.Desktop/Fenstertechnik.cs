using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace Einsatzmonitor.Desktop;

internal static class Fenstertechnik
{
	private struct FLASHWINFO
	{
		public uint cbSize;

		public nint hwnd;

		public uint dwFlags;

		public uint uCount;

		public uint dwTimeout;
	}

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(nint hwnd, int attribut, ref int wert, int groesse);

	[DllImport("user32.dll")]
	private static extern int GetSystemMetrics(int index);

	[DllImport("user32.dll")]
	private static extern bool FlashWindowEx(ref FLASHWINFO info);

	public static void Blinken(Window fenster)
	{
		try
		{
			FLASHWINFO info = new FLASHWINFO
			{
				hwnd = new WindowInteropHelper(fenster).Handle,
				dwFlags = 14u,
				uCount = uint.MaxValue,
				dwTimeout = 0u
			};
			info.cbSize = (uint)Marshal.SizeOf(info);
			if (info.hwnd != IntPtr.Zero)
			{
				FlashWindowEx(ref info);
			}
		}
		catch
		{
		}
	}

	public static void DunklerRahmen(Window fenster, bool dunkel)
	{
		try
		{
			nint handle = new WindowInteropHelper(fenster).Handle;
			if (handle != IntPtr.Zero)
			{
				int wert = (dunkel ? 1 : 0);
				if (DwmSetWindowAttribute(handle, 20, ref wert, 4) != 0)
				{
					DwmSetWindowAttribute(handle, 19, ref wert, 4);
				}
				int wert2 = (dunkel ? 1708712 : 1774790);
				DwmSetWindowAttribute(handle, 34, ref wert2, 4);
			}
		}
		catch
		{
		}
	}

	public static Thickness RandBeiMaximiert(Window fenster)
	{
		try
		{
			double num = GetSystemMetrics(32) + GetSystemMetrics(92);
			double dpiScaleX = VisualTreeHelper.GetDpi(fenster).DpiScaleX;
			return new Thickness((num > 0.0) ? (num / Math.Max(dpiScaleX, 1.0)) : 7.0);
		}
		catch
		{
			return new Thickness(7.0);
		}
	}
}
