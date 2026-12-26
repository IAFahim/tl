using Tl;

namespace OnDemandHost
{
    [OnDemand]
    public partial struct ArenaRow
    {
        public Arena.Rage Rage;
        public Arena.Score Score;
        public Arena.Stance Stance;
        public Arena.Shield Shield;
        public Arena.Trail Trail;
        public Arena.Heat Heat;
    }

    [OnDemand]
    public partial struct OreRow
    {
        public Arena.Life Life;
        public Arena.Gold Gold;
        public Arena.Bank Bank;
        public Arena.Ore Ore;
        public Arena.Orbit Orbit;
    }

    [OnDemand]
    public partial struct MixRow
    {
        public Arena.Mix Mix;
        public Arena.Height Height;
    }

    [OnDemand]
    public partial struct HarborRow
    {
        public Arena.Tide Tide;
        public Arena.Mast Mast;
    }

    [OnDemand]
    public partial struct FighterRow
    {
        public KindPure.Motion Motion;
        public KindPure.Health Health;
        public KindPure.Stamina Stamina;
        public KindPure.WalkStat Walk;
        public KindPure.JumpPower Jump;
    }
}
