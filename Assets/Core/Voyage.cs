using System;

namespace Drift
{
    [Serializable]
    public sealed class Route
    {
        public string title;
        public int duration, regrow, deadline, quota;
        public int[] ports, orders;

        public void Validate()
        {
            if (ports?.Length != 8 || ports[0] != 0 || ports[4] != 0 ||
                Array.Exists(ports, n => n < 0 || n > 3) ||
                orders == null || orders.Length == 0 ||
                Array.Exists(orders, n => n < 1 || !Array.Exists(ports, p => p == n)) ||
                duration < 1 || deadline < 1 || regrow < 1 || quota < 1)
                throw new ArgumentException("Invalid route");
        }
    }

    public enum Move : byte { None, Left, Right, Use, Restart }

    [Serializable]
    public sealed class Voyage
    {
        public const int Hz = 20;
        public int tick, score, delivered, chain, order, expires, season;
        public int[] position = { 0, 4 }, cargo = new int[2], lockUntil = new int[2];
        public int[] ripeAt = new int[8], bank = new int[4], actions = new int[2];
        public int target, storm = -1;
        public bool finished, won;

        public static Voyage Begin(Route route, int season = 1)
        {
            route.Validate();
            return new Voyage { season = season, target = route.orders[0], expires = route.deadline * Hz };
        }

        void Next(Route rules)
        {
            order = (order + 1) % rules.orders.Length;
            target = rules.orders[order];
            expires = tick + rules.deadline * Hz;
        }

        public void Step(Route rules, Move first, Move second)
        {
            if (finished) return;
            // Alternating priority makes simultaneous arrivals deterministic.
            if ((tick & 1) == 0) { Act(rules, 0, first); Act(rules, 1, second); }
            else { Act(rules, 1, second); Act(rules, 0, first); }
            if (bank[target] > 0)
            {
                bank[target]--;
                delivered++;
                chain = Math.Min(5, chain + 1);
                score += 100 * chain;
                Next(rules);
            }
            tick++;
            if (tick == expires) { chain = 0; Next(rules); }
            storm = tick % (Hz * 15) < Hz * 10 ? -1 : 1 + (tick / (Hz * 15) % 3);
            won = delivered >= rules.quota;
            finished = won || tick >= rules.duration * Hz;
        }

        void Act(Route rules, int player, Move move)
        {
            if (tick < lockUntil[player] || move == Move.None) return;
            int slot = position[player];
            if (move == Move.Left || move == Move.Right)
            {
                int direction = move == Move.Right ? 1 : 7;
                position[player] = (slot + direction) % 8;
                lockUntil[player] = tick + (delivered >= 3 ? 3 : 5);
            }
            else if (move == Move.Use)
            {
                int kind = rules.ports[slot];
                if (kind == 0 && cargo[player] != 0)
                {
                    bank[cargo[player]]++;
                    cargo[player] = 0;
                }
                else if (kind != 0 && slot != storm && cargo[player] == 0 && ripeAt[slot] <= tick)
                {
                    cargo[player] = kind;
                    ripeAt[slot] = tick + Hz * rules.regrow;
                }
                else return;
                lockUntil[player] = tick + 3;
            }
            else return;
            actions[player]++;
        }
    }
}
