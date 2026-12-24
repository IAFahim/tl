using Tl;

#if FIGHT_FUSED
namespace FightFused;
#else
namespace Fight;
#endif

struct StepFacts
{
    public int Live, MostLive, Spilled, Packed, Paused, Hurried, Asked, Other, Resting, Starts, Stops, Pauses, Resumes, Speeds, Pulses;

    public const string Header = "live,most_live,spilled,packed,paused,hurried,asked,other,resting,starts,stops,pauses,resumes,speeds,pulses";

    public override readonly string ToString() => $"{Live},{MostLive},{Spilled},{Packed},{Paused},{Hurried},{Asked},{Other},{Resting},{Starts},{Stops},{Pauses},{Resumes},{Speeds},{Pulses}";
}

sealed unsafe class Census(FightWorld world)
{
    readonly bool[] _asked = new bool[world.Fighters];

    public StepFacts Read()
    {
        var facts = new StepFacts();
        Array.Clear(_asked);
        foreach (ref readonly var order in world.LastOrders)
        {
            if (order.Kind != OrderKind.Harm) _asked[order.Fighter] = true;
            switch (order.Kind)
            {
                case OrderKind.Start: facts.Starts++; break;
                case OrderKind.StopAll or OrderKind.Reset: facts.Stops++; break;
                case OrderKind.Freeze: facts.Pauses++; break;
                case OrderKind.Unfreeze: facts.Resumes++; break;
                case OrderKind.Hurry: facts.Speeds++; break;
                case OrderKind.Harm: facts.Pulses++; break;
            }
        }
        ulong* packed = world.Kinds.PackedOf(-1), playing = world.Players.PlayingBits;
        for (var e = 0; e < world.Fighters; e++)
        {
            var slots = world.Players.SlotsOf(e);
            int live = 0, count = world.Players.SlotCountOf(e);
            bool paused = false, hurried = false;
            for (var i = 0; i < count; i++)
            {
                if (slots[i].Timeline == 0) continue;
                live++;
                paused |= (slots[i].Flags & PlaybackFlags.Paused) != 0;
                hurried |= slots[i].Rate != 0;
            }
            facts.Live += live;
            facts.MostLive = Math.Max(facts.MostLive, live);
            if (world.Players.IsSpilled(e)) facts.Spilled++;
            if ((packed[e >> 6] >> (e & 63) & 1) != 0) facts.Packed++;
            else if ((playing[e >> 6] >> (e & 63) & 1) == 0) facts.Resting++;
            else if (paused) facts.Paused++;
            else if (hurried) facts.Hurried++;
            else if (_asked[e]) facts.Asked++;
            else facts.Other++;
        }
        return facts;
    }

    public int Playing(int[] tracks)
    {
        var count = 0;
        for (var e = 0; e < world.Fighters; e++)
        {
            var slots = world.Players.SlotsOf(e);
            for (var i = 0; i < world.Players.SlotCountOf(e); i++)
                if (slots[i].Timeline != 0) count += tracks[slots[i].Timeline - 1];
        }
        return count;
    }
}
