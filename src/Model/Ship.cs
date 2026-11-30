using System.IO;
using System.Collections.Generic;
using System;
using Avalonia.Controls;

namespace SpaceTraffic;

public enum LoadingStrategy
{
    Full,
    Immediate,
    MaxLoadtime
}

public enum State
{
    Loading,
    Flying
}

public class Ship
{
    private string Name { get; }
    private double Speed { get; }
    private int Capacity { get; }
    private int Transfer_speed { get; }
    private LoadingStrategy Strategy { get; }
    private int Max_loadtime { get; }

    private State state = State.Loading;
    private SpaceBodies current;
    private SpaceBodies? target;
    private int cargo = 0;
    private double x, y;

    private int loadDays = 0;
    private bool loadingPhase = false;

    private double dirX, dirY;

    private readonly List<(double X, double Y)> trail = new();

    public Ship(string name, double speed, SpaceBodies start, int capacity, int transferSpeed, LoadingStrategy strategy, int maxLoadtime)
    {
        Name = name;
        Speed = speed;
        Capacity = capacity;
        Transfer_speed = transferSpeed;
        Strategy = strategy;
        Max_loadtime = maxLoadtime;

        current = start;
    }

    public string GetName() => Name;
    public int GetCargo() => cargo;
    public int GetCapacity() => Capacity;
    public bool IsFlying() => state == State.Flying;
    public string GetTargetName() => target?.GetName() ?? "-";
    public string GetCurrentName() => current.GetName();
    public bool IsUnloading() => state == State.Loading && !loadingPhase;
    public bool IsLoading() => state == State.Loading && loadingPhase;

    // pro "parsování" ze stringu na Enum
    public static LoadingStrategy ParseStrategy(string text) => text.ToUpperInvariant() switch
    {
        "FULL" => LoadingStrategy.Full,
        "IMMEDIATE" => LoadingStrategy.Immediate,
        "MAX_LOADTIME" => LoadingStrategy.MaxLoadtime,
        _ => throw new InvalidDataException($"Neznámá strategie '{text}'")
    };

    // výběr cíle

    // získání možností z daného tělesa
    private List<Destination> OptionsFromHere(List<Destination> options)
    {
        var result = new List<Destination>();
        foreach (var option in options)
        {
            if (option.GetSource() == current)
            {
                result.Add(option);
            }
        }
        return result;
    }

    private int TotalProbability(List<Destination> options)
    {
        int total = 0;
        foreach (var option in options)
        {
            total += option.GetProbability();
        }
        return total;
    }
    // výběr cílového tělesa podle pravděpodobnosti
    public SpaceBodies? ChooseTarget(List<Destination> all, Random rng)
    {
        var options = OptionsFromHere(all);
        if (options.Count == 0)
        {
            return null;
        }

        int roll = rng.Next(TotalProbability(options));

        foreach (var option in options)
        {
            if (roll < option.GetProbability())
            {
                return option.GetDest();
            }
            roll -= option.GetProbability();
        }
        return null;
    }
    // getter x,y 
    public (double X, double Y) GetPosition() => (x, y);

    public IReadOnlyList<(double X, double Y)> GetTrail() => trail;

    public (double X, double Y)? GetTargetPosition(double day) => target?.GetPositionAt(day);

    public double? GetEtaDays(double day)
    {
        if (state != State.Flying || target == null) return null;

        var (tx, ty) = target.GetPositionAt(day);
        double dx = tx - x;
        double dy = ty - y;
        return Math.Sqrt(dx * dx + dy * dy) / Speed;
    }

    public void Update(double day, double dt)
    {
        if (state == State.Loading)
        {
            (x, y) = current.GetPositionAt(day);
            return;
        }

        x += dirX * Speed * dt;
        y += dirY * Speed * dt;
    }

    public void DailyStep(List<Destination> destinations, Random rng, double day)
    {
        if (state == State.Flying)
        {
            FlyStep(day);
            return;
        }

        int budget = Transfer_speed; // kolik jednotek se dá dnes přesunout

        if (!loadingPhase)
        {
            budget = Unload(budget);
            if (cargo > 0) return; // ještě není vyloženo
            loadingPhase = true;
            if (budget == 0) return; //celý dnešní limit padl na vykládku
        }

        if (Load(budget)){
            TakeOff(destinations, rng, day);
        }
    }

    // pokud je blíž k tělesu než dolet ua jeden den tak zakotví, jinak upraví směr (ve dni)
    private void FlyStep(double day)
    {
        double dist = AimAtTarget(day);
        if (dist < Speed)
        {
            Dock();
        }
        else
        {
            trail.Add((x, y));
        }
    }

    // nastaví směr k aktuální pozici a vrací vzdálenost k němu
    private double AimAtTarget(double day)
    {
        var (tx, ty) = target!.GetPositionAt(day);
        double dx = tx - x;
        double dy = ty - y;
        double dist = Math.Sqrt(dx * dx + dy * dy);

        if (dist > 0)
        {
            dirX = dx / dist;
            dirY = dy / dist;
        }

        return dist;
    }

    // přistání u cíle, další den výklad
    private void Dock()
    {
        current = target!;
        target = null;
        state = State.Loading;
        loadingPhase = false;
        loadDays = 0;
    }

    // vyloží náklad do skladu, vrací zbytek denního limitu
    private int Unload(int budget)
    {
        int unload = Math.Min(budget, cargo);
        cargo -= unload;
        current.AddToWarehouse(unload);
        return budget - unload;
    }

    // naloží ze skladu a vrací true pokud má loď odletět
    private bool Load(int budget)
    {
        int wanted = Math.Min(budget, Capacity - cargo);
        int taken = current.TakeFromWarehouse(wanted);
        cargo += taken;
        loadDays++;

        return ShouldDepart(taken, wanted);
    }

    // rozhodnutí o konci nakládky podle strategie
    private bool ShouldDepart(int taken, int wanted)
    {
        bool full = cargo == Capacity;

        return Strategy switch
        {
            LoadingStrategy.Full => full,   // pokud je plná
            LoadingStrategy.Immediate => full || taken < wanted, // plná nebo těleso už nemá kolik potřebuje
            LoadingStrategy.MaxLoadtime => full || loadDays > Max_loadtime,
            _ => false
        };
    }

    private void TakeOff(List<Destination> destinations, Random rng, double day)
    {
        target = ChooseTarget(destinations, rng);
        if (target == null) return;

        AimAtTarget(day);
        state = State.Flying;
        trail.Clear();
        trail.Add((x, y));
    }
}