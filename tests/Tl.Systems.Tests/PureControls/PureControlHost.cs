using System;
using System.Linq;
using Tl;

namespace KindPure
{
    public static unsafe class PureControlHost
    {
        sealed class Players : IPureRequests
        {
            public PlaybackTable Table = null!;

            public void Request(int row, RequestOp op, ushort timeline, ushort at)
            {
                switch (op)
                {
                    case RequestOp.Start: Table.Start(row, timeline, at); break;
                    case RequestOp.Stop: Table.Stop(row, timeline); break;
                    case RequestOp.StopAll: Table.StopAll(row); break;
                    case RequestOp.Pause: Table.Pause(row, timeline); break;
                    case RequestOp.Resume: Table.Resume(row, timeline); break;
                    case RequestOp.Seek: Table.Seek(row, timeline, at); break;
                    case RequestOp.Reverse: Table.Reverse(row, timeline, at != 0); break;
                    case RequestOp.Speed: Table.SetSpeed(row, timeline, at); break;
                    default: throw new ArgumentOutOfRangeException(nameof(op), op, "the control script asked for an op this host does not send");
                }
            }
        }

        public static ulong Digest(int control, byte[] first, byte[] second)
            => Digest(Trace((PureControl)control, first, second, null));

        public static int MixedDenseRowSteps()
        {
            var dense = 0;
            Trace(PureControl.Mixed, PureControls.Library(false), PureControls.Library(true), (table, _, _) =>
            {
                var view = table.SystemView;
                for (var row = 0; row < table.EntityCapacity; row++)
                    if (view.IsDense(row)) dense++;
            });
            return dense;
        }

        static ulong Digest(ulong[] hashes)
        {
            var digest = TlStateHash.Begin();
            foreach (var hash in hashes) digest.Lane(hash);
            return digest.Value;
        }

        public static ulong[] CertifiedTrace(Action<PlaybackTable, KindStore, int> observe)
            => Trace(null, PureControls.LoopingLibrary(), null, observe);

        public static ulong[] SpilledTrace(Action<KindStore> setup, Action<PlaybackTable, int, int> observe, bool restore, int horizon)
        {
            using var world = new TimelineWorld(PureControls.SpilledLibrary());
            using var source = new PlaybackTable(1, 4, horizon) { KeepHandovers = true };
            using var store = new KindStore(world, source);
            using var target = restore ? new PlaybackTable(1, 4, horizon) { KeepHandovers = true } : null;
            using var targetStore = target == null ? null : new KindStore(world, target);
            using var image = restore ? new PlaybackImage() : null;
            setup(store);
            var table = source;
            var motion = new Motion[1];
            var stat = new[] { new WalkStat { Value = 1 } };
            var power = new[] { new JumpPower { Value = 1 } };
            var health = new[] { new Health { Value = 100 } };
            var hashes = new ulong[17];
            if (target != null)
            {
                setup(targetStore!);
                target.Start(0, 3);
                for (var i = 0; i < 3; i++)
                {
                    world.Tick(target);
                    new Movement { Motion = new Motion[1], WalkStat = stat, JumpPower = power }.Run(world, target);
                    new Vitals().Run(world, target);
                }
                if (!target.SystemView.IsDense(0) || target.SystemView.Blocks != null)
                    throw new InvalidOperationException("The destination must be dense with only inline storage.");
            }
            var damage = store.Table(store.IndexOf("KindPure.Damage"));
            for (var step = 0; step < hashes.Length; step++)
            {
                switch (step)
                {
                    case 2:
                        table.Start(0, 1, 0, 17);
                        for (uint key = 31; key <= 34; key++) table.Start(0, 3, 0, key);
                        break;
                    case 5: damage->SetEnabled(0, false); break;
                    case 6: damage->SetEnabled(0, true); break;
                    case 14: table.StopInstance(0, 32); break;
                    case 15: table.Stop(0, 3); break;
                }
                var forward = step < 12;
                world.Tick(table, forward);
                new Movement { Motion = motion, WalkStat = stat, JumpPower = power }.Run(world, table, forward);
                new Vitals { Health = health }.Run(world, table, forward);
                observe(table, step, health[0].Value);
                if (step == 4 && target != null)
                {
                    table.Save(image!);
                    target.Restore(image!);
                    if (target.SlotCountOf(0) != 5 || target.SystemView.Blocks == null)
                        throw new InvalidOperationException("Restore must install five playbacks and their spill block.");
                    table = target;
                    damage = targetStore!.Table(targetStore.IndexOf("KindPure.Damage"));
                }
                var hash = TlStateHash.Begin();
                hash.Float(motion[0].X);
                hash.Float(motion[0].Y);
                hash.Int(health[0].Value);
                hash.Slots(table.View, table, 0);
                hashes[step] = hash.Value;
            }
            return hashes;
        }

        public static int Promotion(string motion)
        {
            using var world = new TimelineWorld(PureControls.PromotionLibrary());
            using var table = new PlaybackTable(1) { KeepHandovers = true };
            using var store = new KindStore(world, table);
            var stamina = new Stamina[1];
            void Step(bool forward)
            {
                world.Tick(table, forward);
                new Movement { Stamina = stamina }.Run(world, table, forward);
                new Vitals().Run(world, table, forward);
            }
            Step(true);
            Step(true);
            PureControls.PromotionCase(new Players { Table = table }.Request, Enum.Parse<PromotionMotion>(motion), Step);
            return stamina[0].Value;
        }

        public static int FlushArcHit(bool disable)
        {
            using var world = new TimelineWorld(PureControls.Library(false));
            using var table = new PlaybackTable(1) { KeepHandovers = true };
            using var store = new KindStore(world, table);
            var health = new[] { new Health { Value = 1_000_000 } };
            var vitals = new Vitals { Health = health };
            table.Start(0, PureControls.Arc, 1);
            world.Tick(table);
            vitals.Run(world, table);
            world.Tick(table);
            var kind = store.IndexOf("KindPure.Damage");
            if (store.PulseHitsOf(kind)->Count != 1) throw new InvalidOperationException("The Arc hit must be pending at tick 2.");
            var damage = store.Table(kind);
            damage->SetEnabled(0, !disable);
            world.Tick(table);
            damage->SetEnabled(0, true);
            world.Tick(table);
            vitals.Run(world, table);
            return health[0].Value;
        }

        public static ushort[] ClockCycle()
        {
            using var world = new TimelineWorld(PureControls.ClockLibrary());
            using var table = new PlaybackTable(1) { KeepHandovers = true };
            using var store = new KindStore(world, table);
            void Step()
            {
                world.Tick(table);
                new Movement().Run(world, table);
                new Vitals().Run(world, table);
            }
            Step();
            Step();
            table.Start(0, 1);
            Step();
            Step();
            var view = table.SystemView;
            if (!view.IsDense(0) || view.Clock != 4 || view.SlotCountOf(0) != 1)
                throw new InvalidOperationException("The single live slot must be dense at clock 4.");
            for (var i = 0; i < 65536; i++) Step();
            view = table.SystemView;
            return new[] { table.View.SlotOf(0, 0)->Tick, view.SlotOf(0, 1)->Timeline, view.SlotOf(0, 2)->Timeline, view.SlotOf(0, 3)->Timeline };
        }

        static ulong[] Trace(PureControl? script, byte[] first, byte[]? second, Action<PlaybackTable, KindStore, int>? observe)
        {
            var rows = PureControls.Rows;
            var kindNames = typeof(WalkTrack).Assembly.GetTypes().Where(t => t.Namespace == "KindPure" && t.IsDefined(typeof(TimelineKindAttribute), false)).Select(static t => t.FullName!).OrderBy(static n => n, StringComparer.Ordinal).ToArray();
            using var world = new TimelineWorld(first);
            using var table = new PlaybackTable(rows) { KeepHandovers = true };
            var reach = new ulong[rows];
            Array.Fill(reach, (1ul << kindNames.Length) - 1);
            using var store = new KindStore(world, table, kindNames, reach);
            var players = new Players { Table = table };
            var motion = new Motion[rows];
            var stat = new WalkStat[rows];
            var power = new JumpPower[rows];
            var stamina = new Stamina[rows];
            var health = new Health[rows];
            for (var e = 0; e < rows; e++)
            {
                stat[e].Value = 1f;
                power[e].Value = 1f;
                health[e].Value = 1_000_000;
            }
            var rng = PureControls.Seed;
            var onSecond = false;
            var hashes = new ulong[script is PureControl control ? PureControls.StepsOf(control) : PureControls.CertifiedSteps];
            for (var step = 0; step < hashes.Length; step++)
            {
                if (script is PureControl scenario) PureControls.Requests(scenario, step, ref rng, players);
                else PureControls.CertifiedRequests(step, players);
                if (script is PureControl shared && PureControls.SecondLibrary(shared, step) != onSecond)
                {
                    onSecond = !onSecond;
                    world.Reload(onSecond ? second! : first);
                }
                var forward = script is PureControl direction ? PureControls.Forward(direction, step) : PureControls.CertifiedForward(step);
                world.Tick(table, forward);
                observe?.Invoke(table, store, step);
                new Movement { Motion = motion, WalkStat = stat, JumpPower = power, Stamina = stamina }.Run(world, table, forward);
                new Vitals { Health = health }.Run(world, table, forward);
                var h = TlStateHash.Begin();
                for (var e = 0; e < rows; e++)
                {
                    h.Float(motion[e].X);
                    h.Float(motion[e].Y);
                    h.Int(stamina[e].Value);
                    h.Int(health[e].Value);
                    h.Slots(table.View, table, e);
                }
                hashes[step] = h.Value;
            }
            return hashes;
        }
    }
}
