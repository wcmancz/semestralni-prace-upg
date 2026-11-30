using Avalonia;
using Avalonia.Media;
using Avalonia.Metadata;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace SpaceTraffic;

public class SpaceObjects
{
    private readonly LabelLayer labels;
    // k vykreslení 
    private static readonly Pen orbit_pen = new(Brushes.Gray, 1); // orbit
    private static readonly Pen arrow_pen = new(Brushes.White, 1.5) // šipka ukazující zda loď nakládá nebo vykládá
    {
        LineJoin = PenLineJoin.Miter,
        LineCap = PenLineCap.Round,
    };
    private static readonly Pen traveled_pen = new(Brushes.LimeGreen, 2); // trať, kterou loď uplula
    private static readonly Pen planned_pen = new(Brushes.Gold, 1.5, DashStyle.Dash); // plánovaná trať
    private static readonly Pen selected_pen = new(Brushes.Gold, 1.5);
    private static readonly Pen legend_pen = new(Brushes.White, 1);


    public SpaceObjects(LabelLayer labels)
    {
        this.labels = labels;
    }

    public void DrawBodies(
        DrawingContext context, 
        IEnumerable<SpaceBodies> objs, 
        double day, 
        Point center, 
        double scale, 
        double sizeFactor)
    {
        foreach (var obj in objs)
        {
            var (x, y) = obj.GetPositionAt(day);
            var position = new Point(center.X + x * scale, center.Y - y * scale);

            double planet_radius = Math.Max(2, obj.GetSize() * scale * sizeFactor);
            double planet_orbit_radius = obj.GetOrbitRadius() * scale;

            var parent = obj.GetParent();

            // vykreslení orbit těles
            if (parent != null && obj.GetBallType() != "asteroid")
            {
                var (px, py) = parent.GetPositionAt(day);
                var orbit_position = new Point(center.X + px * scale, center.Y - py * scale);
                // vykreslení orbitu
                context.DrawEllipse(null, orbit_pen, orbit_position, planet_orbit_radius, planet_orbit_radius);
            }

            IBrush planet_brush = obj.GetBallType() switch
            {
                "planet" => obj.GetName() switch
                {
                    "Earth" => Brushes.Green,
                    "Mars" => Brushes.Red,
                    "Jupiter" or "Saturn" => Brushes.Orange,
                    _ => Brushes.Black
                },
                "moon" => Brushes.Gray,
                "star" => Brushes.Gold,
                "asteroid" => Brushes.Brown,
                _ => Brushes.Black
            };
            // vykreslení těles a jejich bublina
            context.DrawEllipse(planet_brush, null, position, planet_radius, planet_radius);
            if (obj.GetBallType() != "star")
            {   // vykreslení pouze těles co nejsou hvězda zatím
                labels.Add($"{obj.GetName()}\nsklad: {obj.GetWarehouse()} / {obj.GetCapacity()}",
                   new Point(position.X + planet_radius, position.Y - planet_radius),
                   Math.Min(1.0, (double)obj.GetWarehouse() / obj.GetCapacity()), Brushes.DeepSkyBlue);
            }

        }
    }
    public void DrawShips(DrawingContext context, IEnumerable<Ship> ships, Point center, double scale,
                      Ship? selected, double day, DateTime now)
    {
        foreach (var ship in ships)
        {
            // přilepení lodě k tělesu
            var (x, y) = ship.GetPosition();
            var position = new Point(center.X + x * scale, center.Y - y * scale);
            context.DrawRectangle(Brushes.White, null, new Rect(position.X - 3, position.Y - 3, 6, 6));

            // zvýraznění vybrané lodi
            if (ship == selected)
            {
                context.DrawEllipse(null, selected_pen, position, 10, 10);
            }

            var top = new Point(position.X - 12, position.Y -9);
            var bottom = new Point(position.X - 12, position.Y +9);

            if (ship.IsLoading())
            {
                DrawArrow(context, bottom, top, 7);
            }
            else if (ship.IsUnloading())
            {
                DrawArrow(context, top, bottom, 7);
            }

            // informace k bublince
            string status = ship.IsFlying()
                ? $"letí k: {ship.GetTargetName()}"
                : $"na: {ship.GetCurrentName()}";

            // ETA jen u vybrané letící lodi
            string eta = "";
            if (ship == selected && ship.GetEtaDays(day) is double days)
            {
                eta = $"\nETA: {now.AddDays(days):d. M. yyyy} (za {days:0.0} dne)";
            }
            // přidání do labels
                labels.Add($"{ship.GetName()}\nnáklad: {ship.GetCargo()}/{ship.GetCapacity()}\n{status}{eta}",
                       new Point(position.X + 3, position.Y - 3),
                       (double)ship.GetCargo() / ship.GetCapacity(), Brushes.LimeGreen);
        }
    }

    public void DrawTrajectory(DrawingContext context, Ship ship, double day, Point center, double scale)
    {
        var trail = ship.GetTrail();
        if (!ship.IsFlying() || trail.Count == 0) return;

        Point ToScreen(double wx, double wy) => new(center.X + wx * scale, center.Y - wy * scale);

        var (cx, cy) = ship.GetPosition();
        var current = ToScreen(cx, cy);

        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(ToScreen(trail[0].X, trail[0].Y), false);
            for (int i = 1; i < trail.Count; i++)
            {
                ctx.LineTo(ToScreen(trail[i].X, trail[i].Y));
            }
            ctx.LineTo(current);
            ctx.EndFigure(false);
        }
        context.DrawGeometry(null, traveled_pen, geometry);

        var targetPos = ship.GetTargetPosition(day);
        if(targetPos != null)
        {
            context.DrawLine(planned_pen, current, ToScreen(targetPos.Value.X, targetPos.Value.Y));
        }
        context.DrawEllipse(null, traveled_pen, ToScreen(trail[0].X, trail[0].Y), 4, 4);

    }

    public void DrawArrow(DrawingContext context, Point A, Point B, double tip_length)
    {
        Vector u = B - A;
        double len = Math.Sqrt(u.X * u.X + u.Y * u.Y);
        if (len == 0) return;
        u = new Vector(u.X / len, u.Y / len);

        Point C = B - u * tip_length;
        double d = 0.25 * tip_length * 2;
        Vector v = new Vector(-u.Y, u.X);

        Point D = C + v * d;
        Point E = C - v * d;

        context.DrawLine(arrow_pen, A, B);

        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(D, false);
            ctx.LineTo(B);
            ctx.LineTo(E);
            ctx.EndFigure(false);
        }
        context.DrawGeometry(null, arrow_pen, geometry);
    }

    public void DrawHeatMap(DrawingContext context, HeatMap heat, Point center, double scale)
    {
        if (heat.Max > 0)
        {
            double size = heat.Cell * scale;
            for (int cx = 0; cx < heat.Size; cx++)
            {
                for (int cy = 0; cy < heat.Size; cy++)
                {
                    int count = heat.GetCount(cx, cy);
                    if (count == 0) continue;

                    double worldX = -heat.Extent + cx * heat.Cell;
                    double worldY = -heat.Extent + cy * heat.Cell;

                    var rect = new Rect(center.X + worldX * scale, center.Y - (worldY + heat.Cell) * scale, size + 1, size + 1);

                    double t = heat.Max > 1 ? (double)(count - 1) / (heat.Max - 1) : 1;
                    context.FillRectangle(new SolidColorBrush(HeatColor(t)), rect);
                }
            }
        }
    }

    private static FormattedText MakeText(string text, double size)
    {
        return new FormattedText(
            text,
            CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            new Typeface("Inter"),
            size,
            Brushes.White);
    }

    public void DrawHeatLegend(DrawingContext context, HeatMap heat)
    {
        const double x0 = 10;
        const double y0 = 40;
        const int width = 160;
        const double barY = y0 + 36;

        context.DrawText(MakeText("Mapa průletů lodí", 13), new Point(x0, y0));
        context.DrawText(MakeText("počet průletů buňkou (bez barvy = žádný průlet) [od 21. 9. 2026]", 11), new Point(x0, y0 + 16));

        for (int i = 0; i< width; i++)
        {
            context.FillRectangle(new SolidColorBrush(HeatColor(i / (width - 1.0))), new Rect(x0 + i, barY, 1, 12));
        }
        context.DrawRectangle(null, legend_pen, new Rect(x0, barY, width, 12));

        int top = Math.Max(1, heat.Max);
        var min = MakeText("1", 11);
        var mid = MakeText(((1 + top) / 2.0).ToString("0.#"), 11);
        var max = MakeText(top.ToString(), 11);
        context.DrawText(min, new Point(x0, barY + 14));
        context.DrawText(mid, new Point(x0 + width / 2.0 - mid.Width / 2, barY + 14));
        context.DrawText(max, new Point(x0 + width - max.Width, barY + 14));
    }

private static Color HeatColor(double t)
    {
        double h = (1 - t) * 4;
        int i = (int)Math.Floor(h);
        byte up = (byte)(255 * (h - i));
        byte down = (byte)(255 * (1 - (h - i)));

        return i switch
        {
            0 => Color.FromArgb(150, 255, up, 0),
            1 => Color.FromArgb(150, down, 255, 0),
            2 => Color.FromArgb(150, 0, 255, up),
            3 => Color.FromArgb(150, 0, down, 255),
            _ => Color.FromArgb(150, 0, 0, 255)
        };
    }

    public void DrawDate(DrawingContext context, DateTime date)
    {
        var formatted = new FormattedText(
            $"{date:d. M. yyyy}",
            CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            new Typeface("Inter"),
            16,
            Brushes.White);
        context.DrawText(formatted, new Point(10, 10));
    }
}