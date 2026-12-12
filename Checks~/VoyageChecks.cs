using Drift;
using System;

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
        Console.WriteLine("Voyage checks passed");
    }
    static void Assert(bool ok,string name) { if (!ok) throw new Exception(name); }
}
