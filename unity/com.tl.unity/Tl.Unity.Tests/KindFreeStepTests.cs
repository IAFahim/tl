#pragma warning disable CS0618
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using NUnit.Framework;
using Unity.Entities;
using Unity.Mathematics;

namespace Tl.Unity.Tests
{
    [TestFixture]
    public unsafe class KindFreeStepTests
    {
        const ushort Loop = 1;
        const ushort Stomp = 2;

        IntPtr _memory;
        World _world;
        EntityManager _entities;
        Entity _library;
        Entity _row;
        SystemHandle _requests;
        SystemHandle _advance;

        [SetUp]
        public void SetUp()
        {
            _memory = Marshal.AllocHGlobal(2 * sizeof(global::Tl.LibraryTimeline));
            var timelines = (global::Tl.LibraryTimeline*)_memory;
            timelines[0] = new global::Tl.LibraryTimeline { Id = Loop, Loop = 1, Duration = 40 };
            timelines[1] = new global::Tl.LibraryTimeline { Id = Stomp, Channel = 1, Duration = 30 };
            var view = new global::Tl.LibraryView { Version = 1, TimelineCount = 2, Timelines = timelines };
            _world = new World("TlKindFreeSteps");
            _entities = _world.EntityManager;
            _library = _entities.CreateEntity();
            _entities.AddComponentData(_library, new TimelineLibrary { View = view });
            _entities.AddComponentData(_library, new TimelineStep { Forward = true });
            _entities.AddComponentData(_library, new TlKeepHandovers());
            _row = _entities.CreateEntity(typeof(Playback), typeof(TimelineRequest));
            _requests = _world.CreateSystem<TimelineRequestSystem>();
            _advance = _world.CreateSystem<TimelineAdvanceSystem>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_world != null && _world.IsCreated) _world.Dispose();
            _world = null;
            if (_memory != IntPtr.Zero) Marshal.FreeHGlobal(_memory);
            _memory = IntPtr.Zero;
        }

        void Steps(int count)
        {
            for (var i = 0; i < count; i++)
            {
                _requests.Update(_world.Unmanaged);
                _advance.Update(_world.Unmanaged);
                _entities.CompleteAllTrackedJobs();
            }
        }

        int TickOf(ushort timeline)
        {
            foreach (var playback in _entities.GetBuffer<Playback>(_row))
                if (playback.Timeline == timeline)
                    return playback.Tick;
            return -1;
        }

        [Test]
        public void AWorldRewindMovesKindFreePlaybacksBackward()
        {
            _entities.GetBuffer<TimelineRequest>(_row).Add(TimelineRequest.Start(-1, Loop));
            Steps(8);
            var forwardTick = TickOf(Loop);
            Assert.Greater(forwardTick, 3);
            _entities.SetComponentData(_library, new TimelineStep { Forward = false });
            Steps(3);
            Assert.AreEqual(forwardTick - 3, TickOf(Loop));
            _entities.SetComponentData(_library, new TimelineStep { Forward = true });
            Steps(2);
            Assert.AreEqual(forwardTick - 1, TickOf(Loop));
        }

        [TestCase(false, true, false)]
        [TestCase(true, true, false)]
        [TestCase(true, true, true)]
        [TestCase(true, false, false)]
        public void ResetPurgesEarlierClosureRecordsOfOnlyTheReusedKindFreeRow(bool stopBeforeReset, bool reset, bool closeNew)
        {
            _entities.AddBuffer<ClosedPlayback>(_library);
            var rows = new[]
            {
                _row,
                _entities.CreateEntity(typeof(Playback), typeof(TimelineRequest)),
                _entities.CreateEntity(typeof(Playback), typeof(TimelineRequest)),
            };
            Array.Sort(rows, (left, right) => left.Index.CompareTo(right.Index));
            var first = rows[0];
            var reused = rows[1];
            var last = rows[2];
            Assert.That(first.Index, Is.LessThan(reused.Index));
            Assert.That(reused.Index, Is.LessThan(last.Index));

            _entities.GetBuffer<TimelineRequest>(first).Start(Loop);
            _entities.GetBuffer<TimelineRequest>(first).Start(Stomp);
            _entities.GetBuffer<TimelineRequest>(reused).Start(Loop);
            _entities.GetBuffer<TimelineRequest>(last).Start(Loop);
            Steps(1);
            Assert.AreEqual(0, _entities.GetBuffer<ClosedPlayback>(_library).Length);
            Assert.AreEqual(2, _entities.GetBuffer<Playback>(first).Length);
            Assert.AreEqual(1, _entities.GetBuffer<Playback>(reused).Length);
            Assert.AreEqual(Loop, _entities.GetBuffer<Playback>(reused)[0].Timeline);
            Assert.AreEqual(1, _entities.GetBuffer<Playback>(reused)[0].Tick);

            _entities.GetBuffer<TimelineRequest>(last).StopAll();
            var requests = _entities.GetBuffer<TimelineRequest>(reused);
            if (stopBeforeReset) requests.StopAll();
            if (reset) requests.Reset();
            requests.Start(Stomp);
            if (closeNew) requests.StopAll();
            _entities.GetBuffer<TimelineRequest>(first).StopAll();
            Steps(1);

            var closed = _entities.GetBuffer<ClosedPlayback>(_library);
            var count = 3 + (stopBeforeReset && !reset ? 1 : 0) + (closeNew ? 1 : 0);
            Assert.AreEqual(count, closed.Length, "Reset drops the row's earlier closure records without dropping neighbors or a later stop");
            var at = 0;
            CheckClosure(first, 0, Loop, 1);
            CheckClosure(first, 1, Stomp, 1);
            if (stopBeforeReset && !reset) CheckClosure(reused, 0, Loop, 1);
            if (closeNew) CheckClosure(reused, 0, Stomp, 0);
            CheckClosure(last, 0, Loop, 1);
            Assert.AreEqual(count, at);

            Assert.AreEqual(0, _entities.GetBuffer<Playback>(first).Length);
            Assert.AreEqual(0, _entities.GetBuffer<Playback>(last).Length);
            var replacement = _entities.GetBuffer<Playback>(reused);
            Assert.AreEqual(closeNew ? 0 : 1, replacement.Length);
            if (!closeNew)
            {
                Assert.AreEqual(Stomp, replacement[0].Timeline);
                Assert.AreEqual(1, replacement[0].Tick);
            }

            var events = _world.CreateSystem<TimelineEventSystem>();
            events.Update(_world.Unmanaged);
            _entities.CompleteAllTrackedJobs();
            Assert.AreEqual(0, _entities.GetBuffer<ClosedPlayback>(_library).Length);

            void CheckClosure(Entity expectedEntity, int expectedSlot, ushort expectedTimeline, int expectedTick)
            {
                var entry = closed[at++];
                Assert.AreEqual(expectedEntity.Index, entry.Entity);
                Assert.AreEqual(expectedSlot, entry.Slot);
                Assert.AreEqual(expectedTimeline, entry.Value.Timeline);
                Assert.AreEqual(expectedTick, entry.Value.Tick);
            }
        }

        [Test]
        public void EveryVerbByIdAndResetReachTheKindFreeRules()
        {
            var requests = _entities.GetBuffer<TimelineRequest>(_row);
            requests.Start(Loop);
            requests.Start(Stomp, 4);
            Steps(1);
            Assert.AreEqual(1, TickOf(Loop));
            Assert.AreEqual(5, TickOf(Stomp));
            _entities.GetBuffer<TimelineRequest>(_row).Pause(Loop);
            Steps(2);
            Assert.AreEqual(1, TickOf(Loop));
            _entities.GetBuffer<TimelineRequest>(_row).Resume(Loop);
            Steps(1);
            Assert.AreEqual(2, TickOf(Loop));
            _entities.GetBuffer<TimelineRequest>(_row).Seek(Loop, 20);
            Steps(1);
            Assert.AreEqual(20, TickOf(Loop));
            _entities.GetBuffer<TimelineRequest>(_row).Reverse(Loop, true);
            Steps(1);
            Assert.AreEqual(20, TickOf(Loop));
            _entities.GetBuffer<TimelineRequest>(_row).Reverse(Loop, false);
            _entities.GetBuffer<TimelineRequest>(_row).SetSpeed(Loop, 32);
            Steps(1);
            Assert.AreEqual(21, TickOf(Loop));
            _entities.GetBuffer<TimelineRequest>(_row).Stop(Stomp);
            Steps(1);
            Assert.AreEqual(-1, TickOf(Stomp));
            _entities.GetBuffer<TimelineRequest>(_row).Reset();
            Steps(1);
            foreach (var playback in _entities.GetBuffer<Playback>(_row))
                Assert.AreEqual(0, playback.Timeline);
        }
    }

    [TestFixture]
    public unsafe class PickedActorIdentityTests
    {
        const ushort Cue = 1;
        [TestCase(false)]
        [TestCase(true)]
        public void DistinctOwnerKeysStartAndStopIndependently(bool collide)
        {
            global::Tl.LibraryTimeline* timelines = stackalloc global::Tl.LibraryTimeline[1];
            timelines[0] = new global::Tl.LibraryTimeline { Id = Cue, Loop = 1, Duration = 60, Channel = 0 };
            var view = new global::Tl.LibraryView { Version = 1, TimelineCount = 1, Timelines = timelines };
            using var world = new World("PickedActorIdentity");
            var em = world.EntityManager;
            var library = em.CreateEntity();
            em.AddComponentData(library, new TimelineLibrary { View = view });
            em.AddComponentData(library, new TimelineStep { Forward = true });
            var owner = em.CreateEntity(typeof(TimelineRequest), typeof(Playback), typeof(PlaybackSideState), typeof(TlPickedActor), typeof(TlTimelineSet), typeof(TlPickedRun));
            var actor = em.CreateEntity(typeof(TimelineRequest), typeof(Playback), typeof(PlaybackSideState), typeof(TimelinePlaying));
            em.SetComponentEnabled<TimelinePlaying>(actor, false);
            em.GetBuffer<TlTimelineSet>(owner).Add(new TlTimelineSet { Id = Cue });
            em.GetBuffer<TlPickedActor>(owner).Add(new TlPickedActor { Found = actor, Slot = 0, Set = 0 });
            var pick = world.CreateSystem<TlPickRequestSystem>();
            var requests = world.CreateSystem<TimelineRequestSystem>();
            var advance = world.CreateSystem<TimelineAdvanceSystem>();
            uint prefix = unchecked((uint)owner.Index * 0xB492BF15u + (uint)owner.Version * 0xD37220E3u + 0x7AA07CD3u);
            uint h1 = collide ? 0u : 2u, h2 = collide ? 1u : 3u;
            uint a = unchecked((h1 - prefix) * 0x7528FDB5u), b = unchecked((h2 - prefix) * 0x7528FDB5u);
            Assert.That(a, Is.Not.EqualTo(0u)); Assert.That(b, Is.Not.EqualTo(0u)); Assert.That(a, Is.Not.EqualTo(b));
            Assert.That(math.hash(new uint4((uint)owner.Index, (uint)owner.Version, 0u, a)), Is.EqualTo(h1));
            Assert.That(math.hash(new uint4((uint)owner.Index, (uint)owner.Version, 0u, b)), Is.EqualTo(h2));
            em.GetBuffer<TimelineRequest>(owner, false).Add(TimelineRequest.Start(-1, Cue, 0, a));
            em.GetBuffer<TimelineRequest>(owner, false).Add(TimelineRequest.Start(-1, Cue, 0, b));
            pick.Update(world.Unmanaged); em.CompleteAllTrackedJobs();
            var forwarded = em.GetBuffer<TimelineRequest>(actor, true);
            Assert.That(forwarded.Length, Is.EqualTo(2));
            uint forwardedA = forwarded[0].InstanceKey, forwardedB = forwarded[1].InstanceKey;
            Assert.That(em.GetBuffer<TlPickedRun>(owner, true).Length, Is.EqualTo(2));
            requests.Update(world.Unmanaged); advance.Update(world.Unmanaged); em.CompleteAllTrackedJobs();
            int ownerStarts = Live(em, owner), actorStarts = Live(em, actor);
            em.GetBuffer<TimelineRequest>(owner, false).Add(TimelineRequest.StopInstance(-1, b));
            pick.Update(world.Unmanaged); em.CompleteAllTrackedJobs();
            Assert.That(em.GetBuffer<TimelineRequest>(actor, true).Length, Is.EqualTo(1), "second pick forwarded stop");
            Assert.That(em.GetBuffer<TlPickedRun>(owner, true).Length, Is.EqualTo(1));
            requests.Update(world.Unmanaged); advance.Update(world.Unmanaged); em.CompleteAllTrackedJobs();
            int ownerAfterStop = Live(em, owner), actorAfterStop = Live(em, actor);
            TestContext.WriteLine($"collide={collide} owner={owner.Index}:{owner.Version} raw={h1},{h2} routed={forwardedA},{forwardedB} live={ownerStarts}/{actorStarts} afterStop={ownerAfterStop}/{actorAfterStop}");
            Assert.That(ownerStarts, Is.EqualTo(2));
            Assert.That(actorStarts, Is.EqualTo(2));
            Assert.That(ownerAfterStop, Is.EqualTo(1));
            Assert.That(actorAfterStop, Is.EqualTo(1));
        }
        static int Live(EntityManager em, Entity actor)
        {
            int n = 0;
            foreach (var playback in em.GetBuffer<Playback>(actor, true))
                if (playback.Timeline == Cue && (playback.Flags & global::Tl.PlaybackFlags.Stopping) == 0) n++;
            return n;
        }
    }

    [TestFixture]
    public unsafe class PickedActorOwnershipCases
    {
        const ushort Cue=1;
        const uint Existing=7;
        [TestCase("cross-owner-queued", false)]
        [TestCase("cross-owner-queued", true)]
        [TestCase("direct-queued", false)]
        [TestCase("direct-queued", true)]
        [TestCase("direct-live", false)]
        [TestCase("direct-live", true)]
        [TestCase("stale-owner", false)]
        [TestCase("stale-owner", true)]
        public void PickedKeysDoNotAliasAnotherActorsReservation(string shape, bool collide)
        {
            global::Tl.LibraryTimeline* timelines=stackalloc global::Tl.LibraryTimeline[1];
            timelines[0]=new global::Tl.LibraryTimeline{ Id=Cue, Loop=1, Duration=60, Channel=0 };
            using var world=new World("PickedOwnership");
            var em=world.EntityManager; var library=em.CreateEntity();
            em.AddComponentData(library,new TimelineLibrary { View=new global::Tl.LibraryView { Version=1, TimelineCount=1, Timelines=timelines } });
            em.AddComponentData(library,new TimelineStep { Forward=true });
            var actor=em.CreateEntity(typeof(TimelineRequest),typeof(Playback),typeof(PlaybackSideState),typeof(TimelinePlaying));
            em.SetComponentEnabled<TimelinePlaying>(actor,false);
            var ownerA=MakeOwner(em,actor); var ownerB=MakeOwner(em,actor);
            var pick=world.CreateSystem<TlPickRequestSystem>(); var requests=world.CreateSystem<TimelineRequestSystem>(); var advance=world.CreateSystem<TimelineAdvanceSystem>();
            uint a=OwnerKey(ownerA,Existing), b=OwnerKey(ownerB,collide?Existing:Existing+1);
            uint protectedKey=Existing;
            if (shape=="cross-owner-queued") Start(em,ownerA,a);
            else if (shape=="direct-queued") Start(em,actor,Existing);
            else if (shape=="direct-live") {
                Start(em,actor,Existing); Apply(world,em,pick,requests,advance,false);
                Assert.That(Live(em,actor),Is.EqualTo(1)); Assert.That(HasLiveKey(em,actor,Existing),Is.True);
            }
            else if (shape=="stale-owner") {
                Start(em,ownerA,a); Apply(world,em,pick,requests,advance,true);
                protectedKey=Mapped(em,ownerA); Assert.That(HasLiveKey(em,actor,protectedKey),Is.True);
                Stop(em,actor,protectedKey); Apply(world,em,pick,requests,advance,false);
                Assert.That(Live(em,actor),Is.Zero,"old actor playback finished/stopped independently");
                Assert.That(Mapped(em,ownerA),Is.EqualTo(protectedKey),"old owning route still exists");
                b=OwnerKey(ownerB,collide?protectedKey:protectedKey+1u);
            }
            Start(em,ownerB,b); Apply(world,em,pick,requests,advance,true);
            if (shape=="cross-owner-queued") protectedKey=Mapped(em,ownerA);
            uint routedB=Mapped(em,ownerB); int liveBefore=Live(em,actor);
            bool bBefore=HasLiveKey(em,actor,routedB), protectedBefore=HasLiveKey(em,actor,protectedKey), stale=shape=="stale-owner";
            if(stale) Stop(em,ownerA,a); else Stop(em,ownerB,b);
            Apply(world,em,pick,requests,advance,true);
            int liveAfter=Live(em,actor); uint survivor=stale?routedB:protectedKey;
            TestContext.WriteLine($"shape={shape} collide={collide} keys={protectedKey}/{routedB} live={liveBefore}->{liveAfter} survivor={survivor}");
            Assert.That(routedB,Is.Not.EqualTo(protectedKey)); Assert.That(liveBefore,Is.EqualTo(stale?1:2));
            Assert.That(bBefore,Is.True); if(!stale) Assert.That(protectedBefore,Is.True);
            Assert.That(liveAfter,Is.EqualTo(1)); Assert.That(HasLiveKey(em,actor,survivor),Is.True);
        }
        [TestCase(0)] [TestCase(64)] [TestCase(65)]
        public void ReservedPendingKeysProbeAcrossUintWrap(int reserved)
        {
            global::Tl.LibraryTimeline* timelines=stackalloc global::Tl.LibraryTimeline[1];
            timelines[0]=new global::Tl.LibraryTimeline { Id=Cue, Loop=1, Duration=60, Channel=0 };
            using var world=new World("PickedKeyWindow");
            var em=world.EntityManager; var library=em.CreateEntity();
            em.AddComponentData(library,new TimelineLibrary { View=new global::Tl.LibraryView { Version=1, TimelineCount=1, Timelines=timelines } });
            em.AddComponentData(library,new TimelineStep { Forward=true });
            var actor=em.CreateEntity(typeof(TimelineRequest),typeof(Playback),typeof(PlaybackSideState),typeof(TimelinePlaying));
            em.SetComponentEnabled<TimelinePlaying>(actor,false); var owner=MakeOwner(em,actor);
            var pick=world.CreateSystem<TlPickRequestSystem>(); var requests=world.CreateSystem<TimelineRequestSystem>(); var advance=world.CreateSystem<TimelineAdvanceSystem>();
            const uint preferred=uint.MaxValue-31u;
            uint KeyAt(int offset)=>(uint)(((ulong)preferred-1u+(uint)offset)%uint.MaxValue+1u);
            for(int i=0;i<reserved;i++) Stop(em,actor,KeyAt(i));
            uint ownerKey=OwnerKey(owner,preferred);
            Start(em,owner,ownerKey); Apply(world,em,pick,requests,advance,true);
            Assert.That(Mapped(em,owner),Is.EqualTo(KeyAt(reserved)));
            Assert.That(Live(em,actor),Is.EqualTo(1)); Assert.That(HasLiveKey(em,actor,KeyAt(reserved)),Is.True);
            Stop(em,owner,ownerKey); Apply(world,em,pick,requests,advance,true); Assert.That(Live(em,actor),Is.Zero);
        }
        static Entity MakeOwner(EntityManager em,Entity actor)
        {
            var owner=em.CreateEntity(typeof(TimelineRequest),typeof(Playback),typeof(PlaybackSideState),typeof(TlPickedActor),typeof(TlTimelineSet),typeof(TlPickedRun));
            em.GetBuffer<TlTimelineSet>(owner).Add(new TlTimelineSet{Id=Cue});
            em.GetBuffer<TlPickedActor>(owner).Add(new TlPickedActor{ Found=actor, Slot=0, Set=0 }); return owner;
        }
        static uint OwnerKey(Entity owner,uint raw)
        {
            uint prefix=unchecked((uint)owner.Index*0xB492BF15u+(uint)owner.Version*0xD37220E3u+0x7AA07CD3u);
            uint ownerKey=unchecked((raw-prefix)*0x7528FDB5u);
            Assert.That(ownerKey,Is.Not.EqualTo(0u)); Assert.That(math.hash(new uint4((uint)owner.Index,(uint)owner.Version,0u,ownerKey)),Is.EqualTo(raw)); return ownerKey;
        }
        static void Start(EntityManager em,Entity row,uint key)=>em.GetBuffer<TimelineRequest>(row, false).Add(TimelineRequest.Start(-1,Cue,0,key));
        static void Stop(EntityManager em,Entity row,uint key)=>em.GetBuffer<TimelineRequest>(row, false).Add(TimelineRequest.StopInstance(-1,key));
        static void Apply(World world,EntityManager em,SystemHandle pick,SystemHandle requests,SystemHandle advance,bool forward)
        { if (forward) pick.Update(world.Unmanaged); em.CompleteAllTrackedJobs(); requests.Update(world.Unmanaged); advance.Update(world.Unmanaged); em.CompleteAllTrackedJobs(); }
        static uint Mapped(EntityManager em,Entity owner)
        { var runs=em.GetBuffer<TlPickedRun>(owner,true); Assert.That(runs.Length,Is.EqualTo(1)); return runs[0].Key; }
        static bool IsLive(Playback p)=>p.Timeline==Cue&&(p.Flags&global::Tl.PlaybackFlags.Stopping)==0;
        static int Live(EntityManager em,Entity row)
        { int count=0; foreach(var p in em.GetBuffer<Playback>(row,true)) if(IsLive(p)) count++; return count; }
        static bool HasLiveKey(EntityManager em,Entity row,uint key)
        { var slots=em.GetBuffer<Playback>(row,true); foreach(var side in em.GetBuffer<PlaybackSideState>(row,true)) if(side.InstanceKey==key&&side.Slot<slots.Length&&IsLive(slots[side.Slot])) return true; return false; }
        const int IndexedN = 64;
        static Entity MakeActor(EntityManager em)
        {
            var actor=em.CreateEntity(typeof(TimelineRequest),typeof(Playback),typeof(PlaybackSideState),typeof(TimelinePlaying));
            em.SetComponentEnabled<TimelinePlaying>(actor,false); return actor;
        }
        static void AddLibrary(EntityManager em,global::Tl.LibraryTimeline* timelines)
        {
            timelines[0]=new global::Tl.LibraryTimeline { Id=Cue, Loop=1, Duration=60, Channel=0 };
            var library=em.CreateEntity();
            em.AddComponentData(library,new TimelineLibrary { View=new global::Tl.LibraryView { Version=1, TimelineCount=1, Timelines=timelines } });
            em.AddComponentData(library,new TimelineStep { Forward=true });
        }
        [TestCase(false)] [TestCase(true)]
        public void IndexedBatchPreservesDirectKeys(bool liveFirst)
        {
            global::Tl.LibraryTimeline* timelines=stackalloc global::Tl.LibraryTimeline[1];
            using var world=new World("IndexedDirect");var em=world.EntityManager; AddLibrary(em,timelines);
            var actors=new Entity[IndexedN];var owners=new Entity[IndexedN];var ownerKeys=new uint[IndexedN];
            for(int i=0;i<IndexedN;i++){
                actors[i]=MakeActor(em);owners[i]=MakeOwner(em,actors[i]);ownerKeys[i]=OwnerKey(owners[i],Existing);Start(em,actors[i],Existing);
            }
            var pick=world.CreateSystem<TlPickRequestSystem>();var requests=world.CreateSystem<TimelineRequestSystem>();var advance=world.CreateSystem<TimelineAdvanceSystem>();
            if(liveFirst) Apply(world,em,pick,requests,advance,false);
            for(int i=0;i<IndexedN;i++) Start(em,owners[i],ownerKeys[i]);
            Apply(world,em,pick,requests,advance,true);
            for(int i=0;i<IndexedN;i++){
                uint routed=Mapped(em,owners[i]);Assert.That(routed,Is.Not.EqualTo(Existing));
                Assert.That(Live(em,actors[i]),Is.EqualTo(2));Assert.That(HasLiveKey(em,actors[i],routed),Is.True);Assert.That(HasLiveKey(em,actors[i],Existing),Is.True); Stop(em,owners[i],ownerKeys[i]);
            }
            Apply(world,em,pick,requests,advance,true);
            for(int i=0;i<IndexedN;i++){Assert.That(Live(em,actors[i]),Is.EqualTo(1));Assert.That(HasLiveKey(em,actors[i],Existing),Is.True);}
        }
        [Test]
        public void IndexedBatchReservesStaleMappingsOnOtherOwners()
        {
            global::Tl.LibraryTimeline* timelines=stackalloc global::Tl.LibraryTimeline[1];
            using var world=new World("IndexedStale");var em=world.EntityManager;AddLibrary(em,timelines);
            var actors=new Entity[IndexedN];var oldOwners=new Entity[IndexedN];var newOwners=new Entity[IndexedN];var oldKeys=new uint[IndexedN];var newKeys=new uint[IndexedN];var protectedKeys=new uint[IndexedN];
            for(int i=0;i<IndexedN;i++){
                actors[i]=MakeActor(em);oldOwners[i]=MakeOwner(em,actors[i]);newOwners[i]=MakeOwner(em,actors[i]);oldKeys[i]=OwnerKey(oldOwners[i],Existing);Start(em,oldOwners[i],oldKeys[i]);
            }
            var pick=world.CreateSystem<TlPickRequestSystem>();var requests=world.CreateSystem<TimelineRequestSystem>();var advance=world.CreateSystem<TimelineAdvanceSystem>();
            Apply(world,em,pick,requests,advance,true);
            for(int i=0;i<IndexedN;i++){protectedKeys[i]=Mapped(em,oldOwners[i]);Assert.That(HasLiveKey(em,actors[i],protectedKeys[i]),Is.True);Stop(em,actors[i],protectedKeys[i]);}
            Apply(world,em,pick,requests,advance,false);
            for(int i=0;i<IndexedN;i++){
                Assert.That(Live(em,actors[i]),Is.Zero);Assert.That(Mapped(em,oldOwners[i]),Is.EqualTo(protectedKeys[i]));
                foreach(var side in em.GetBuffer<PlaybackSideState>(actors[i],true)) Assert.That(side.InstanceKey,Is.Not.EqualTo(protectedKeys[i]));
                Assert.That(em.GetBuffer<TimelineRequest>(actors[i],true).Length,Is.Zero);
                newKeys[i]=OwnerKey(newOwners[i],protectedKeys[i]);Start(em,newOwners[i],newKeys[i]);
            }
            Apply(world,em,pick,requests,advance,true);
            for(int i=0;i<IndexedN;i++){
                uint selected=Mapped(em,newOwners[i]);Assert.That(selected,Is.Not.EqualTo(protectedKeys[i]));Assert.That(Live(em,actors[i]),Is.EqualTo(1));Assert.That(HasLiveKey(em,actors[i],selected),Is.True);Stop(em,oldOwners[i],oldKeys[i]);
            }
            Apply(world,em,pick,requests,advance,true);
            for(int i=0;i<IndexedN;i++){Assert.That(Live(em,actors[i]),Is.EqualTo(1));Assert.That(HasLiveKey(em,actors[i],Mapped(em,newOwners[i])),Is.True);}
        }
#if TL_ENTITIES && !TL_STANDIN
        [TestCase(1)]
        [TestCase(IndexedN)]
        public void LiveOwnerRouteReservationWitness(int n)
        {
            global::Tl.LibraryTimeline* timelines=stackalloc global::Tl.LibraryTimeline[1];
            using var world=new World("LiveOwnerRouteWitness");
            var em=world.EntityManager;
            AddLibrary(em,timelines);
            var actors=new Entity[n]; var oldOwners=new Entity[n]; var newOwners=new Entity[n];
            var oldKeys=new uint[n]; var protectedKeys=new uint[n]; var selected=new uint[n];
            for(int i=0;i<n;i++)
            {
                actors[i]=MakeActor(em); oldOwners[i]=MakeOwner(em,actors[i]); newOwners[i]=MakeOwner(em,actors[i]);
                oldKeys[i]=OwnerKey(oldOwners[i],Existing); Start(em,oldOwners[i],oldKeys[i]);
            }
            var pick=world.CreateSystem<TlPickRequestSystem>();
            var requests=world.CreateSystem<TimelineRequestSystem>(); var advance=world.CreateSystem<TimelineAdvanceSystem>();
            using var routed=new EntityQueryBuilder(global::Unity.Collections.Allocator.Temp).WithAll<TlPickedRun>()
                .WithOptions(EntityQueryOptions.IncludeDisabledEntities | EntityQueryOptions.IncludePrefab).Build(em);
            Apply(world,em,pick,requests,advance,true);
            for(int i=0;i<n;i++)
            {
                protectedKeys[i]=Mapped(em,oldOwners[i]);
                Assert.That(HasLiveKey(em,actors[i],protectedKeys[i]),Is.True);
                Stop(em,actors[i],protectedKeys[i]);
            }
            Apply(world,em,pick,requests,advance,false);
            for(int i=0;i<n;i++)
            {
                Assert.That(em.Exists(oldOwners[i]) && em.Exists(newOwners[i]) && em.Exists(actors[i]),Is.True);
                var runs=em.GetBuffer<TlPickedRun>(oldOwners[i],true);
                Assert.That(runs.Length,Is.EqualTo(1));
                var run=runs[0];
                Assert.That(run.Actor,Is.EqualTo(actors[i])); Assert.That(run.Pick,Is.Zero);
                Assert.That(run.Timeline,Is.EqualTo(Cue)); Assert.That(run.OwnerKey,Is.EqualTo(oldKeys[i]));
                Assert.That(run.Key,Is.EqualTo(protectedKeys[i]));
                Assert.That(em.GetBuffer<TlPickedRun>(newOwners[i],true).Length,Is.Zero);
                Assert.That(Live(em,actors[i]),Is.Zero);
                foreach(var side in em.GetBuffer<PlaybackSideState>(actors[i],true))
                    Assert.That(side.InstanceKey,Is.Not.EqualTo(protectedKeys[i]));
                Assert.That(em.GetBuffer<TimelineRequest>(actors[i],true).Length,Is.Zero);
            }

            int queryCount=routed.CalculateEntityCountWithoutFiltering();
            int oldRows=0, newRows=0, directCount=0, directMatches=0;
            var seenOld=new bool[n]; var seenNew=new bool[n];
            using(var rows=routed.ToEntityArray(global::Unity.Collections.Allocator.Temp))
            {
                foreach(var row in rows)
                {
                    int oldIndex=Array.IndexOf(oldOwners,row), newIndex=Array.IndexOf(newOwners,row);
                    if(oldIndex>=0 && !seenOld[oldIndex]) { seenOld[oldIndex]=true; oldRows++; }
                    if(newIndex>=0 && !seenNew[newIndex]) { seenNew[newIndex]=true; newRows++; }
                    foreach(var run in em.GetBuffer<TlPickedRun>(row,true))
                    {
                        directCount++;
                        if(run.Actor==actors[0] && run.Key==protectedKeys[0]) directMatches++;
                    }
                }
            }
            int scalarCount, scalarMatches, observedCount, observedMatches, mapFailures, mapCount;
            ulong scalarBusy, observedBusy;
            using(var observed=new global::Unity.Collections.NativeArray<ulong>(4,global::Unity.Collections.Allocator.TempJob))
            using(var index=new global::Unity.Collections.NativeHashMap<Entity,int>(n,global::Unity.Collections.Allocator.TempJob))
            {
                var scan=new RoutedReservationWitness
                {
                    Runs=em.GetBufferTypeHandle<TlPickedRun>(true), Actor=actors[0], Key=protectedKeys[0],
                    Observed=observed, Index=index
                };
                scan.RunByRef(routed);
                scalarCount=scan.Count; scalarMatches=scan.Matches; scalarBusy=scan.Busy;
                observedCount=(int)observed[0]; observedMatches=(int)observed[1]; mapFailures=(int)observed[2]; observedBusy=observed[3];
                mapCount=index.TryGetValue(actors[0],out var count)?count:0;
            }
            TestContext.WriteLine($"n={n} protected={protectedKeys[0]} query={queryCount} old/new={oldRows}/{newRows} direct={directCount}/{directMatches} scalar={scalarCount}/{scalarMatches} scalarBusy0={scalarBusy & 1ul} observed={observedCount}/{observedMatches} observedBusy0={observedBusy & 1ul} map={mapCount} mapFailures={mapFailures}");

            for(int i=0;i<n;i++) Start(em,newOwners[i],OwnerKey(newOwners[i],protectedKeys[i]));
            pick.Update(world.Unmanaged); em.CompleteAllTrackedJobs();
            int aliases=0, pendingAliases=0, unexpectedPending=0;
            for(int i=0;i<n;i++)
            {
                selected[i]=Mapped(em,newOwners[i]);
                if(selected[i]==protectedKeys[i]) aliases++;
                var pending=em.GetBuffer<TimelineRequest>(actors[i],true);
                if(pending.Length!=1 || pending[0].Op!=global::Tl.RequestOp.Start ||
                   pending[0].Timeline!=Cue || pending[0].InstanceKey!=selected[i]) unexpectedPending++;
                else if(pending[0].InstanceKey==protectedKeys[i]) pendingAliases++;
            }
            TestContext.WriteLine($"n={n} first={protectedKeys[0]}/{selected[0]} aliases={aliases} pendingAliases={pendingAliases} unexpectedPending={unexpectedPending}");
            requests.Update(world.Unmanaged); advance.Update(world.Unmanaged); em.CompleteAllTrackedJobs();
            int started=0, survived=0;
            for(int i=0;i<n;i++)
            {
                if(Live(em,actors[i])==1 && HasLiveKey(em,actors[i],selected[i])) started++;
                Stop(em,oldOwners[i],oldKeys[i]);
            }
            Apply(world,em,pick,requests,advance,true);
            for(int i=0;i<n;i++)
                if(Live(em,actors[i])==1 && HasLiveKey(em,actors[i],selected[i])) survived++;
            TestContext.WriteLine($"n={n} started={started} survived={survived}");
            Assert.That(queryCount,Is.EqualTo(2*n)); Assert.That(oldRows,Is.EqualTo(n)); Assert.That(newRows,Is.EqualTo(n));
            Assert.That(directCount,Is.EqualTo(n)); Assert.That(directMatches,Is.EqualTo(1));
            Assert.That(observedCount,Is.EqualTo(n)); Assert.That(observedMatches,Is.EqualTo(1)); Assert.That(mapFailures,Is.Zero);
            Assert.That(mapCount,Is.EqualTo(1));
            // Plain job fields remain diagnostic: the native RunByRef witness
            // does not return them reliably. Shared storage is the contract.
            Assert.That(observedBusy & 1ul,Is.EqualTo(1ul));
            Assert.That(aliases,Is.Zero); Assert.That(pendingAliases,Is.Zero); Assert.That(unexpectedPending,Is.Zero);
            Assert.That(started,Is.EqualTo(n)); Assert.That(survived,Is.EqualTo(n));
        }

        [global::Unity.Burst.BurstCompile]
        struct RoutedReservationWitness : IJobChunk
        {
            [global::Unity.Collections.ReadOnly] public BufferTypeHandle<TlPickedRun> Runs;
            public Entity Actor;
            public uint Key;
            public int Count, Matches;
            public ulong Busy;
            public global::Unity.Collections.NativeArray<ulong> Observed;
            public global::Unity.Collections.NativeHashMap<Entity,int> Index;
            public void Execute(in ArchetypeChunk chunk,int unfilteredChunkIndex,bool useEnabledMask,in global::Unity.Burst.Intrinsics.v128 chunkEnabledMask)
            {
                var buffers=chunk.GetBufferAccessor(ref Runs);
                var rows=new ChunkEntityEnumerator(useEnabledMask,chunkEnabledMask,chunk.Count);
                while(rows.NextEntityIndex(out var row))
                    foreach(var run in buffers[row])
                    {
                        Count++; Observed[0]++;
                        if(run.Key!=Key) continue;
                        if(Index.TryGetValue(run.Actor,out var count)) Index[run.Actor]=count+1;
                        else if(!Index.TryAdd(run.Actor,1)) Observed[2]++;
                        if(run.Actor!=Actor) continue;
                        Matches++; Observed[1]++; Busy|=1ul; Observed[3]|=1ul;
                    }
            }
        }
#endif

        [TestCase(false)] [TestCase(true)]
        public void IndexedBatchUpdatesReservationsOnRemovalAndRestart(bool explicitStop)
        {
            global::Tl.LibraryTimeline* timelines=stackalloc global::Tl.LibraryTimeline[1];
            using var world=new World("IndexedRestart");var em=world.EntityManager;AddLibrary(em,timelines);
            var actors=new Entity[IndexedN];var owners=new Entity[IndexedN];var ownerKeys=new uint[IndexedN];var previous=new uint[IndexedN];
            for(int i=0;i<IndexedN;i++){
                actors[i]=MakeActor(em);owners[i]=MakeOwner(em,actors[i]);ownerKeys[i]=OwnerKey(owners[i],Existing);Start(em,owners[i],ownerKeys[i]);
            }
            var pick=world.CreateSystem<TlPickRequestSystem>();var requests=world.CreateSystem<TimelineRequestSystem>();var advance=world.CreateSystem<TimelineAdvanceSystem>();
            Apply(world,em,pick,requests,advance,true);
            for(int i=0;i<IndexedN;i++){
                previous[i]=Mapped(em,owners[i]);Assert.That(HasLiveKey(em,actors[i],previous[i]),Is.True);
                if(explicitStop) Stop(em,owners[i],ownerKeys[i]); Start(em,owners[i],ownerKeys[i]);
            }
            Apply(world,em,pick,requests,advance,true);
            for(int i=0;i<IndexedN;i++){
                uint replacement=Mapped(em,owners[i]);Assert.That(replacement,Is.Not.EqualTo(previous[i]),"old pending stop cannot target replacement");
                Assert.That(Live(em,actors[i]),Is.EqualTo(1));Assert.That(HasLiveKey(em,actors[i],replacement),Is.True);Assert.That(HasLiveKey(em,actors[i],previous[i]),Is.False);Stop(em,owners[i],ownerKeys[i]);
            }
            Apply(world,em,pick,requests,advance,true);
            for(int i=0;i<IndexedN;i++) Assert.That(Live(em,actors[i]),Is.Zero);
        }
        [Test]
        public void IndexedScratchBudgetFallsBackWithoutLosingTrackedRoutes()
        {
            global::Tl.LibraryTimeline* timelines=stackalloc global::Tl.LibraryTimeline[1];
            using var world=new World("IndexBudgetFallback");var em=world.EntityManager;AddLibrary(em,timelines);
            var actor=MakeActor(em);var owner=MakeOwner(em,actor);
            for(int i=1;i<IndexedN;i++) MakeOwner(em,actor);
            var pick=world.CreateSystem<TlPickRequestSystem>();var requests=world.CreateSystem<TimelineRequestSystem>();var advance=world.CreateSystem<TimelineAdvanceSystem>();
            for(uint i=0;i<70;i++) Start(em,owner,OwnerKey(owner,1000u+i));
            Apply(world,em,pick,requests,advance,true);
            var runs=em.GetBuffer<TlPickedRun>(owner,true);
            Assert.That(runs.Length,Is.EqualTo(64));Assert.That(Live(em,actor),Is.EqualTo(64));
            foreach(var run in runs) Assert.That(HasLiveKey(em,actor,run.Key),Is.True);
            uint stop=runs[0].OwnerKey;
            Stop(em,owner,stop);Apply(world,em,pick,requests,advance,true);
            Assert.That(Live(em,actor),Is.EqualTo(63));
        }


        [Test]
        public void SparseSharedResultReseedsAcrossTwoOrderedPicks()
        {
            global::Tl.LibraryTimeline* timelines=stackalloc global::Tl.LibraryTimeline[1];
            using var world=new World("SparseSharedResult");
            var em=world.EntityManager;
            AddLibrary(em,timelines);
            var reserved=MakeActor(em); var clean=MakeActor(em);
            var oldOwner=MakeOwner(em,reserved); var owner=MakeOwner(em,reserved);
            em.GetBuffer<TlPickedActor>(owner,false).Add(new TlPickedActor { Found=clean, Slot=0, Set=0 });
            var pick=world.CreateSystem<TlPickRequestSystem>();
            var requests=world.CreateSystem<TimelineRequestSystem>(); var advance=world.CreateSystem<TimelineAdvanceSystem>();
            var oldKey=OwnerKey(oldOwner,Existing); Start(em,oldOwner,oldKey);
            Apply(world,em,pick,requests,advance,true);
            Assert.That(Mapped(em,oldOwner),Is.EqualTo(Existing));
            Stop(em,reserved,Existing); Apply(world,em,pick,requests,advance,false);
            Assert.That(Live(em,reserved),Is.Zero); Assert.That(Mapped(em,oldOwner),Is.EqualTo(Existing));

            var ownerKey=OwnerKey(owner,Existing);
            var cleanPreferred=math.max(1u,math.hash(new uint4((uint)owner.Index,(uint)owner.Version,1u,ownerKey)));
            Start(em,owner,ownerKey); Apply(world,em,pick,requests,advance,true);
            var runs=em.GetBuffer<TlPickedRun>(owner,true);
            Assert.That(runs.Length,Is.EqualTo(2));
            Assert.That(runs[0].Actor,Is.EqualTo(reserved)); Assert.That(runs[0].Pick,Is.Zero);
            Assert.That(runs[1].Actor,Is.EqualTo(clean)); Assert.That(runs[1].Pick,Is.EqualTo(1));
            var reservedKey=runs[0].Key; var cleanKey=runs[1].Key;
            Assert.That(reservedKey,Is.EqualTo(Existing+1)); Assert.That(cleanKey,Is.EqualTo(cleanPreferred));
            Assert.That(HasLiveKey(em,reserved,reservedKey),Is.True); Assert.That(HasLiveKey(em,clean,cleanKey),Is.True);
            Stop(em,oldOwner,oldKey); Apply(world,em,pick,requests,advance,true);
            Assert.That(Live(em,reserved),Is.EqualTo(1)); Assert.That(Live(em,clean),Is.EqualTo(1));
            Assert.That(HasLiveKey(em,reserved,reservedKey),Is.True); Assert.That(HasLiveKey(em,clean,cleanKey),Is.True);
            Stop(em,owner,ownerKey); Apply(world,em,pick,requests,advance,true);
            Assert.That(Live(em,reserved),Is.Zero); Assert.That(Live(em,clean),Is.Zero);
        }

        [Test]
        public void IndexBudgetDropStillReservesAnOldLiveOwnerMapping()
        {
            global::Tl.LibraryTimeline* timelines=stackalloc global::Tl.LibraryTimeline[1];
            using var world=new World("IndexDropReservation");
            var em=world.EntityManager;
            AddLibrary(em,timelines);
            var actor=MakeActor(em);
            var oldOwner=MakeOwner(em,actor); var owner=MakeOwner(em,actor);
            for(int i=2;i<IndexedN;i++) MakeOwner(em,actor);
            var pick=world.CreateSystem<TlPickRequestSystem>();
            var requests=world.CreateSystem<TimelineRequestSystem>(); var advance=world.CreateSystem<TimelineAdvanceSystem>();
            var oldKey=OwnerKey(oldOwner,Existing); Start(em,oldOwner,oldKey);
            Apply(world,em,pick,requests,advance,true);
            Assert.That(Mapped(em,oldOwner),Is.EqualTo(Existing));
            Stop(em,actor,Existing); Apply(world,em,pick,requests,advance,false);
            Assert.That(Live(em,actor),Is.Zero); Assert.That(Mapped(em,oldOwner),Is.EqualTo(Existing));

            // A single ordered buffer crosses the scratch index's owner-head
            // budget before its final preferred key meets the old reservation.
            for(uint i=0;i<70;i++) Start(em,owner,OwnerKey(owner,1000u+i));
            var finalOwnerKey=OwnerKey(owner,Existing);
            Start(em,owner,finalOwnerKey); Apply(world,em,pick,requests,advance,true);
            var runs=em.GetBuffer<TlPickedRun>(owner,true);
            Assert.That(runs.Length,Is.EqualTo(64)); Assert.That(Live(em,actor),Is.EqualTo(64));
            var keys=new uint[runs.Length]; uint finalKey=0;
            for(int i=0;i<runs.Length;i++)
            {
                var run=runs[i]; keys[i]=run.Key;
                Assert.That(run.Key,Is.Not.EqualTo(Existing)); Assert.That(HasLiveKey(em,actor,run.Key),Is.True);
                if(run.OwnerKey==finalOwnerKey) finalKey=run.Key;
            }
            Array.Sort(keys);
            for(int i=1;i<keys.Length;i++) Assert.That(keys[i],Is.Not.EqualTo(keys[i-1]));
            Assert.That(finalKey,Is.EqualTo(Existing+1));
            Stop(em,oldOwner,oldKey); Apply(world,em,pick,requests,advance,true);
            Assert.That(Live(em,actor),Is.EqualTo(64)); Assert.That(HasLiveKey(em,actor,finalKey),Is.True);
            foreach(var key in keys) Assert.That(HasLiveKey(em,actor,key),Is.True);
            Stop(em,owner,finalOwnerKey); Apply(world,em,pick,requests,advance,true);
            Assert.That(Live(em,actor),Is.EqualTo(63)); Assert.That(HasLiveKey(em,actor,finalKey),Is.False);
        }

        [Test]
        public void SmallDenseBatchPreservesDirectActorKeys()
        {
            const int n = 32;
            global::Tl.LibraryTimeline* timelines = stackalloc global::Tl.LibraryTimeline[1];
            using var world = new World("EarlyIndexedDirect");
            var em = world.EntityManager;
            AddLibrary(em, timelines);
            var actors = new Entity[n];
            var owners = new Entity[n];
            var ownerKeys = new uint[n];
            for (int i = 0; i < n; i++)
            {
                actors[i] = MakeActor(em);
                owners[i] = MakeOwner(em, actors[i]);
                ownerKeys[i] = OwnerKey(owners[i], Existing);
                Start(em, actors[i], Existing);
                Start(em, owners[i], ownerKeys[i]);
            }
            var pick = world.CreateSystem<TlPickRequestSystem>();
            var requests = world.CreateSystem<TimelineRequestSystem>();
            var advance = world.CreateSystem<TimelineAdvanceSystem>();
            Apply(world, em, pick, requests, advance, true);
            for (int i = 0; i < n; i++)
            {
                var key = Mapped(em, owners[i]);
                Assert.That(key, Is.EqualTo(Existing + 1));
                Assert.That(Live(em, actors[i]), Is.EqualTo(2));
                Assert.That(HasLiveKey(em, actors[i], Existing) && HasLiveKey(em, actors[i], key), Is.True);
                Stop(em, owners[i], ownerKeys[i]);
            }
            Apply(world, em, pick, requests, advance, true);
            for (int i = 0; i < n; i++)
            {
                Assert.That(Live(em, actors[i]), Is.EqualTo(1));
                Assert.That(HasLiveKey(em, actors[i], Existing), Is.True);
            }
        }

        [TestCase(false)] [TestCase(true)]
        public void SparseTwoStartsAmongManyOwnersDoNotAffectIdleRoutes(bool far)
        {
            const int n = 1024;
            int second = far ? n - 1 : 1;
            global::Tl.LibraryTimeline* timelines = stackalloc global::Tl.LibraryTimeline[1];
            using var world = new World("EarlyIndexedSparse");
            var em = world.EntityManager;
            AddLibrary(em, timelines);
            var actors = new Entity[n];
            var owners = new Entity[n];
            var keys = new uint[n];
            for (int i = 0; i < n; i++)
            {
                actors[i] = MakeActor(em);
                owners[i] = MakeOwner(em, actors[i]);
                if (i != 0 && i != second) continue;
                keys[i] = OwnerKey(owners[i], Existing);
                Start(em, actors[i], Existing);
                Start(em, owners[i], keys[i]);
            }
            var pick = world.CreateSystem<TlPickRequestSystem>();
            var requests = world.CreateSystem<TimelineRequestSystem>();
            var advance = world.CreateSystem<TimelineAdvanceSystem>();
            Apply(world, em, pick, requests, advance, true);
            for (int i = 0; i < n; i++)
            {
                if (i == 0 || i == second)
                {
                    var key = Mapped(em, owners[i]);
                    Assert.That(key, Is.EqualTo(Existing + 1));
                    Assert.That(Live(em, actors[i]), Is.EqualTo(2));
                    Assert.That(HasLiveKey(em, actors[i], Existing) && HasLiveKey(em, actors[i], key), Is.True);
                    Stop(em, owners[i], keys[i]);
                }
                else
                {
                    Assert.That(em.GetBuffer<TlPickedRun>(owners[i], true).Length, Is.Zero);
                    Assert.That(Live(em, actors[i]), Is.Zero);
                }
            }
            Apply(world, em, pick, requests, advance, true);
            foreach (var i in new[] { 0, second })
            {
                Assert.That(Live(em, actors[i]), Is.EqualTo(1));
                Assert.That(HasLiveKey(em, actors[i], Existing), Is.True);
            }
        }

        [Test]
        public void StartsAfterLongNonStartPrefixesStillRouteOnce()
        {
            const int n = 64;
            global::Tl.LibraryTimeline* timelines = stackalloc global::Tl.LibraryTimeline[1];
            using var world = new World("EarlyIndexedHiddenTail");
            var em = world.EntityManager;
            AddLibrary(em, timelines);
            var actors = new Entity[n];
            var owners = new Entity[n];
            for (int i = 0; i < n; i++)
            {
                actors[i] = MakeActor(em);
                owners[i] = MakeOwner(em, actors[i]);
                for (uint j = 0; j < 4; j++) Stop(em, owners[i], 1000u + j);
                // A nonexistent timeline Start is not a valid picked activation.
                em.GetBuffer<TimelineRequest>(owners[i], false).Add(TimelineRequest.Start(-1, 2, 0, 99999));
                Start(em, owners[i], OwnerKey(owners[i], Existing));
            }
            var pick = world.CreateSystem<TlPickRequestSystem>();
            var requests = world.CreateSystem<TimelineRequestSystem>();
            var advance = world.CreateSystem<TimelineAdvanceSystem>();
            Apply(world, em, pick, requests, advance, true);
            for (int i = 0; i < n; i++)
            {
                Assert.That(Mapped(em, owners[i]), Is.EqualTo(Existing));
                Assert.That(Live(em, actors[i]), Is.EqualTo(1));
                Assert.That(Live(em, owners[i]), Is.EqualTo(1));
                Assert.That(HasLiveKey(em, actors[i], Existing), Is.True);
            }
        }

        [Test]
        public void InvalidStartHintsCannotAdmitAnExtraRoute()
        {
            const int n = 32;
            global::Tl.LibraryTimeline* timelines = stackalloc global::Tl.LibraryTimeline[1];
            using var world = new World("EarlyIndexedInvalidHints");
            var em = world.EntityManager;
            AddLibrary(em, timelines);
            for (int i = 0; i < n; i++) MakeOwner(em, MakeActor(em));
            using var query = em.CreateEntityQuery(ComponentType.ReadOnly<TlPickedActor>(), ComponentType.ReadOnly<TlTimelineSet>(), ComponentType.ReadOnly<TimelineRequest>());
            using var owners = query.ToEntityArray(global::Unity.Collections.Allocator.Temp);
            for (int i = 0; i < n; i++)
            {
                var key = i < 2 ? OwnerKey(owners[i], Existing) : 12345u;
                em.GetBuffer<TimelineRequest>(owners[i], false).Add(TimelineRequest.Start(-1, i < 2 ? Cue : (ushort)2, 0, key));
            }
            var pick = world.CreateSystem<TlPickRequestSystem>();
            var requests = world.CreateSystem<TimelineRequestSystem>();
            var advance = world.CreateSystem<TimelineAdvanceSystem>();
            Apply(world, em, pick, requests, advance, true);
            for (int i = 0; i < n; i++)
            {
                var actor = em.GetBuffer<TlPickedActor>(owners[i], true)[0].Found;
                if (i < 2)
                {
                    Assert.That(Mapped(em, owners[i]), Is.EqualTo(Existing));
                    Assert.That(Live(em, actor), Is.EqualTo(1));
                    Assert.That(HasLiveKey(em, actor, Existing), Is.True);
                }
                else
                {
                    Assert.That(em.GetBuffer<TlPickedRun>(owners[i], true).Length, Is.Zero);
                    Assert.That(Live(em, actor), Is.Zero);
                }
            }
        }

        [Test]
        public void RetargetAndRemovedOwnerLeaveNoStaleRouteAcrossUpdates()
        {
            const int n = 64;
            global::Tl.LibraryTimeline* timelines = stackalloc global::Tl.LibraryTimeline[1];
            using var world = new World("EarlyIndexedRetarget");
            var em = world.EntityManager;
            AddLibrary(em, timelines);
            var previous = new Entity[n];
            var next = new Entity[n];
            var owners = new Entity[n];
            var keys = new uint[n];
            for (int i = 0; i < n; i++)
            {
                previous[i] = MakeActor(em);
                next[i] = MakeActor(em);
                owners[i] = MakeOwner(em, previous[i]);
                keys[i] = OwnerKey(owners[i], Existing);
                Start(em, owners[i], keys[i]);
            }
            var pick = world.CreateSystem<TlPickRequestSystem>();
            var requests = world.CreateSystem<TimelineRequestSystem>();
            var advance = world.CreateSystem<TimelineAdvanceSystem>();
            Apply(world, em, pick, requests, advance, true);
            for (int i = 0; i < n; i++) Assert.That(HasLiveKey(em, previous[i], Existing), Is.True);

            em.RemoveComponent<TlPickedActor>(owners[1]);
            for (int i = 0; i < n; i++)
            {
                if (i == 1) continue;
                var picks = em.GetBuffer<TlPickedActor>(owners[i], false);
                var binding = picks[0];
                binding.Found = i == 0 ? Entity.Null : next[i];
                picks[0] = binding;
                if (i >= 2) Start(em, next[i], Existing);
                Start(em, owners[i], keys[i]);
            }
            Apply(world, em, pick, requests, advance, true);
            for (int i = 0; i < n; i++)
            {
                Assert.That(Live(em, previous[i]), Is.Zero);
                if (i < 2)
                {
                    Assert.That(!em.HasBuffer<TlPickedRun>(owners[i]) || em.GetBuffer<TlPickedRun>(owners[i], true).Length == 0, Is.True);
                    Assert.That(Live(em, next[i]), Is.Zero);
                }
                else
                {
                    var key = Mapped(em, owners[i]);
                    Assert.That(key, Is.EqualTo(Existing + 1));
                    Assert.That(Live(em, next[i]), Is.EqualTo(2));
                    Assert.That(HasLiveKey(em, next[i], Existing) && HasLiveKey(em, next[i], key), Is.True);
                }
            }

            em.AddBuffer<TlPickedActor>(owners[1]).Add(new TlPickedActor { Found = next[1], Slot = 0, Set = 0 });
            var restored = em.GetBuffer<TlPickedActor>(owners[0], false);
            var restoredBinding = restored[0]; restoredBinding.Found = next[0]; restored[0] = restoredBinding;
            Start(em, owners[0], keys[0]);
            Start(em, owners[1], keys[1]);
            Apply(world, em, pick, requests, advance, true);
            for (int i = 0; i < 2; i++)
            {
                Assert.That(Mapped(em, owners[i]), Is.EqualTo(Existing));
                Assert.That(Live(em, next[i]), Is.EqualTo(1));
                Assert.That(HasLiveKey(em, next[i], Existing), Is.True);
                Assert.That(Live(em, previous[i]), Is.Zero);
            }
        }


        [Test]
        public void Uint4HashMatchesUnityKnownValuesAndModularReference()
        {
            // Unity-Technologies/Unity.Mathematics uint4.gen.cs (tag 1.2.5 and master).
            Assert.That(math.hash(new uint4(0, 0, 0, 0)), Is.EqualTo(0x7AA07CD3u));
            Assert.That(math.hash(new uint4(1, 0, 0, 0)), Is.EqualTo(0x2F333BE8u));
            Assert.That(math.hash(new uint4(0, 1, 0, 0)), Is.EqualTo(0x4E129DB6u));
            Assert.That(math.hash(new uint4(0, 0, 1, 0)), Is.EqualTo(0xF5433F90u));
            Assert.That(math.hash(new uint4(0, 0, 0, 1)), Is.EqualTo(0x5C0C4570u));
            Assert.That(math.hash(new uint4(1, 2, 3, 4)), Is.EqualTo(0xCBAEE859u));
            Assert.That(math.hash(new uint4(uint.MaxValue, uint.MaxValue, uint.MaxValue, uint.MaxValue)), Is.EqualTo(0x968D1181u));
            Assert.That(math.hash(new uint4(0x12345678u, 0x9ABCDEF0u, 0x80000000u, uint.MaxValue)), Is.EqualTo(0x3CAB02DEu));
            Assert.That(math.hash(new uint4(0x3B98F9B9u, 0, 0, 0)), Is.Zero);
            Assert.That(math.hash(new uint4(0x79DD91F6u, 0, 0, 0)), Is.EqualTo(1u));

            // Independent widened products, reduced modulo 2^32 after each addition.
            uint seed = 0x8F56ABD1u;
            uint Next()
            {
                seed ^= seed << 13;
                seed ^= seed >> 17;
                seed ^= seed << 5;
                return seed;
            }
            uint AddLane(uint current, uint lane, uint multiplier) =>
                (uint)(((ulong)current + (ulong)lane * multiplier) & uint.MaxValue);
            for (int i = 0; i < 4096; i++)
            {
                var v = new uint4(Next(), Next(), Next(), Next());
                uint expected = AddLane(0x7AA07CD3u, v.x, 0xB492BF15u);
                expected = AddLane(expected, v.y, 0xD37220E3u);
                expected = AddLane(expected, v.z, 0x7AA2C2BDu);
                expected = AddLane(expected, v.w, 0xE16BC89Du);
                Assert.That(math.hash(v), Is.EqualTo(expected));
            }
        }
    }

    [TestFixture]
    public unsafe class RouteCountReuseTests
    {
        const ushort Cue = 1;

        static Entity Actor(EntityManager em)
        {
            var row = em.CreateEntity(typeof(TimelineRequest), typeof(Playback), typeof(PlaybackSideState), typeof(TimelinePlaying));
            em.SetComponentEnabled<TimelinePlaying>(row, false);
            return row;
        }

        static Entity Owner(EntityManager em, Entity actor)
        {
            var row = em.CreateEntity(typeof(TimelineRequest), typeof(Playback), typeof(PlaybackSideState), typeof(TlPickedActor), typeof(TlTimelineSet), typeof(TlPickedRun));
            em.GetBuffer<TlTimelineSet>(row).Add(new TlTimelineSet { Id = Cue });
            em.GetBuffer<TlPickedActor>(row).Add(new TlPickedActor { Found = actor, Slot = 0, Set = 0 });
            return row;
        }

        static uint OwnerKey(Entity owner, uint raw)
        {
            uint prefix = unchecked((uint)owner.Index * 0xB492BF15u + (uint)owner.Version * 0xD37220E3u + 0x7AA07CD3u);
            uint k = unchecked((raw - prefix) * 0x7528FDB5u);
            Assert.That(k, Is.Not.EqualTo(0u));
            Assert.That(math.hash(new uint4((uint)owner.Index, (uint)owner.Version, 0u, k)), Is.EqualTo(raw));
            return k;
        }

        static void Start(EntityManager em, Entity row, uint key) => em.GetBuffer<TimelineRequest>(row, false).Add(TimelineRequest.Start(-1, Cue, 0, key));
        static void Stop(EntityManager em, Entity row, uint key) => em.GetBuffer<TimelineRequest>(row, false).Add(TimelineRequest.StopInstance(-1, key));

        static void SetupLibrary(EntityManager em, global::Tl.LibraryTimeline* timelines)
        {
            timelines[0] = new global::Tl.LibraryTimeline { Id = Cue, Loop = 1, Duration = 60, Channel = 0 };
            var library = em.CreateEntity();
            em.AddComponentData(library, new TimelineLibrary { View = new global::Tl.LibraryView { Version = 1, TimelineCount = 1, Timelines = timelines } });
            em.AddComponentData(library, new TimelineStep { Forward = true });
        }

        static void Apply(World world, SystemHandle pick, SystemHandle requests, SystemHandle advance, bool forward)
        {
            if (forward) pick.Update(world.Unmanaged);
            var em = world.EntityManager;
            em.CompleteAllTrackedJobs();
            requests.Update(world.Unmanaged);
            advance.Update(world.Unmanaged);
            em.CompleteAllTrackedJobs();
        }

        static HashSet<uint> Mapped(EntityManager em, Entity owner)
        {
            var keys = new HashSet<uint>();
            foreach (var run in em.GetBuffer<TlPickedRun>(owner, true))
                Assert.That(keys.Add(run.Key), Is.True);
            return keys;
        }

        static HashSet<uint> Live(EntityManager em, Entity actor)
        {
            var keys = new HashSet<uint>();
            var playbacks = em.GetBuffer<Playback>(actor, true);
            foreach (var side in em.GetBuffer<PlaybackSideState>(actor, true))
            {
                if (side.Slot >= playbacks.Length) continue;
                var play = playbacks[side.Slot];
                if (play.Timeline == Cue && (play.Flags & global::Tl.PlaybackFlags.Stopping) == 0)
                    Assert.That(keys.Add(side.InstanceKey), Is.True);
            }
            return keys;
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void AskingCensusKeepsRetainedAndCleanedRoutesVisible(int mode)
        {
            const int n = 32;
            global::Tl.LibraryTimeline* timelines = stackalloc global::Tl.LibraryTimeline[1];
            using var world = new World("AskingCensusRoutes");
            var em = world.EntityManager; SetupLibrary(em, timelines);
            var actors = new Entity[n];
            var owners = new Entity[n];
            for (var i = 0; i < n; i++)
            {
                actors[i] = Actor(em);
                owners[i] = Owner(em, actors[i]);
            }
            var retained = Owner(em, actors[0]);
            var retainedKey = OwnerKey(retained, 1);
            var pick = world.CreateSystem<TlPickRequestSystem>();
            var requests = world.CreateSystem<TimelineRequestSystem>();
            var advance = world.CreateSystem<TimelineAdvanceSystem>();
            Start(em, retained, retainedKey);
            Apply(world, pick, requests, advance, true);
            CollectionAssert.AreEquivalent(new uint[] { 1 }, Mapped(em, retained));
            CollectionAssert.AreEquivalent(new uint[] { 1 }, Live(em, actors[0]));
            Stop(em, actors[0], 1);
            Apply(world, pick, requests, advance, false);
            Assert.That(Live(em, actors[0]), Is.Empty);
            CollectionAssert.AreEquivalent(new uint[] { 1 }, Mapped(em, retained));
            Assert.That(em.GetBuffer<TimelineRequest>(actors[0], true).Length, Is.Zero);
            foreach (var side in em.GetBuffer<PlaybackSideState>(actors[0], true))
                Assert.That(side.InstanceKey, Is.Not.EqualTo(1u));
            if (mode == 0) em.GetBuffer<TimelineRequest>(retained, false).Clear();
            else if (mode == 1) em.RemoveComponent<TimelineRequest>(retained);
            else if (mode == 2) em.AddComponent<Prefab>(retained);
            else if (mode == 3) em.AddComponent<Disabled>(retained);
            else em.DestroyEntity(retained);
            for (var i = 0; i < n; i++) Start(em, owners[i], OwnerKey(owners[i], 1));

            pick.Update(world.Unmanaged);
            em.CompleteAllTrackedJobs();
            var cleaned = mode >= 3;
            var pending = em.GetBuffer<TimelineRequest>(actors[0], true);
            Assert.That(pending.Length, Is.EqualTo(cleaned ? 2 : 1));
            if (cleaned)
            {
                Assert.That(pending[0].Op, Is.EqualTo(global::Tl.RequestOp.StopInstance));
                Assert.That(pending[0].InstanceKey, Is.EqualTo(1u));
                Assert.That(em.Exists(retained) && em.HasBuffer<TlPickedRun>(retained), Is.False);
            }
            else
            {
                var old = em.GetBuffer<TlPickedRun>(retained, true);
                Assert.That(old.Length, Is.EqualTo(1));
                Assert.That(old[0].Actor, Is.EqualTo(actors[0]));
                Assert.That(old[0].OwnerKey, Is.EqualTo(retainedKey));
                Assert.That(old[0].Key, Is.EqualTo(1u));
            }
            Assert.That(pending[pending.Length - 1].Op, Is.EqualTo(global::Tl.RequestOp.Start));
            Assert.That(pending[pending.Length - 1].InstanceKey, Is.EqualTo(2u));
            for (var i = 0; i < n; i++)
            {
                CollectionAssert.AreEquivalent(new uint[] { i == 0 ? 2u : 1u }, Mapped(em, owners[i]));
                if (i == 0) continue;
                var ask = em.GetBuffer<TimelineRequest>(actors[i], true);
                Assert.That(ask.Length, Is.EqualTo(1));
                Assert.That(ask[0].Op, Is.EqualTo(global::Tl.RequestOp.Start));
                Assert.That(ask[0].InstanceKey, Is.EqualTo(1u));
            }

            Apply(world, pick, requests, advance, false);
            for (var i = 0; i < n; i++)
                CollectionAssert.AreEquivalent(new uint[] { i == 0 ? 2u : 1u }, Live(em, actors[i]));
            for (var i = 0; i < n; i++) Stop(em, owners[i], OwnerKey(owners[i], 1));
            Apply(world, pick, requests, advance, true);
            for (var i = 0; i < n; i++)
            {
                Assert.That(Mapped(em, owners[i]), Is.Empty);
                Assert.That(Live(em, actors[i]), Is.Empty);
            }
            if (!cleaned) CollectionAssert.AreEquivalent(new uint[] { 1 }, Mapped(em, retained));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DensePrefillDuplicatesAndQueuedNewRoutesKeepExactOwnership(bool keepOne)
        {
            const int n = 32;
            const ushort fillerCue = 2;
            global::Tl.LibraryTimeline* timelines = stackalloc global::Tl.LibraryTimeline[2];
            timelines[0] = new global::Tl.LibraryTimeline { Id = Cue, Loop = 1, Duration = 60, Channel = 0 };
            timelines[1] = new global::Tl.LibraryTimeline { Id = fillerCue, Loop = 1, Duration = 60, Channel = 0 };
            using var world = new World("PrefillMultiplicity");
            var em = world.EntityManager;
            var library = em.CreateEntity();
            em.AddComponentData(library, new TimelineLibrary { View = new global::Tl.LibraryView { Version = 1, TimelineCount = 2, Timelines = timelines } });
            em.AddComponentData(library, new TimelineStep { Forward = true });
            var actor = Actor(em);
            var filler = Actor(em);
            var owner = Owner(em, actor);
            em.GetBuffer<TlTimelineSet>(owner).Add(new TlTimelineSet { Id = fillerCue });
            em.GetBuffer<TlPickedActor>(owner).Add(new TlPickedActor { Found = filler, Slot = 1, Set = 1 });
            for (var i = 1; i < n; i++) Owner(em, filler);

            var a = OwnerKey(owner, 0);
            var b = OwnerKey(owner, 1);
            Assert.That(a, Is.Not.EqualTo(b));
            var legacy = em.GetBuffer<TlPickedRun>(owner);
            legacy.Add(new TlPickedRun { Actor = actor, Pick = 0, Timeline = Cue, OwnerKey = a, Key = 1 });
            legacy.Add(new TlPickedRun { Actor = actor, Pick = 0, Timeline = Cue, OwnerKey = b, Key = 1 });
            em.RemoveComponent<TimelineRequest>(actor);
            Assert.That(em.HasBuffer<TimelineRequest>(actor), Is.False);
            Assert.That(Live(em, actor), Is.Empty);

            var fillerKeys = new Dictionary<uint, uint>();
            var prefix = unchecked((uint)owner.Index * 0xB492BF15u + (uint)owner.Version * 0xD37220E3u + 0x7AA2C2BDu + 0x7AA07CD3u);
            for (uint raw = 1000; raw < 1011 && fillerKeys.Count < 8; raw++)
            {
                var key = unchecked((raw - prefix) * 0x7528FDB5u);
                if (key == 0 || key == a || key == b) continue;
                Assert.That(math.hash(new uint4((uint)owner.Index, (uint)owner.Version, 1u, key)), Is.EqualTo(raw));
                fillerKeys.Add(key, raw);
                em.GetBuffer<TimelineRequest>(owner, false).Add(TimelineRequest.Start(-1, fillerCue, 0, key));
            }
            Assert.That(fillerKeys.Count, Is.EqualTo(8));

            Stop(em, owner, a);
            if (keepOne)
            {
                Start(em, owner, a);
                Stop(em, owner, b);
                Start(em, owner, b);
            }
            else
            {
                Stop(em, owner, b);
                Start(em, owner, a);
                Stop(em, owner, a);
                Start(em, owner, b);
            }

            var pick = world.CreateSystem<TlPickRequestSystem>();
            var requests = world.CreateSystem<TimelineRequestSystem>();
            var advance = world.CreateSystem<TimelineAdvanceSystem>();
            pick.Update(world.Unmanaged);
            em.CompleteAllTrackedJobs();
            var pending = em.GetBuffer<TimelineRequest>(actor, true);
            Assert.That(pending.Length, Is.EqualTo(3));
            Assert.That(pending[0].Op, Is.EqualTo(global::Tl.RequestOp.Start));
            Assert.That(pending[0].InstanceKey, Is.EqualTo(keepOne ? 2u : 1u));
            Assert.That(pending[1].Op, Is.EqualTo(global::Tl.RequestOp.StopInstance));
            Assert.That(pending[1].InstanceKey, Is.EqualTo(1u));
            Assert.That(pending[2].Op, Is.EqualTo(global::Tl.RequestOp.Start));
            Assert.That(pending[2].InstanceKey, Is.EqualTo(keepOne ? 3u : 2u));
            var targetRoutes = new Dictionary<uint, uint>();
            var fillerRoutes = new Dictionary<uint, uint>();
            foreach (var run in em.GetBuffer<TlPickedRun>(owner, true))
            {
                if (run.Actor == actor)
                {
                    Assert.That(run.Pick, Is.EqualTo(0));
                    Assert.That(run.Timeline, Is.EqualTo(Cue));
                    targetRoutes.Add(run.OwnerKey, run.Key);
                }
                else
                {
                    Assert.That(run.Actor, Is.EqualTo(filler));
                    Assert.That(run.Pick, Is.EqualTo(1));
                    Assert.That(run.Timeline, Is.EqualTo(fillerCue));
                    fillerRoutes.Add(run.OwnerKey, run.Key);
                }
            }
            Assert.That(targetRoutes.Count, Is.EqualTo(keepOne ? 2 : 1));
            if (keepOne) Assert.That(targetRoutes[a], Is.EqualTo(2u));
            else Assert.That(targetRoutes.ContainsKey(a), Is.False);
            Assert.That(targetRoutes[b], Is.EqualTo(keepOne ? 3u : 2u));
            Assert.That(fillerRoutes.Count, Is.EqualTo(fillerKeys.Count));
            foreach (var pair in fillerKeys) Assert.That(fillerRoutes[pair.Key], Is.EqualTo(pair.Value));
            Apply(world, pick, requests, advance, false);
            var expected = keepOne ? new uint[] { 2, 3 } : new uint[] { 2 };
            CollectionAssert.AreEquivalent(expected, Live(em, actor));
            if (keepOne)
            {
                Stop(em, owner, a);
                Apply(world, pick, requests, advance, true);
                CollectionAssert.AreEquivalent(new uint[] { 3 }, Live(em, actor));
            }
            Stop(em, owner, b);
            Apply(world, pick, requests, advance, true);
            Assert.That(Live(em, actor), Is.Empty);
            var fillerAfter = new Dictionary<uint, uint>();
            foreach (var run in em.GetBuffer<TlPickedRun>(owner, true))
            {
                Assert.That(run.Actor, Is.EqualTo(filler));
                Assert.That(run.Pick, Is.EqualTo(1));
                Assert.That(run.Timeline, Is.EqualTo(fillerCue));
                fillerAfter.Add(run.OwnerKey, run.Key);
            }
            Assert.That(fillerAfter.Count, Is.EqualTo(fillerKeys.Count));
            foreach (var pair in fillerKeys) Assert.That(fillerAfter[pair.Key], Is.EqualTo(pair.Value));
            var fillerLive = new HashSet<uint>();
            var slots = em.GetBuffer<Playback>(filler, true);
            foreach (var side in em.GetBuffer<PlaybackSideState>(filler, true))
                if (side.Slot < slots.Length && slots[side.Slot].Timeline == fillerCue &&
                    (slots[side.Slot].Flags & global::Tl.PlaybackFlags.Stopping) == 0)
                    Assert.That(fillerLive.Add(side.InstanceKey), Is.True);
            CollectionAssert.AreEquivalent(fillerKeys.Values, fillerLive);
        }


        [TestCase(false)]
        [TestCase(true)]
        public void EmptyOrRetainedRoutePrefillKeepsQueuedCancellationAndWindowWrapExact(bool retained)
        {
            const int n = 32;
            global::Tl.LibraryTimeline* timelines = stackalloc global::Tl.LibraryTimeline[1];
            using var world = new World("ZeroRoutePrefill");
            var em = world.EntityManager; SetupLibrary(em, timelines);
            var actor = Actor(em);
            var owner = Owner(em, actor);
            var retainedOwner = Owner(em, actor);
            var otherActors = new Entity[n - 1];
            var otherOwners = new Entity[n - 1];
            for (var i = 0; i < otherActors.Length; i++)
            {
                otherActors[i] = Actor(em);
                otherOwners[i] = Owner(em, otherActors[i]);
            }
            var pick = world.CreateSystem<TlPickRequestSystem>();
            var requests = world.CreateSystem<TimelineRequestSystem>();
            var advance = world.CreateSystem<TimelineAdvanceSystem>();

            Start(em, actor, uint.MaxValue);
            Apply(world, pick, requests, advance, false);
            if (retained)
            {
                Start(em, retainedOwner, OwnerKey(retainedOwner, 65));
                Apply(world, pick, requests, advance, true);
                CollectionAssert.AreEquivalent(new uint[] { 65 }, Mapped(em, retainedOwner));
                Stop(em, actor, 65);
                Apply(world, pick, requests, advance, false);
                foreach (var side in em.GetBuffer<PlaybackSideState>(actor, true))
                    Assert.That(side.InstanceKey, Is.Not.EqualTo(65u));
            }
            else Assert.That(Mapped(em, retainedOwner), Is.Empty);
            CollectionAssert.AreEquivalent(new uint[] { uint.MaxValue }, Live(em, actor));
            Assert.That(Mapped(em, owner), Is.Empty);
            foreach (var row in otherOwners) Assert.That(Mapped(em, row), Is.Empty);

            for (uint key = 1; key <= 64; key++) Start(em, actor, key);
            var a = OwnerKey(owner, uint.MaxValue);
            var b = OwnerKey(owner, 1);
            Assert.That(a, Is.Not.EqualTo(b));
            Start(em, owner, a);
            Stop(em, owner, a);
            Stop(em, owner, a);
            Start(em, owner, b);
            Start(em, owner, b);
            for (var i = 0; i < otherOwners.Length; i++)
                Start(em, otherOwners[i], OwnerKey(otherOwners[i], 7));

            pick.Update(world.Unmanaged);
            em.CompleteAllTrackedJobs();
            var first = retained ? 66u : 65u;
            var second = first + 1;
            var last = second + 1;
            var pending = em.GetBuffer<TimelineRequest>(actor, true);
            Assert.That(pending.Length, Is.EqualTo(69));
            for (var i = 0; i < 64; i++)
            {
                Assert.That(pending[i].Op, Is.EqualTo(global::Tl.RequestOp.Start));
                Assert.That(pending[i].InstanceKey, Is.EqualTo((uint)i + 1));
            }
            Assert.That(pending[64].Op, Is.EqualTo(global::Tl.RequestOp.Start));
            Assert.That(pending[64].InstanceKey, Is.EqualTo(first));
            Assert.That(pending[65].Op, Is.EqualTo(global::Tl.RequestOp.StopInstance));
            Assert.That(pending[65].InstanceKey, Is.EqualTo(first));
            Assert.That(pending[66].Op, Is.EqualTo(global::Tl.RequestOp.Start));
            Assert.That(pending[66].InstanceKey, Is.EqualTo(second));
            Assert.That(pending[67].Op, Is.EqualTo(global::Tl.RequestOp.StopInstance));
            Assert.That(pending[67].InstanceKey, Is.EqualTo(second));
            Assert.That(pending[68].Op, Is.EqualTo(global::Tl.RequestOp.Start));
            Assert.That(pending[68].InstanceKey, Is.EqualTo(last));
            CollectionAssert.AreEquivalent(new uint[] { last }, Mapped(em, owner));
            if (retained) CollectionAssert.AreEquivalent(new uint[] { 65 }, Mapped(em, retainedOwner));
            else Assert.That(Mapped(em, retainedOwner), Is.Empty);

            Apply(world, pick, requests, advance, false);
            var direct = new HashSet<uint> { uint.MaxValue };
            for (uint key = 1; key <= 64; key++) direct.Add(key);
            var expected = new HashSet<uint>(direct) { last };
            CollectionAssert.AreEquivalent(expected, Live(em, actor));
            Stop(em, owner, b);
            if (retained) Stop(em, retainedOwner, OwnerKey(retainedOwner, 65));
            Apply(world, pick, requests, advance, true);
            Assert.That(Mapped(em, owner), Is.Empty);
            Assert.That(Mapped(em, retainedOwner), Is.Empty);
            CollectionAssert.AreEquivalent(direct, Live(em, actor));
            for (var i = 0; i < otherOwners.Length; i++)
            {
                CollectionAssert.AreEquivalent(new uint[] { 7 }, Mapped(em, otherOwners[i]));
                CollectionAssert.AreEquivalent(new uint[] { 7 }, Live(em, otherActors[i]));
            }
        }

        [Test]
        public void LateConsiderZeroAfterOrderedCancellationsKeepsPendingWitnesses()
        {
            const int n = 32;
            global::Tl.LibraryTimeline* timelines = stackalloc global::Tl.LibraryTimeline[1];
            using var world = new World("LateZeroRoutePrefill");
            var em = world.EntityManager; SetupLibrary(em, timelines);
            var actor = Actor(em);
            var owner = Owner(em, actor);
            for (var i = 1; i < n; i++)
                em.CreateEntity(typeof(TlPickedActor), typeof(TlPickedRun));

            var key = OwnerKey(owner, 1);
            for (var i = 0; i < 7; i++)
            {
                Start(em, owner, key);
                Stop(em, owner, key);
            }
            Start(em, owner, key);
            Start(em, owner, key);

            var pick = world.CreateSystem<TlPickRequestSystem>();
            var requests = world.CreateSystem<TimelineRequestSystem>();
            var advance = world.CreateSystem<TimelineAdvanceSystem>();
            pick.Update(world.Unmanaged);
            em.CompleteAllTrackedJobs();
            var pending = em.GetBuffer<TimelineRequest>(actor, true);
            Assert.That(pending.Length, Is.EqualTo(17));
            for (var i = 0; i < 8; i++)
            {
                Assert.That(pending[2 * i].Op, Is.EqualTo(global::Tl.RequestOp.Start));
                Assert.That(pending[2 * i].InstanceKey, Is.EqualTo((uint)i + 1));
                Assert.That(pending[2 * i + 1].Op, Is.EqualTo(global::Tl.RequestOp.StopInstance));
                Assert.That(pending[2 * i + 1].InstanceKey, Is.EqualTo((uint)i + 1));
            }
            Assert.That(pending[16].Op, Is.EqualTo(global::Tl.RequestOp.Start));
            Assert.That(pending[16].InstanceKey, Is.EqualTo(9u));
            CollectionAssert.AreEquivalent(new uint[] { 9 }, Mapped(em, owner));
            Apply(world, pick, requests, advance, false);
            CollectionAssert.AreEquivalent(new uint[] { 9 }, Live(em, actor));
            Stop(em, owner, key);
            Apply(world, pick, requests, advance, true);
            Assert.That(Mapped(em, owner), Is.Empty);
            Assert.That(Live(em, actor), Is.Empty);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DenseOrderedStartsAndStopsPreserveEveryExactActorKey(bool keepFirst)
        {
            const int n = 32;
            global::Tl.LibraryTimeline* timelines = stackalloc global::Tl.LibraryTimeline[1];
            using var world = new World("CountReuseOrderedDense");
            var em = world.EntityManager; SetupLibrary(em, timelines);
            var actors = new Entity[n]; var owners = new Entity[n];
            for (var i = 0; i < n; i++)
            {
                actors[i] = Actor(em); owners[i] = Owner(em, actors[i]);
                Start(em, owners[i], OwnerKey(owners[i], 7));
            }
            var pick = world.CreateSystem<TlPickRequestSystem>();
            var requests = world.CreateSystem<TimelineRequestSystem>();
            var advance = world.CreateSystem<TimelineAdvanceSystem>();
            Apply(world, pick, requests, advance, true);
            for (var i = 0; i < n; i++)
                CollectionAssert.AreEquivalent(new uint[] { 7 }, Live(em, actors[i]));

            Start(em, owners[0], OwnerKey(owners[0], 8));
            if (!keepFirst)
            {
                Stop(em, owners[0], OwnerKey(owners[0], 7));
                Stop(em, owners[0], OwnerKey(owners[0], 8));
            }
            Start(em, owners[0], OwnerKey(owners[0], 9));
            for (var i = 1; i < n; i++)
            {
                Stop(em, owners[i], OwnerKey(owners[i], 7));
                Start(em, owners[i], OwnerKey(owners[i], 10));
            }
            Apply(world, pick, requests, advance, true);
            var first = keepFirst ? new uint[] { 7, 8, 9 } : new uint[] { 9 };
            CollectionAssert.AreEquivalent(first, Mapped(em, owners[0]));
            CollectionAssert.AreEquivalent(first, Live(em, actors[0]));
            foreach (var raw in first) Stop(em, owners[0], OwnerKey(owners[0], raw));
            for (var i = 1; i < n; i++)
            {
                CollectionAssert.AreEquivalent(new uint[] { 10 }, Mapped(em, owners[i]));
                CollectionAssert.AreEquivalent(new uint[] { 10 }, Live(em, actors[i]));
                Stop(em, owners[i], OwnerKey(owners[i], 10));
            }
            Apply(world, pick, requests, advance, true);
            for (var i = 0; i < n; i++)
            {
                Assert.That(Mapped(em, owners[i]), Is.Empty);
                Assert.That(Live(em, actors[i]), Is.Empty);
            }
        }

        [Test]
        public void DenseRetainedFullWindowPreservesUnrelatedRouteRowsAndNewKeys()
        {
            const int n = 32;
            global::Tl.LibraryTimeline* timelines = stackalloc global::Tl.LibraryTimeline[1];
            using var world = new World("CountReuseFullStaleWindow");
            var em = world.EntityManager; SetupLibrary(em, timelines);
            var actor = Actor(em);
            var oldOwners = new Entity[n]; var newOwners = new Entity[n];
            var extras = new Entity[4]; var extraOwners = new Entity[4];
            for (var i = 0; i < n; i++)
            {
                oldOwners[i] = Owner(em, actor);
                Start(em, oldOwners[i], OwnerKey(oldOwners[i], (uint)(i * 2 + 1)));
                Start(em, oldOwners[i], OwnerKey(oldOwners[i], (uint)(i * 2 + 2)));
            }
            for (var i = 0; i < extras.Length; i++)
            {
                extras[i] = Actor(em); extraOwners[i] = Owner(em, extras[i]);
                Start(em, extraOwners[i], OwnerKey(extraOwners[i], 7));
            }
            for (var i = 0; i < n; i++) newOwners[i] = Owner(em, actor);

            var pick = world.CreateSystem<TlPickRequestSystem>();
            var requests = world.CreateSystem<TimelineRequestSystem>();
            var advance = world.CreateSystem<TimelineAdvanceSystem>();
            Apply(world, pick, requests, advance, true);
            var oldKeys = new HashSet<uint>();
            for (uint k = 1; k <= 64; k++)
            {
                oldKeys.Add(k);
                Stop(em, actor, k);
            }
            CollectionAssert.AreEquivalent(oldKeys, Live(em, actor));
            Apply(world, pick, requests, advance, false);
            Assert.That(Live(em, actor), Is.Empty);
            foreach (var side in em.GetBuffer<PlaybackSideState>(actor, true))
                Assert.That(oldKeys.Contains(side.InstanceKey), Is.False);
            for (var i = 0; i < n; i++)
            {
                CollectionAssert.AreEquivalent(new uint[] { (uint)(i * 2 + 1), (uint)(i * 2 + 2) }, Mapped(em, oldOwners[i]));
                Start(em, newOwners[i], OwnerKey(newOwners[i], 1));
            }
            Apply(world, pick, requests, advance, true);
            var expected = new HashSet<uint>();
            for (uint k = 65; k <= 96; k++) expected.Add(k);
            var allNew = new HashSet<uint>();
            foreach (var owner in newOwners)
            {
                var mapped = Mapped(em, owner);
                Assert.That(mapped.Count, Is.EqualTo(1));
                foreach (var key in mapped) Assert.That(allNew.Add(key), Is.True);
            }
            CollectionAssert.AreEquivalent(expected, allNew);
            CollectionAssert.AreEquivalent(expected, Live(em, actor));
            for (var i = 0; i < n; i++)
            {
                Stop(em, oldOwners[i], OwnerKey(oldOwners[i], (uint)(i * 2 + 1)));
                Stop(em, oldOwners[i], OwnerKey(oldOwners[i], (uint)(i * 2 + 2)));
            }
            Apply(world, pick, requests, advance, true);
            CollectionAssert.AreEquivalent(expected, Live(em, actor));
            foreach (var row in extras) CollectionAssert.AreEquivalent(new uint[] { 7 }, Live(em, row));
            foreach (var owner in newOwners) Stop(em, owner, OwnerKey(owner, 1));
            Apply(world, pick, requests, advance, true);
            Assert.That(Live(em, actor), Is.Empty);
            foreach (var row in extras) CollectionAssert.AreEquivalent(new uint[] { 7 }, Live(em, row));
        }

        [TestCase(10, true)]
        [TestCase(11, true)]
        [TestCase(10, false)]
        [TestCase(11, false)]
        public void SmallRouteCensusOrFallbackPreservesOldAndQueuedKeys(int retained, bool complete)
        {
            const int owners = 33;
            const ushort fillerCue = 2;
            global::Tl.LibraryTimeline* timelines = stackalloc global::Tl.LibraryTimeline[2];
            timelines[0] = new global::Tl.LibraryTimeline { Id = Cue, Loop = 1, Duration = 60, Channel = 0 };
            timelines[1] = new global::Tl.LibraryTimeline { Id = fillerCue, Loop = 1, Duration = 60, Channel = 0 };
            using var world = new World("SmallRouteCensus");
            var em = world.EntityManager;
            var library = em.CreateEntity();
            em.AddComponentData(library, new TimelineLibrary { View = new global::Tl.LibraryView { Version = 1, TimelineCount = 2, Timelines = timelines } });
            em.AddComponentData(library, new TimelineStep { Forward = true });
            var actor = Actor(em);
            var filler = Actor(em);
            var owner = Owner(em, actor);
            var tailOwner = Owner(em, actor);
            em.GetBuffer<TlTimelineSet>(owner).Add(new TlTimelineSet { Id = fillerCue });
            em.GetBuffer<TlPickedActor>(owner).Add(new TlPickedActor { Found = filler, Slot = 1, Set = 1 });
            for (var i = 2; i < owners; i++)
                em.GetBuffer<TimelineRequest>(Owner(em, filler), false).Clear();

            var a = OwnerKey(owner, uint.MaxValue);
            var b = OwnerKey(owner, 0);
            var legacy = em.GetBuffer<TlPickedRun>(owner);
            legacy.Add(new TlPickedRun { Actor = actor, Pick = 0, Timeline = Cue, OwnerKey = a, Key = uint.MaxValue });
            legacy.Add(new TlPickedRun { Actor = actor, Pick = 0, Timeline = Cue, OwnerKey = b, Key = uint.MaxValue });
            var oldKeys = new HashSet<uint> { a, b };
            for (var raw = 1u; raw < (uint)retained - 2; raw++)
            {
                var key = OwnerKey(owner, raw);
                Assert.That(oldKeys.Add(key), Is.True);
                legacy.Add(new TlPickedRun { Actor = actor, Pick = 0, Timeline = Cue, OwnerKey = key, Key = raw });
            }
            var tail = (uint)retained - 2;
            var tailKey = OwnerKey(tailOwner, tail);
            em.GetBuffer<TlPickedRun>(tailOwner).Add(new TlPickedRun { Actor = actor, Pick = 0, Timeline = Cue, OwnerKey = tailKey, Key = tail });
            Assert.That(em.GetBuffer<TlPickedRun>(owner, true).Length + em.GetBuffer<TlPickedRun>(tailOwner, true).Length, Is.EqualTo(retained));
            em.GetBuffer<TimelineRequest>(tailOwner, false).Clear();
            if (!complete) em.RemoveComponent<TimelineRequest>(tailOwner);
            em.RemoveComponent<TimelineRequest>(actor);
            Assert.That(em.HasBuffer<TimelineRequest>(actor), Is.False);
            Assert.That(Live(em, actor), Is.Empty);
            Assert.That(em.GetBuffer<PlaybackSideState>(actor, true).Length, Is.Zero);

            using var routed = new EntityQueryBuilder(global::Unity.Collections.Allocator.Temp).WithAll<TlPickedRun>()
                .WithOptions(EntityQueryOptions.IncludeDisabledEntities | EntityQueryOptions.IncludePrefab).Build(em);
            using var asking = em.CreateEntityQuery(ComponentType.ReadOnly<TlPickedActor>(), ComponentType.ReadOnly<TlTimelineSet>(), ComponentType.ReadOnly<TimelineRequest>());
            Assert.That(routed.CalculateEntityCountWithoutFiltering(), Is.EqualTo(owners));
            Assert.That(asking.CalculateEntityCountWithoutFiltering(), Is.EqualTo(complete ? owners : owners - 1));

            var fillerKeys = new Dictionary<uint, uint>();
            var prefix = unchecked((uint)owner.Index * 0xB492BF15u + (uint)owner.Version * 0xD37220E3u + 0x7AA2C2BDu + 0x7AA07CD3u);
            for (uint raw = 1000; raw < 1040 && fillerKeys.Count < 8; raw++)
            {
                var key = unchecked((raw - prefix) * 0x7528FDB5u);
                if (key == 0 || oldKeys.Contains(key)) continue;
                Assert.That(math.hash(new uint4((uint)owner.Index, (uint)owner.Version, 1u, key)), Is.EqualTo(raw));
                fillerKeys.Add(key, raw);
                em.GetBuffer<TimelineRequest>(owner, false).Add(TimelineRequest.Start(-1, fillerCue, 0, key));
            }
            Assert.That(fillerKeys.Count, Is.EqualTo(8));

            Stop(em, owner, a);
            Start(em, owner, a);
            Stop(em, owner, b);
            Stop(em, owner, a);
            Start(em, owner, a);
            var pick = world.CreateSystem<TlPickRequestSystem>();
            var requests = world.CreateSystem<TimelineRequestSystem>();
            var advance = world.CreateSystem<TimelineAdvanceSystem>();
            pick.Update(world.Unmanaged);
            em.CompleteAllTrackedJobs();
            var pending = em.GetBuffer<TimelineRequest>(actor, true);
            Assert.That(pending.Length, Is.EqualTo(4));
            Assert.That(pending[0].Op, Is.EqualTo(global::Tl.RequestOp.Start));
            Assert.That(pending[0].InstanceKey, Is.EqualTo((uint)retained - 1));
            Assert.That(pending[1].Op, Is.EqualTo(global::Tl.RequestOp.StopInstance));
            Assert.That(pending[1].InstanceKey, Is.EqualTo(uint.MaxValue));
            Assert.That(pending[2].Op, Is.EqualTo(global::Tl.RequestOp.StopInstance));
            Assert.That(pending[2].InstanceKey, Is.EqualTo((uint)retained - 1));
            Assert.That(pending[3].Op, Is.EqualTo(global::Tl.RequestOp.Start));
            Assert.That(pending[3].InstanceKey, Is.EqualTo((uint)retained));
            CollectionAssert.AreEquivalent(new[] { tail }, Mapped(em, tailOwner));
            var target = new Dictionary<uint, uint>();
            var fillerAfter = new Dictionary<uint, uint>();
            foreach (var run in em.GetBuffer<TlPickedRun>(owner, true))
            {
                if (run.Actor == actor)
                {
                    Assert.That(run.Pick, Is.EqualTo(0));
                    Assert.That(run.Timeline, Is.EqualTo(Cue));
                    target.Add(run.OwnerKey, run.Key);
                }
                else
                {
                    Assert.That(run.Actor, Is.EqualTo(filler));
                    Assert.That(run.Pick, Is.EqualTo(1));
                    Assert.That(run.Timeline, Is.EqualTo(fillerCue));
                    fillerAfter.Add(run.OwnerKey, run.Key);
                }
            }
            Assert.That(target.Count, Is.EqualTo(retained - 2));
            Assert.That(target[a], Is.EqualTo((uint)retained));
            Assert.That(target.ContainsKey(b), Is.False);
            foreach (var key in oldKeys)
                if (key != a && key != b)
                    Assert.That(target[key], Is.EqualTo(math.hash(new uint4((uint)owner.Index, (uint)owner.Version, 0u, key))));
            Assert.That(fillerAfter.Count, Is.EqualTo(fillerKeys.Count));
            foreach (var pair in fillerKeys) Assert.That(fillerAfter[pair.Key], Is.EqualTo(pair.Value));

            Apply(world, pick, requests, advance, false);
            CollectionAssert.AreEquivalent(new[] { (uint)retained }, Live(em, actor));
            var fillerLive = new HashSet<uint>();
            var slots = em.GetBuffer<Playback>(filler, true);
            foreach (var side in em.GetBuffer<PlaybackSideState>(filler, true))
                if (side.Slot < slots.Length && slots[side.Slot].Timeline == fillerCue &&
                    (slots[side.Slot].Flags & global::Tl.PlaybackFlags.Stopping) == 0)
                    Assert.That(fillerLive.Add(side.InstanceKey), Is.True);
            CollectionAssert.AreEquivalent(fillerKeys.Values, fillerLive);

            if (!complete) em.AddBuffer<TimelineRequest>(tailOwner);
            Stop(em, tailOwner, tailKey);
            foreach (var key in oldKeys)
                if (key != a && key != b) Stop(em, owner, key);
            Apply(world, pick, requests, advance, true);
            CollectionAssert.AreEquivalent(new[] { (uint)retained }, Live(em, actor));
            Assert.That(Mapped(em, tailOwner), Is.Empty);
            Stop(em, owner, a);
            foreach (var key in fillerKeys.Keys) Stop(em, owner, key);
            Apply(world, pick, requests, advance, true);
            Assert.That(Live(em, actor), Is.Empty);
            Assert.That(Mapped(em, owner), Is.Empty);
        }

#if TL_STANDIN
        static uint IncomingCensusRouteHash(Entity actor, uint key)
        {
            unchecked
            {
                var h = (uint)actor.Index * 0x9E3779B9u ^ (uint)actor.Version * 0x85EBCA6Bu ^ key;
                h ^= h >> 16; h *= 0x7FEB352Du; h ^= h >> 15; h *= 0x846CA68Bu; h ^= h >> 16;
                return h;
            }
        }

        static List<uint> IncomingCensusRawKeys(Entity actor, Entity[] oldOwners, Entity[] newOwners, int count, bool collideHashes)
        {
            var forbidden = new HashSet<uint>();
            foreach (var owner in oldOwners)
                forbidden.Add(math.hash(new uint4((uint)owner.Index, (uint)owner.Version, 0u, 0u)));
            foreach (var owner in newOwners)
                forbidden.Add(math.hash(new uint4((uint)owner.Index, (uint)owner.Version, 0u, 0u)));
            var keys = new List<uint>(count);
            for (uint raw = 1; raw < 1000000u && keys.Count < count; raw++)
            {
                if (forbidden.Contains(raw)) continue;
                if (collideHashes ? (IncomingCensusRouteHash(actor, raw) & 63u) != 0 : (raw & 1u) == 0) continue;
                keys.Add(raw);
            }
            Assert.That(keys.Count, Is.EqualTo(count));
            Assert.That(new HashSet<uint>(keys).Count, Is.EqualTo(count));
            return keys;
        }

        static void IncomingCensusCheckOld(EntityManager em, Entity actor, Entity[] owners, Dictionary<Entity, Dictionary<uint, uint>> expected)
        {
            foreach (var owner in owners)
            {
                var runs = em.GetBuffer<TlPickedRun>(owner, true);
                var keys = expected[owner];
                Assert.That(runs.Length, Is.EqualTo(keys.Count));
                var seen = new HashSet<uint>();
                foreach (var run in runs)
                {
                    Assert.That(run.Actor, Is.EqualTo(actor));
                    Assert.That(run.Pick, Is.EqualTo(0));
                    Assert.That(run.Timeline, Is.EqualTo(Cue));
                    Assert.That(seen.Add(run.OwnerKey), Is.True);
                    Assert.That(keys.TryGetValue(run.OwnerKey, out var expectedRaw), Is.True);
                    Assert.That(run.Key, Is.EqualTo(expectedRaw));
                }
            }
        }

        [TestCase(991, true, false)]
        [TestCase(991, true, true)]
        [TestCase(16350, false, true)]
        [TestCase(16351, false, true)]
        [TestCase(16369, false, true)]
        public void IncomingPreferredCensusPreservesEveryStaleAndNewOwnerAtHashAndCapEdges(int retained, bool collideHashes, bool forceFullFallback)
        {
            const int starts = 33, mostRuns = 64;
            global::Tl.LibraryTimeline* timelines = stackalloc global::Tl.LibraryTimeline[1];
            using var world = new World("IncomingPreferredCensusEdges");
            var em = world.EntityManager;
            SetupLibrary(em, timelines);
            var actor = Actor(em);
            var oldOwners = new Entity[(retained + mostRuns - 1) / mostRuns];
            var newOwners = new Entity[starts];
            for (var i = 0; i < oldOwners.Length; i++) oldOwners[i] = Owner(em, actor);
            for (var i = 0; i < starts; i++) newOwners[i] = Owner(em, actor);
            var rawKeys = IncomingCensusRawKeys(actor, oldOwners, newOwners, retained + starts, collideHashes);
            var allRaw = new HashSet<uint>(rawKeys);
            var byOwner = new Dictionary<Entity, Dictionary<uint, uint>>();
            var byRaw = new Dictionary<uint, (Entity Owner, uint OwnerKey)>();
            foreach (var owner in oldOwners) byOwner.Add(owner, new Dictionary<uint, uint>());
            for (var i = 0; i < retained; i++)
            {
                var owner = oldOwners[i / mostRuns];
                var raw = rawKeys[starts + i];
                var ownerKey = OwnerKey(owner, raw);
                byOwner[owner].Add(ownerKey, raw);
                byRaw.Add(raw, (owner, ownerKey));
                em.GetBuffer<TlPickedRun>(owner).Add(new TlPickedRun
                {
                    Actor = actor, Pick = 0, Timeline = Cue, OwnerKey = ownerKey, Key = raw
                });
            }
            foreach (var owner in oldOwners) em.RemoveComponent<TimelineRequest>(owner);
            Assert.That(byRaw.Count, Is.EqualTo(retained));
            IncomingCensusCheckOld(em, actor, oldOwners, byOwner);
            Assert.That(Live(em, actor), Is.Empty);
            Assert.That(em.GetBuffer<PlaybackSideState>(actor, true).Length, Is.Zero);
            Assert.That(em.GetBuffer<TimelineRequest>(actor, true).Length, Is.Zero);

            var pick = world.CreateSystem<TlPickRequestSystem>();
            var requests = world.CreateSystem<TimelineRequestSystem>();
            var advance = world.CreateSystem<TimelineAdvanceSystem>();
            Entity[] order;
            using (var asking = new EntityQueryBuilder(global::Unity.Collections.Allocator.Temp)
                .WithAll<TlPickedActor, TlTimelineSet, TimelineRequest>().Build(em))
            using (var capture = asking.ToEntityArray(global::Unity.Collections.Allocator.Temp))
                order = capture.ToArray();
            Assert.That(order.Length, Is.EqualTo(starts));
            CollectionAssert.AreEquivalent(newOwners, order);
            var preferred = new uint[starts];
            preferred[0] = rawKeys[starts - 1];
            for (var i = 1; i < starts; i++) preferred[i] = rawKeys[i - 1];
            var collided = new List<uint>(2);
            if (forceFullFallback)
            {
                for (var i = rawKeys.Count - 1; i >= starts && collided.Count < 2; i--)
                {
                    var raw = rawKeys[i];
                    if (!allRaw.Contains(raw + 1u)) collided.Add(raw);
                }
                Assert.That(collided.Count, Is.EqualTo(2));
                preferred[starts - 2] = collided[0];
                preferred[starts - 1] = collided[1];
            }
            Assert.That(new HashSet<uint>(preferred).Count, Is.EqualTo(starts));
            var expected = new uint[starts];
            var ownerKeys = new uint[starts];
            for (var i = 0; i < starts; i++)
            {
                expected[i] = byRaw.ContainsKey(preferred[i]) ? preferred[i] + 1u : preferred[i];
                Assert.That(byRaw.ContainsKey(expected[i]), Is.False);
                ownerKeys[i] = OwnerKey(order[i], preferred[i]);
                Start(em, order[i], ownerKeys[i]);
                Assert.That(em.GetBuffer<TimelineRequest>(order[i], true).Length, Is.EqualTo(1));
                Assert.That(em.GetBuffer<TlPickedActor>(order[i], true).Length, Is.EqualTo(1));
            }
            Assert.That(new HashSet<uint>(expected).Count, Is.EqualTo(starts));
            pick.Update(world.Unmanaged);
            em.CompleteAllTrackedJobs();
            var pending = em.GetBuffer<TimelineRequest>(actor, true);
            Assert.That(pending.Length, Is.EqualTo(starts));
            for (var i = 0; i < starts; i++)
            {
                Assert.That(pending[i].Op, Is.EqualTo(global::Tl.RequestOp.Start));
                Assert.That(pending[i].InstanceKey, Is.EqualTo(expected[i]));
                var runs = em.GetBuffer<TlPickedRun>(order[i], true);
                Assert.That(runs.Length, Is.EqualTo(1));
                Assert.That(runs[0].Actor, Is.EqualTo(actor));
                Assert.That(runs[0].Pick, Is.EqualTo(0));
                Assert.That(runs[0].Timeline, Is.EqualTo(Cue));
                Assert.That(runs[0].OwnerKey, Is.EqualTo(ownerKeys[i]));
                Assert.That(runs[0].Key, Is.EqualTo(expected[i]));
            }
            IncomingCensusCheckOld(em, actor, oldOwners, byOwner);
            Apply(world, pick, requests, advance, false);
            CollectionAssert.AreEquivalent(expected, Live(em, actor));

            var release = forceFullFallback ? collided : new List<uint> { rawKeys[starts] };
            var reopened = new HashSet<Entity>();
            foreach (var raw in release)
            {
                var held = byRaw[raw];
                if (reopened.Add(held.Owner)) em.AddBuffer<TimelineRequest>(held.Owner);
                Stop(em, held.Owner, held.OwnerKey);
                Assert.That(byOwner[held.Owner].Remove(held.OwnerKey), Is.True);
            }
            Apply(world, pick, requests, advance, true);
            IncomingCensusCheckOld(em, actor, oldOwners, byOwner);
            CollectionAssert.AreEquivalent(expected, Live(em, actor));
            for (var i = 0; i < starts; i++) Stop(em, order[i], ownerKeys[i]);
            Apply(world, pick, requests, advance, true);
            foreach (var owner in newOwners) Assert.That(Mapped(em, owner), Is.Empty);
            Assert.That(Live(em, actor), Is.Empty);
            IncomingCensusCheckOld(em, actor, oldOwners, byOwner);
        }
#endif

        [TestCase(1, 1)]
        [TestCase(1, 2)]
        [TestCase(2, 1)]
        [TestCase(2, 2)]
        public void SingletonSnapshotsKeepSelfForwardingAndStructuralChanges(int requestCount, int pickCount)
        {
            global::Tl.LibraryTimeline* timelines = stackalloc global::Tl.LibraryTimeline[1];
            using var world = new World("SingletonSnapshots");
            var em = world.EntityManager;
            SetupLibrary(em, timelines);
            var owner = em.CreateEntity(typeof(TimelineRequest), typeof(TlPickedActor), typeof(TlTimelineSet), typeof(TlPickedRun));
            var other = em.CreateEntity();
            em.GetBuffer<TlTimelineSet>(owner).Add(new TlTimelineSet { Id = Cue });
            em.GetBuffer<TlPickedActor>(owner).Add(new TlPickedActor { Found = owner, Slot = 0, Set = 0 });
            if (pickCount == 2)
                em.GetBuffer<TlPickedActor>(owner).Add(new TlPickedActor { Found = other, Slot = 0, Set = 0 });
            Assert.That(em.HasBuffer<Playback>(owner), Is.False);
            Assert.That(em.HasBuffer<Playback>(other), Is.False);
            var occupied = new[] { new HashSet<uint>(), new HashSet<uint>() };
            var added = new[] { new List<uint>(), new List<uint>() };
            var actors = new[] { owner, other };
            for (var i = 0; i < requestCount; i++)
            {
                var key = (uint)(11 + i);
                Assert.That(occupied[0].Add(key), Is.True);
                Start(em, owner, key);
            }
            var pick = world.CreateSystem<TlPickRequestSystem>();
            var requests = world.CreateSystem<TimelineRequestSystem>();
            var advance = world.CreateSystem<TimelineAdvanceSystem>();
            pick.Update(world.Unmanaged);
            em.CompleteAllTrackedJobs();
            var runs = em.GetBuffer<TlPickedRun>(owner, true);
            Assert.That(runs.Length, Is.EqualTo(requestCount * pickCount));
            for (var i = 0; i < requestCount; i++)
            for (var p = 0; p < pickCount; p++)
            {
                var ownerKey = (uint)(11 + i);
                var key = math.max(1u, math.hash(new uint4((uint)owner.Index, (uint)owner.Version, (uint)p, ownerKey)));
                while (!occupied[p].Add(key))
                    key = key == uint.MaxValue ? 1u : key + 1u;
                added[p].Add(key);
                var run = runs[i * pickCount + p];
                Assert.That(run.Actor, Is.EqualTo(actors[p]));
                Assert.That(run.Pick, Is.EqualTo(p));
                Assert.That(run.OwnerKey, Is.EqualTo(ownerKey));
                Assert.That(run.Key, Is.EqualTo(key));
                Assert.That(run.Timeline, Is.EqualTo(Cue));
            }
            for (var p = 0; p < pickCount; p++)
            {
                var row = actors[p];
                Assert.That(em.HasBuffer<Playback>(row), Is.True);
                Assert.That(em.HasBuffer<TimelineRequest>(row), Is.True);
                Assert.That(em.HasComponent<TimelinePlaying>(row), Is.True);
                var queued = em.GetBuffer<TimelineRequest>(row, true);
                var originals = p == 0 ? requestCount : 0;
                Assert.That(queued.Length, Is.EqualTo(originals + requestCount));
                for (var i = 0; i < queued.Length; i++)
                {
                    Assert.That(queued[i].Op, Is.EqualTo(global::Tl.RequestOp.Start));
                    Assert.That(queued[i].Timeline, Is.EqualTo(Cue));
                    Assert.That(queued[i].InstanceKey, Is.EqualTo(i < originals ? (uint)(11 + i) : added[p][i - originals]));
                }
            }
            Apply(world, pick, requests, advance, false);
            for (var p = 0; p < pickCount; p++)
                CollectionAssert.AreEquivalent(occupied[p], Live(em, actors[p]));
            if (pickCount == 1)
            {
                Assert.That(em.HasBuffer<Playback>(other), Is.False);
                Assert.That(em.HasBuffer<TimelineRequest>(other), Is.False);
            }
        }
    }
}
