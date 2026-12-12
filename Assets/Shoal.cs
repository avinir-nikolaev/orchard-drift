using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

public struct Swimmer : IComponentData
{
    public int2 position;
    public int2 velocity;
    public int neighbours;
}

// Integer positions and a fixed seed keep the baseline and grid directly comparable.
[DisableAutoCreation]
public partial class Shoal : SystemBase
{
    public const int Count = 2048;
    const int Side = 32;
    const int Radius = 128;
    const int Limit = Side * Radius;
    EntityQuery swimmers;
    NativeArray<int> heads, links;
    NativeArray<Swimmer> samples;
    public bool Indexed = true;
    public Swimmer At(int i) => samples[i];

    protected override void OnCreate()
    {
        swimmers = GetEntityQuery(ComponentType.ReadWrite<Swimmer>());
        using var entities = EntityManager.CreateEntity(EntityManager.CreateArchetype(typeof(Swimmer)),
                                                        Count, Allocator.Temp);
        heads = new NativeArray<int>(Side*Side, Allocator.Persistent);
        links = new NativeArray<int>(Count, Allocator.Persistent);
        samples = new NativeArray<Swimmer>(Count, Allocator.Persistent);
        ResetSchool();
    }

    public void ResetSchool()
    {
        var random = new Random(53421);
        for (int i=0; i<Count; i++)
            samples[i] = new Swimmer { position = random.NextInt2(0,Limit), velocity = random.NextInt2(-6,7) };
        swimmers.CopyFromComponentDataArray(samples);
    }

    protected override void OnUpdate()
    {
        using var source = swimmers.ToComponentDataArray<Swimmer>(Allocator.TempJob);
        new NeighbourJob { input=source, output=samples, heads=heads, links=links, indexed=Indexed }.Run();
        swimmers.CopyFromComponentDataArray(samples);
    }

    protected override void OnDestroy()
    {
        samples.Dispose();
        links.Dispose();
        heads.Dispose();
    }

    [BurstCompile(CompileSynchronously=true)]
    struct NeighbourJob : IJob
    {
        [ReadOnly] public NativeArray<Swimmer> input;
        public NativeArray<Swimmer> output;
        public NativeArray<int> heads, links;
        public bool indexed;

        static int Cell(int2 p) => p.x/Radius + Side*(p.y/Radius);

        int Near(int2 delta) => math.dot(delta,delta) <= Radius*Radius ? 1 : 0;

        public void Execute()
        {
            if (indexed)
            {
                for (int i=0; i<heads.Length; i++) heads[i] = -1;
                for (int i=0; i<input.Length; i++)
                {
                    int key = Cell(input[i].position);
                    links[i] = heads[key];
                    heads[key] = i;
                }
            }
            for (int i=0; i<input.Length; i++)
            {
                Swimmer fish = input[i];
                int count = -1; // Both variants count the fish itself once.
                if (indexed)
                {
                    int2 cell = fish.position / Radius;
                    for (int y=math.max(0,cell.y-1); y<=math.min(Side-1,cell.y+1); y++)
                    for (int x=math.max(0,cell.x-1); x<=math.min(Side-1,cell.x+1); x++)
                    for (int j=heads[y*Side+x]; j>=0; j=links[j])
                        count += Near(input[j].position-fish.position);
                }
                else
                {
                    for (int j=0; j<input.Length; j++)
                        count += Near(input[j].position-fish.position);
                }
                fish.neighbours = count;
                int2 next = fish.position + fish.velocity;
                fish.velocity = math.select(fish.velocity,-fish.velocity,(next<0)|(next>=Limit));
                fish.position += fish.velocity;
                output[i] = fish;
            }
        }
    }
}
