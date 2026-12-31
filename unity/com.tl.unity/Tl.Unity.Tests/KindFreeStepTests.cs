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
    }
}
