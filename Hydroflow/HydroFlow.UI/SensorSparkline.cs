/*
 * File: SensorSparkline.cs
 * Author: Jacob Fonseca
 * Project: HydroFlow SCADA
 * Task: HF-99
 *
 * Draws a sensor's bounded live history using the real packet timestamps.
 */
using System.Windows;
using System.Windows.Media;
using HydroFlow.Controller.Dashboard;

namespace HydroFlow.UI;

public sealed class SensorSparkline : FrameworkElement
{
    public static readonly DependencyProperty PointsProperty = DependencyProperty.Register(
        nameof(Points), typeof(IReadOnlyList<SensorTrendPoint>), typeof(SensorSparkline),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public IReadOnlyList<SensorTrendPoint>? Points
    {
        get => (IReadOnlyList<SensorTrendPoint>?)GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    protected override void OnRender(DrawingContext drawing)
    {
        base.OnRender(drawing);
        var points = Points;
        if (points is null || points.Count < 2 || ActualWidth < 8 || ActualHeight < 8)
            return;

        double min = points.Min(p => p.Value), max = points.Max(p => p.Value);
        double span = max - min;
        double duration = (points[^1].Timestamp - points[0].Timestamp).TotalSeconds;
        if (duration <= 0) return;
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            for (int i = 0; i < points.Count; i++)
            {
                double x = 3 + (ActualWidth - 6) * (points[i].Timestamp - points[0].Timestamp).TotalSeconds / duration;
                double y = span == 0 ? ActualHeight / 2 : 3 + (ActualHeight - 6) * (1 - (points[i].Value - min) / span);
                var point = new Point(x, y);
                if (i == 0) context.BeginFigure(point, false, false);
                else context.LineTo(point, true, false);
            }
        }
        geometry.Freeze();
        var brush = TryFindResource("AccentBrush") as Brush ?? Brushes.ForestGreen;
        drawing.DrawGeometry(null, new Pen(brush, 2), geometry);
    }
}
