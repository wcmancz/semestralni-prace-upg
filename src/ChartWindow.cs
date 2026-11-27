using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using DefaultNamespace;
using System;
using System.Globalization;
using System.Linq;

namespace SpaceTraffic;

/// <summary>Graf skladu vybraného tělesa v čase (osy, mřížka, čára).</summary>
public class ChartControl : Control
{
    private SpaceBodies? body;
    private static readonly Pen axis_pen = new(Brushes.White, 1.5);
    private static readonly Pen grid_pen = new(new SolidColorBrush(Color.FromRgb(70, 70, 70)), 1);
    private static readonly Pen line_pen = new(Brushes.DeepSkyBlue, 2);

    public ChartControl()
    {
        // graf se pravidelně překresluje, aby rostl s časem
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        timer.Tick += (_, _) => InvalidateVisual();
        timer.Start();
    }

    /// <summary>Nastaví těleso, jehož sklad se zobrazuje.</summary>
    public void SetBody(SpaceBodies newBody)
    {
        body = newBody;
        InvalidateVisual();
    }

    /// <summary>Vytvoří text pro vykreslení v grafu.</summary>
    private static FormattedText Text(string s, double size, IBrush brush)
    {
        return new FormattedText(
            s,
            CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            new Typeface("Inter"),
            size,
            brush);
    }

    // "pěkný" krok na ose (1, 2, 5, 10, 20, 50, ...), nejméně 1
    private static double NiceStep(double range, int ticks)
    {
        double raw = range / ticks;
        double mag = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        double n = raw / mag;
        double f;
        if (n <= 1)
        {
            f = 1;
        }
        else if (n <= 2)
        {
            f = 2;
        }
        else if (n <= 5)
        {
            f = 5;
        }
        else
        {
            f = 10;
        }
        return Math.Max(1, f * mag);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        context.FillRectangle(Brushes.Black, new Rect(Bounds.Size));

        if (body == null)
        {
            context.DrawText(Text("Klikni na těleso", 14, Brushes.Gray), new Point(20, 20));
            return;
        }

        var data = body.GetHistory();
        if (data.Count == 0) return;

        const double left = 70;
        const double right = 20;
        const double top = 45;
        const double bottom = 55;
        var plot = new Rect(left, top, Bounds.Width - left - right, Bounds.Height - top - bottom);
        if (plot.Width < 10 || plot.Height < 10) return;

        // rozsah os
        double xMax = Math.Max(1, data.Count - 1);
        double maxValue = Math.Max(1, data.Max());
        double yStep = NiceStep(maxValue, 5);
        double yMax = Math.Ceiling(maxValue / yStep) * yStep;
        double xStep = NiceStep(xMax, 8);

        // název grafu
        var title = Text($"{body.GetName()} - sklad v čase (nyní: {data[^1]})", 14, Brushes.White);
        context.DrawText(title, new Point(left, 10));

        // mřížka a popisky osy Y
        for (double v = 0; v <= yMax + 1e-9; v += yStep)
        {
            double y = plot.Bottom - v / yMax * plot.Height;
            context.DrawLine(grid_pen, new Point(plot.Left, y), new Point(plot.Right, y));
            var t = Text(v.ToString("0", CultureInfo.InvariantCulture), 12, Brushes.White);
            context.DrawText(t, new Point(plot.Left - 8 - t.Width, y - t.Height / 2));
        }

        // mřížka a popisky osy X
        for (double v = 0; v <= xMax + 1e-9; v += xStep)
        {
            double x = plot.Left + v / xMax * plot.Width;
            context.DrawLine(grid_pen, new Point(x, plot.Top), new Point(x, plot.Bottom));
            var t = Text(v.ToString("0", CultureInfo.InvariantCulture), 12, Brushes.White);
            context.DrawText(t, new Point(x - t.Width / 2, plot.Bottom + 6));
        }

        // osy
        context.DrawLine(axis_pen, new Point(plot.Left, plot.Bottom), new Point(plot.Right, plot.Bottom));
        context.DrawLine(axis_pen, new Point(plot.Left, plot.Top), new Point(plot.Left, plot.Bottom));

        // názvy os
        var xLabel = Text("Čas [dny od 21. 9. 2026]", 13, Brushes.White);
        context.DrawText(xLabel, new Point(plot.Left + plot.Width / 2 - xLabel.Width / 2, Bounds.Height - 25));

        var yLabel = Text("Počet jednotek ve skladu", 13, Brushes.White);
        var rotation = Matrix.CreateRotation(-Math.PI / 2)
                     * Matrix.CreateTranslation(8, plot.Top + plot.Height / 2 + yLabel.Width / 2);
        using (context.PushTransform(rotation))
        {
            context.DrawText(yLabel, new Point(0, 0));
        }

        // čára grafu
        Point PointAt(int i) => new(
            plot.Left + i / xMax * plot.Width,
            plot.Bottom - data[i] / yMax * plot.Height);

        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(PointAt(0), false);
            for (int i = 1; i < data.Count; i++)
            {
                ctx.LineTo(PointAt(i));
            }
            ctx.EndFigure(false);
        }
        context.DrawGeometry(null, line_pen, geometry);
        context.DrawEllipse(Brushes.DeepSkyBlue, null, PointAt(data.Count - 1), 3, 3);
    }
}