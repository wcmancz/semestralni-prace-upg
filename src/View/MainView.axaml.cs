using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.Input;

using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceTraffic;

public partial class MainView: UserControl
{

    private TimeSimulation? simulation;
    private DispatcherTimer? timer;
    private readonly LabelLayer labels = new();
    private readonly SpaceObjects objects;
    private Ship? selectedShip;

    public event Action<SpaceBodies>? BodyClicked;
    private Point lastCenter;
    private double lastScale;
    private bool showHeat;

    public MainView()
    {
        InitializeComponent();
        objects = new SpaceObjects(labels);
    }

    public void SetData(IEnumerable<SpaceBodies> bodies, IEnumerable<Ship> ships, IEnumerable<Destination> dests)
    {
        simulation = new TimeSimulation(bodies, ships, dests);
        InvalidateVisual();
    }

    public void Start()
    {
        if (simulation == null || timer != null) return;

        simulation.Start();
        timer = new DispatcherTimer() { Interval = TimeSpan.FromMilliseconds(16) };
        timer.Tick += (_, _) =>
        {
            simulation.Tick();
            InvalidateVisual();
        }; // znovu
        timer.Start();
    }

     public bool TogglePause()
    {
        if (simulation == null) return false;
        simulation.Paused = !simulation.Paused;
        return simulation.Paused;
    }

    public void SetSpeed(double factor)
    {
        if (simulation != null)
        {
            simulation.SpeedFactor = factor;
        }
    }

    public void ToggleHeatMap()
    {
        showHeat = !showHeat;
        InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (simulation == null) return;

        var p = e.GetPosition(this);

        // 1) klik na loď (klikací oblast 8 px) → výběr / zrušení výběru
        Ship? hitShip = null;
        double bestShip = 8;
        foreach (var ship in simulation.Ships)
        {
            var (sx, sy) = ship.GetPosition();
            double dx = p.X - (lastCenter.X + sx * lastScale);
            double dy = p.Y - (lastCenter.Y - sy * lastScale);
            double dist = Math.Sqrt(dx * dx + dy * dy);

            if (dist <= bestShip)
            {
                bestShip = dist;
                hitShip = ship;
            }
        }
        if (hitShip != null)
        {
            selectedShip = hitShip == selectedShip ? null : hitShip;
            InvalidateVisual();
            return;
        }

        // 2) klik na těleso → graf skladu
        SpaceBodies? hit = null;
        double best = double.MaxValue;

        foreach (var body in simulation.Bodies)
        {
            var (x, y) = body.GetPositionAt(simulation.Day);
            double dx = p.X - (lastCenter.X + x * lastScale);
            double dy = p.Y - (lastCenter.Y - y * lastScale);
            double dist = Math.Sqrt(dx * dx + dy * dy);
            double radius = Math.Max(2, body.GetSize() * lastScale * simulation.SizeFactor) + 4;

            if (dist <= radius && dist < best)
            {
                best = dist;
                hit = body;
            }
        }

        if (hit != null)
        {
            BodyClicked?.Invoke(hit);
        }
        else
        {
            selectedShip = null;    // klik do prázdna zruší výběr
            InvalidateVisual();
        }
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        labels.Clear();

        var rect = new Rect(Bounds.Size);
        context.FillRectangle(Brushes.Black, rect);

        if (simulation == null) return;
        // hodnoty pro následné vykreslení a jejich pozice
        var center = new Point(Bounds.Width / 2, Bounds.Height / 2);
        double scale = Math.Min(Bounds.Width, Bounds.Height) / 2 / simulation.FurthestOrbit;
        lastCenter = center;
        lastScale = scale;
        double maxWarehouse = Math.Max(1, simulation.Bodies.Max(body => body.GetWarehouse())*2); // nastavení 

        if (showHeat)
        {
            objects.DrawHeatMap(context, simulation.Heat, center, scale);
        }

        // vykreslení
        objects.DrawBodies(context, simulation.Bodies, simulation.Day, center, scale, simulation.SizeFactor);
        if(selectedShip != null)
        {
            objects.DrawTrajectory(context, selectedShip, simulation.Day, center, scale);
        }
        objects.DrawShips(context, simulation.Ships, center, scale, selectedShip, simulation.Day, simulation.CurrentDate);
        labels.Draw(context, Bounds.Size);
        if (showHeat)
        {
            objects.DrawHeatLegend(context, simulation.Heat);
        }
        objects.DrawDate(context, simulation.CurrentDate);
    }

}