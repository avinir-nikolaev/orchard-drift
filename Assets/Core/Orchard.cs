using System;

namespace Drift
{
    public interface IClock { long Seconds { get; } }
    public interface IStore
    {
        Snapshot Read();
        void Write(Snapshot value);
    }

    [Serializable]
    public sealed class Snapshot
    {
        public int version = 1;
        public long timestamp;
        public int fruit;
        public int[] age;

        public Snapshot Copy() => new Snapshot
        {
            timestamp = timestamp, fruit = fruit, age = (int[])age.Clone()
        };
    }

    public sealed class Orchard
    {
        public const int Season = 90;
        public const int MaxOffline = 8 * 3600;
        readonly IClock clock;
        readonly IStore store;
        readonly Snapshot state;
        public int Fruit => state.fruit;
        public int Away { get; }
        public int Age(int index) => state.age[index];

        public Orchard(IClock clock, IStore store, int count)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            state = store.Read();
            if (state == null)
            {
                state = new Snapshot { timestamp = clock.Seconds, age = new int[count] };
                for (int i = 0; i < count; i++) state.age[i] = Season - i * Season / count;
            }
            if (state.version != 1 || state.age?.Length != count || state.timestamp < 0 ||
                state.fruit < 0 || Array.Exists(state.age, n => n < 0 || n > Season))
                throw new InvalidOperationException("Invalid orchard checkpoint");
            Away = Tick();
            Save();
        }

        public int Tick()
        {
            long now = clock.Seconds;
            if (now <= state.timestamp) return 0;
            int seconds = (int)Math.Min(MaxOffline, now - state.timestamp);
            Advance(seconds);
            state.timestamp = now;
            return seconds;
        }

        // A preview advances tree ages without moving the persisted wall clock forward.
        public void Preview()
        {
            Tick();
            Advance(30);
            Save();
        }

        void Advance(int seconds)
        {
            for (int i = 0; i < state.age.Length; i++)
                state.age[i] = Math.Min(Season, state.age[i] + seconds);
        }

        public int Harvest()
        {
            Tick();
            int picked = 0;
            for (int i = 0; i < state.age.Length; i++)
            {
                if (state.age[i] < Season) continue;
                state.age[i] = 0;
                picked++;
            }
            state.fruit = (int)Math.Min(int.MaxValue, (long)state.fruit + picked);
            Save();
            return picked;
        }

        public void Save() => store.Write(state.Copy());
    }
}
