using DefaultNamespace;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace SpaceTraffic;

public class TimeSimulation
{
    // seznamy objektů
    public List<SpaceBodies> Bodies { get; }
    public List<Ship> Ships { get; }
    public List<Destination> Destinations { get; }
    // měřítka  a čas
    public double Day { get; private set; }
    public double FurthestOrbit { get; }
    public double SizeFactor { get; }
    public HeatMap Heat { get; }

    public static readonly DateTime StartDate = new(2026, 9, 21);
    public DateTime CurrentDate => StartDate.AddDays(Day);

    private readonly Stopwatch clock = new();
    private readonly Random rng = new();
    private double dayOffset;
    private double lastDay;
    private int lastDayInt;

    private TimeSpan lastReal;
    public double SpeedFactor { get; set; } = 1;
    public bool Paused { get; set; }
    
    public TimeSimulation(IEnumerable<SpaceBodies> bodies, IEnumerable<Ship> ships, IEnumerable<Destination> dests)
    {
        Bodies = bodies.ToList();
        Ships = ships.ToList();
        Destinations = dests.ToList();
        // nejvzdálenější planeta pro vykreslení do okna
        FurthestOrbit = Bodies.Max(b => b.GetMaxDistance()) + 0.5;
        Heat = new HeatMap(FurthestOrbit, 40);
        // velikost
        SizeFactor = Bodies
            .Where(body => body.GetParent() != null && body.GetOrbitRadius() > 0)
            .Min(body => body.GetOrbitRadius() / (body.GetParent()!.GetSize() + body.GetSize())) * 0.7;
        foreach (var body in Bodies) {
            body.Record();
        }
    }

    public void Start()
    {
        clock.Restart();
        lastReal = TimeSpan.Zero;
    }

    // hlavní smyčka
    public void Tick()
    {
        if (!clock.IsRunning) return;

        var now = clock.Elapsed;
        double real = (now - lastReal).TotalSeconds;
        lastReal = now;

        // simulační dny, když je Paused, tak 0
        double dt = Paused ? 0 : real * SpeedFactor;
        Day += dt;

        int today = (int)Day;
        while (lastDayInt < today)
        {
            lastDayInt++;
            // produkce surovin
            foreach (var body in  Bodies) {
                body.Produce(rng);
            }
            // krok lodí
            foreach (var ship in Ships)
            {
                ship.DailyStep(Destinations, rng, lastDayInt);
            }
            foreach (var body in Bodies)
            {
                body.Record();
            }
        }
        
        // průběžný update lodí
        foreach (var ship in Ships)
        {
            ship.Update(Day, dt);
        }

        foreach (var ship in Ships)
        {
            Heat.Track(ship);
        }
    }
}