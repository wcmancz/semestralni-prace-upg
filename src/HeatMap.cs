using DefaultNamespace;
using System;
using System.Collections.Generic;

namespace SpaceTraffic;

public class HeatMap
{
    private readonly int[,] counts;
    private readonly Dictionary<Ship, (double X, double Y)> lastPos = new();
    private readonly Dictionary<Ship, (int Cx, int Cy)> lastCell = new();

    public int Size { get; }
    public double Extent { get; }
    public double Cell { get; }
    public int Max { get; private set; }
    
    public HeatMap(double extent, int size)
    {
        Extent = extent;
        Size = size;
        Cell = 2* extent/size;
        counts = new int[size, size];
    }

    public int GetCount(int cx, int cy) => counts[cx, cy];

    public void Track(Ship ship)
    {
        if (!ship.IsFlying())
        {
            lastPos.Remove(ship);
            lastCell.Remove(ship);
            return;
        }

        var (x, y) = ship.GetPosition();

        if (lastPos.TryGetValue(ship, out var prev))
        {
            double dx = x - prev.X;
            double dy = y - prev.Y;
            double dist = Math.Sqrt(dx*dx + dy*dy);
            int steps = Math.Max(1, (int)Math.Ceiling(dist / (Cell / 2)));

            for(int i = 1; i <= steps; i++)
            {
                Visit(ship, prev.X + dx *i / steps, prev.Y + dy *i / steps);
            }
        }
        else
        {
            Visit(ship, x, y);
        }
        lastPos[ship] = (x, y);
    }

    private void Visit(Ship ship, double x, double y)
    {
        int cx = (int)Math.Floor((x + Extent) / Cell);
        int cy = (int)Math.Floor((y + Extent) / Cell);
        if (cx < 0 || cy < 0 || cx >= Size || cy >= Size) return;

        if (lastCell.TryGetValue(ship, out var last) && last == (cx, cy)) return;

        lastCell[ship] = (cx, cy);
        counts[cx, cy]++;
        if (counts[cx, cy] > Max) Max = counts[cx, cy];
    }
}