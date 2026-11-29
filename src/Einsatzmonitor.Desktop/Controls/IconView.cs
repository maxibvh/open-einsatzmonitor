using System;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace Einsatzmonitor.Desktop.Controls;

public sealed class IconView : FrameworkElement
{
	public static readonly DependencyProperty DataProperty;

	public static readonly DependencyProperty ForegroundProperty;

	public static readonly DependencyProperty StrokeThicknessProperty;

	public static readonly DependencyProperty FillProperty;

	public Geometry? Data
	{
		get
		{
			return (Geometry)GetValue(DataProperty);
		}
		set
		{
			SetValue(DataProperty, value);
		}
	}

	public Brush Foreground
	{
		get
		{
			return (Brush)GetValue(ForegroundProperty);
		}
		set
		{
			SetValue(ForegroundProperty, value);
		}
	}

	public double StrokeThickness
	{
		get
		{
			return (double)GetValue(StrokeThicknessProperty);
		}
		set
		{
			SetValue(StrokeThicknessProperty, value);
		}
	}

	public Brush? Fill
	{
		get
		{
			return (Brush)GetValue(FillProperty);
		}
		set
		{
			SetValue(FillProperty, value);
		}
	}

	static IconView()
	{
		DataProperty = DependencyProperty.Register("Data", typeof(Geometry), typeof(IconView), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
		ForegroundProperty = TextElement.ForegroundProperty.AddOwner(typeof(IconView), new FrameworkPropertyMetadata(Brushes.Gray, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));
		StrokeThicknessProperty = DependencyProperty.Register("StrokeThickness", typeof(double), typeof(IconView), new FrameworkPropertyMetadata(2.0, FrameworkPropertyMetadataOptions.AffectsRender));
		FillProperty = DependencyProperty.Register("Fill", typeof(Brush), typeof(IconView), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
		FrameworkElement.WidthProperty.OverrideMetadata(typeof(IconView), new FrameworkPropertyMetadata(16.0));
		FrameworkElement.HeightProperty.OverrideMetadata(typeof(IconView), new FrameworkPropertyMetadata(16.0));
		UIElement.SnapsToDevicePixelsProperty.OverrideMetadata(typeof(IconView), new FrameworkPropertyMetadata(true));
	}

	protected override Size MeasureOverride(Size availableSize)
	{
		return new Size(0.0, 0.0);
	}

	protected override void OnRender(DrawingContext dc)
	{
		Geometry data = Data;
		if (data == null)
		{
			return;
		}
		double actualWidth = ActualWidth;
		double actualHeight = ActualHeight;
		if (!(actualWidth <= 0.0) && !(actualHeight <= 0.0))
		{
			double num = Math.Min(actualWidth, actualHeight) / 24.0;
			dc.PushTransform(new TranslateTransform((actualWidth - 24.0 * num) / 2.0, (actualHeight - 24.0 * num) / 2.0));
			dc.PushTransform(new ScaleTransform(num, num));
			Pen pen = null;
			if (StrokeThickness > 0.0 && Foreground != null)
			{
				pen = new Pen(Foreground, StrokeThickness)
				{
					StartLineCap = PenLineCap.Round,
					EndLineCap = PenLineCap.Round,
					LineJoin = PenLineJoin.Round
				};
			}
			dc.DrawGeometry(Fill, pen, data);
			dc.Pop();
			dc.Pop();
		}
	}
}
