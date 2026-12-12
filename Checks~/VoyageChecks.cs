using Drift;
using System;
using System.IO;
using System.Text.Json;

static class VoyageChecks
{
    public static void Run()
    {
        var route = new Route { ports = new[]{0,1,2,3,0,1,2,3}, orders = new[]{1,2},
            duration = 60, deadline = 10, regrow = 6, quota = 2 };
        var v = Voyage.Begin(route);
        v.position[0] = v.position[1] = 1;
        v.Step(route, Move.Use, Move.Use);
        Assert(v.cargo[0] == 1 && v.cargo[1] == 0, "contested fruit");
        v.Step(route, Move.Left, Move.Use);
        Assert(v.position[0] == 1 && v.cargo[1] == 0, "cooldowns");
        while (v.tick < 5) v.Step(route, 0, 0);
        v.position[0] = 0;
        v.position[1] = 2;
        v.Step(route, Move.Use, Move.Use);
        Assert(v.score == 100 && v.target == 2, "delivery");
        while (v.tick < 10) v.Step(route, 0, 0);
        v.position[1] = 4;
        v.Step(route, 0, Move.Use);
        Assert(v.won && v.finished && v.score == 300, "shared combo");
        int end = v.tick;
        v.Step(route, Move.Left, Move.Right);
        Assert(v.tick == end, "terminal");
        v = Voyage.Begin(route);
        for (int i = 0; i < 200; i++) v.Step(route, 0, 0);
        Assert(v.storm == 1 && v.target == 2, "storm and deadline");
        v.position[1] = 1;
        v.Step(route, 0, Move.Use);
        Assert(v.cargo[1] == 0, "closed station");
        while (!v.finished) v.Step(route, 0, 0);
        Assert(!v.won && v.tick == 1200, "timeout");
        route.orders = new[]{4};
        try { Voyage.Begin(route); throw new Exception("invalid route accepted"); }
        catch (ArgumentException) { }
        var json = new JsonSerializerOptions { IncludeFields = true };
        foreach (var name in new[]{"gale","lagoon"})
        {
            var path = Path.Combine(AppContext.BaseDirectory,"Routes",name+".json");
            var rules = JsonSerializer.Deserialize<Route>(File.ReadAllText(path),json);
            for (int seed=0; seed<32; seed++)
            {
                var a = Voyage.Begin(rules);
                var b = Voyage.Begin(rules);
                var rng = new Random(seed);
                while (!a.finished)
                {
                    var red = (Move)rng.Next(4);
                    var white = (Move)rng.Next(4);
                    a.Step(rules,red,white);
                    b.Step(rules,red,white);
                    Assert(a.tick <= rules.duration * Voyage.Hz, "round length");
                    Assert(a.score >= a.delivered*100 && a.score <= a.delivered*500, "score bounds");
                    Assert(Array.TrueForAll(a.position,p => p >= 0 && p < 8), "pier bounds");
                    Assert(Array.TrueForAll(a.bank,n => n >= 0), "stock cannot be negative");
                }
                Assert(JsonSerializer.Serialize(a,json) == JsonSerializer.Serialize(b,json), "replay drift");
            }
        }
        Console.WriteLine("Voyage checks passed");
    }
    static void Assert(bool ok,string name) { if (!ok) throw new Exception(name); }
}
