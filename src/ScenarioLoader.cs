using DefaultNamespace;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace SpaceTraffic;

public record Scenario(List<SpaceBodies> Bodies, List<Ship> Ships, List<Destination> Destinations);
public static class ScenarioLoader
{
    private static readonly CultureInfo ci = CultureInfo.InvariantCulture;

    public static Scenario Load(string path)
    {
        var bodyRows = new List<(int Line, string[] Item)>();
        var destRows = new List<(int Line, string[] Item)>();
        var shipRows = new List<(int Line, string[] Item)>();
        string? section = null;

        string[]lines = File.ReadAllLines(path);

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();

            if (line.Length == 0 || line.StartsWith('#')) continue;

            if(line.StartsWith('[') && line.EndsWith(']')){
                section = line.Substring(1, line.Length - 2);
                continue;
            }

            string[] item = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

            switch (section)
            {
                case "BODIES": bodyRows.Add((i + 1, item)); break;
                case "DESTINATIONS": destRows.Add((i + 1, item)); break;
                case "SHIPS": shipRows.Add((i + 1, item)); break;
            }
        }

        var bodyList = new List<SpaceBodies>();
        var bodies = new Dictionary<string, SpaceBodies>();
        var destinations = new List<Destination>();
        var ships = new List<Ship>();

        foreach (var (line, item) in bodyRows)
        {
            Parse(line, () =>
            {
                var body = new SpaceBodies(
                    item[0],
                    item[1],
                    double.Parse(item[2], ci),
                    double.Parse(item[4], ci),
                    double.Parse(item[5], ci),
                    double.Parse(item[6], ci),
                    int.Parse(item[7], ci),
                    int.Parse(item[8], ci),
                    int.Parse(item[9], ci));
                bodyList.Add(body);
                bodies[body.GetName()] = body;
            });
        }

        foreach (var (line, item) in bodyRows)
        {
            Parse(line, () =>
            {
                if (item[3] != "-")
                {
                    bodies[item[0]].SetParent(bodies[item[3]]);
                }
            });
        }

        foreach (var (line, item) in destRows)
        {
            Parse(line, () => destinations.Add(
                new Destination(bodies[item[0]], bodies[item[1]], int.Parse(item[2], ci))));
        }

        foreach (var (line, item) in shipRows)
        {
            Parse(line, () => ships.Add(
                new Ship(
                    item[0],
                    double.Parse(item[1], ci),
                    bodies[item[2]],
                    int.Parse(item[3], ci),
                    int.Parse(item[4], ci),
                    Ship.ParseStrategy(item[5]),
                    int.Parse(item[6], ci))));
        }

        return new Scenario(bodyList, ships, destinations);
    }

    private static void Parse(int lineNumber, Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex) when (ex is FormatException or IndexOutOfRangeException
                                    or KeyNotFoundException or InvalidDataException)
        {
            throw new InvalidDataException($"Chyba ve scénáři na řádku {lineNumber}: {ex.Message}", ex);
        }
    }
}