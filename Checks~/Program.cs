using Drift;
using System;

VoyageChecks.Run();
var clock = new FakeClock { Seconds = 1000 };
var disk = new MemoryStore();
var game = new Orchard(clock, disk, 6);
Check(game.Harvest() == 1 && game.Harvest() == 0, "single harvest");
clock.Seconds += 30;
game = new Orchard(clock, disk, 6);
Check(game.Away == 30 && game.Age(0) == 30, "resume");
Check(new Orchard(clock, disk, 6).Away == 0, "no replay");
clock.Seconds -= 200;
Check(game.Tick() == 0, "rollback");
clock.Seconds += 200;
Check(game.Tick() == 0, "high-water mark");
game.Preview();
Check(game.Age(0) == 60 && disk.Saved.timestamp == 1030, "preview isolation");
clock.Seconds += 90000;
game = new Orchard(clock, disk, 6);
Check(game.Away == Orchard.MaxOffline && game.Harvest() == 6, "long absence");
Check(new Orchard(clock, disk, 6).Fruit == 7, "persistence");
disk.Saved.age[1] = -1;
try { new Orchard(clock, disk, 6); throw new Exception("corrupt age accepted"); }
catch (InvalidOperationException) { }
Console.WriteLine("Orchard checks passed");
static void Check(bool ok, string name) { if (!ok) throw new Exception(name); }
sealed class FakeClock : IClock { public long Seconds { get; set; } }
sealed class MemoryStore : IStore
{
    public Snapshot Saved;
    public Snapshot Read() => Saved?.Copy();
    public void Write(Snapshot value) => Saved = value;
}

