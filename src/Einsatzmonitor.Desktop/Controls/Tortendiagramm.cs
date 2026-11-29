using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Einsatzmonitor.Desktop.Models;

using Einsatzmonitor.Quellen.Ooelfv;

namespace Einsatzmonitor.Desktop.Controls;

public sealed class Tortendiagramm : Canvas
{
	private const double Abstand = 9.0;

	private IReadOnlyList<ArtStatistik> _arten = Array.Empty<ArtStatistik>();

	private string? _hervorgehoben;

	public event Action<string>? StueckGeklickt;

	public Tortendiagramm()
	{
		ClipToBounds = false;
		SizeChanged += (object _, SizeChangedEventArgs _) =>
		{
			Zeichnen();
		};
	}

	public void Setzen(IReadOnlyList<ArtStatistik> arten, bool animieren)
	{
		_arten = arten;
		Zeichnen();
		if (animieren)
		{
			ScaleTransform scaleTransform = new ScaleTransform(0.86, 0.86);
			RenderTransformOrigin = new Point(0.5, 0.5);
			RenderTransform = scaleTransform;
			TimeSpan timeSpan = TimeSpan.FromMilliseconds(320.0);
			CubicEase easingFunction = new CubicEase
			{
				EasingMode = EasingMode.EaseOut
			};
			scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.86, 1.0, timeSpan)
			{
				EasingFunction = easingFunction
			});
			scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.86, 1.0, timeSpan)
			{
				EasingFunction = easingFunction
			});
			BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, timeSpan));
		}
	}

	public void Hervorheben(string? kategorie)
	{
		_hervorgehoben = kategorie;
		foreach (Path item in Children.OfType<Path>())
		{
			Verschieben(item, item.Tag is string text && text == kategorie);
		}
	}

	private void Zeichnen()
	{
		Children.Clear();
		double actualWidth = ActualWidth;
		double actualHeight = ActualHeight;
		double num = Math.Min(actualWidth, actualHeight) / 2.0 - 9.0;
		if (num < 12.0)
		{
			return;
		}
		Point point = new Point(actualWidth / 2.0, actualHeight / 2.0);
		int num2 = _arten.Sum((ArtStatistik a) => a.Anzahl);
		if (num2 == 0)
		{
			Ellipse ellipse = new Ellipse
			{
				Width = 2.0 * num,
				Height = 2.0 * num,
				StrokeThickness = 2.0,
				StrokeDashArray = new DoubleCollection { 3.0, 3.0 }
			};
			ellipse.SetResourceReference(Shape.StrokeProperty, "Brush.BorderStrong");
			Canvas.SetLeft(ellipse, point.X - num);
			Canvas.SetTop(ellipse, point.Y - num);
			Children.Add(ellipse);
			TextBlock textBlock = new TextBlock
			{
				Text = "Keine Einsätze",
				FontSize = 13.0
			};
			textBlock.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextTertiary");
			textBlock.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
			Canvas.SetLeft(textBlock, point.X - textBlock.DesiredSize.Width / 2.0);
			Canvas.SetTop(textBlock, point.Y - textBlock.DesiredSize.Height / 2.0);
			Children.Add(textBlock);
			return;
		}
		double num3 = -90.0;
		List<UIElement> list = new List<UIElement>();
		foreach (ArtStatistik art in _arten.Where((ArtStatistik a) => a.Anzahl > 0))
		{
			double num4 = 360.0 * (double)art.Anzahl / (double)num2;
			Geometry data = ((num4 >= 359.99) ? new EllipseGeometry(point, num, num) : Stueck(point, num, num3, num4));
			double num5 = (num3 + num4 / 2.0) * Math.PI / 180.0;
			Path pfad = new Path
			{
				Data = data,
				StrokeThickness = 2.5,
				StrokeLineJoin = PenLineJoin.Round,
				Cursor = Cursors.Hand,
				Tag = art.Kategorie,
				ToolTip = art.Hinweis,
				RenderTransform = new TranslateTransform()
			};
			pfad.SetResourceReference(Shape.FillProperty, art.Farbe);
			pfad.SetResourceReference(Shape.StrokeProperty, "Brush.Card");
			pfad.Resources["dx"] = Math.Cos(num5) * ((num4 >= 359.99) ? 0.0 : 7.0);
			pfad.Resources["dy"] = Math.Sin(num5) * ((num4 >= 359.99) ? 0.0 : 7.0);
			pfad.MouseEnter += (object _, MouseEventArgs _) =>
			{
				Verschieben(pfad, heraus: true);
			};
			pfad.MouseLeave += (object _, MouseEventArgs _) =>
			{
				Verschieben(pfad, pfad.Tag is string text && text == _hervorgehoben);
			};
			pfad.MouseLeftButtonUp += (object _, MouseButtonEventArgs e) =>
			{
				StueckGeklickt?.Invoke(art.Kategorie);
				e.Handled = true;
			};
			Children.Add(pfad);
			if (num4 >= 24.0)
			{
				TextBlock textBlock2 = new TextBlock
				{
					Text = art.AnteilText,
					FontSize = ((num > 90.0) ? 13.0 : 11.5),
					FontWeight = FontWeights.Bold,
					IsHitTestVisible = false
				};
				textBlock2.SetResourceReference(TextBlock.ForegroundProperty, art.TextFarbe);
				textBlock2.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
				double num6 = ((num4 >= 359.99) ? 0.0 : (num * 0.62));
				Canvas.SetLeft(textBlock2, point.X + Math.Cos(num5) * num6 - textBlock2.DesiredSize.Width / 2.0);
				Canvas.SetTop(textBlock2, point.Y + Math.Sin(num5) * num6 - textBlock2.DesiredSize.Height / 2.0);
				list.Add(textBlock2);
			}
			num3 += num4;
		}
		foreach (UIElement item in list)
		{
			Children.Add(item);
		}
		if (_hervorgehoben != null)
		{
			Hervorheben(_hervorgehoben);
		}
	}

	private static Geometry Stueck(Point mitte, double r, double startGrad, double bogenGrad)
	{
		double num = startGrad * Math.PI / 180.0;
		double num2 = (startGrad + bogenGrad) * Math.PI / 180.0;
		Point point = new Point(mitte.X + r * Math.Cos(num), mitte.Y + r * Math.Sin(num));
		Point point2 = new Point(mitte.X + r * Math.Cos(num2), mitte.Y + r * Math.Sin(num2));
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(mitte, isFilled: true, isClosed: true);
			streamGeometryContext.LineTo(point, isStroked: true, isSmoothJoin: true);
			streamGeometryContext.ArcTo(point2, new Size(r, r), 0.0, bogenGrad > 180.0, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: true);
		}
		streamGeometry.Freeze();
		return streamGeometry;
	}

	private static void Verschieben(Path pfad, bool heraus)
	{
		if (pfad.RenderTransform is TranslateTransform translateTransform)
		{
			double toValue = ((heraus && pfad.Resources["dx"] is double num) ? num : 0.0);
			double toValue2 = ((heraus && pfad.Resources["dy"] is double num2) ? num2 : 0.0);
			TimeSpan timeSpan = TimeSpan.FromMilliseconds(140.0);
			translateTransform.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(toValue, timeSpan));
			translateTransform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(toValue2, timeSpan));
		}
	}
}
