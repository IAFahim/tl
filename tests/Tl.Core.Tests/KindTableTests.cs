using Xunit;

namespace Tl.Core.Tests;

public sealed unsafe class KindTableTests
{
    [Fact]
    public void ClearingTheBatchAllowsAPulseToBeDeferredAgain()
    {
        var table = KindTable.Create(0, [0], 4, 12);
        try
        {
            table->Append(0)->Flags = KindEntryFlags.Pulse;
            table->SetProvenance(0, 0, new KindProvenance(3, -1, 2) { Batch = 4 });
            table->SetProvenance(0, 0, new KindProvenance(3, -1, 2));
            Assert.Equal(0, table->Deferred[0]);
            Assert.False((table->At(0, 0)->Flags & KindEntryFlags.Deferred) != 0);
            Assert.Equal(3, table->Provenance(0, 0).Tick);
            Assert.Equal(-1, table->Provenance(0, 0).Direction);
            table->Defer();
            Assert.Equal(1, table->Deferred[0]);
            Assert.Equal(3, table->Provenance(0, 0).Batch);
        }
        finally { KindTable.Free(table); }
    }

    static void Add(KindTable* table, int row, ushort timeline, ushort step, KindEntryFlags flags = KindEntryFlags.Span, byte slot = 0)
    {
        var e = table->Append(row);
        e->Timeline = timeline;
        e->Step = step;
        e->Slot = slot;
        e->Flags = flags;
    }

    static ushort[] Steps(KindTable* table, int row) => Enumerable.Range(0, table->Length[row]).Select(i => table->At(row, i)->Step).ToArray();

    static void With(int[] entities, int inline, int entryBytes, Action<nint> body)
    {
        var table = KindTable.Create(0, entities, inline, entryBytes);
        try { body((nint)table); }
        finally { KindTable.Free(table); }
    }

    [Fact]
    public void ImageKeepsUnalignedRowLengthsInterleavedWithFiringAndDeferredProvenance()
    {
        var a = KindTable.Create(0, [0, 1, 2], 2, 12);
        var b = KindTable.Create(0, [0, 1, 2], 2, 12);
        using var image = new PlaybackImage();
        try
        {
            Add(a, 0, 1, 40, KindEntryFlags.Pulse);
            a->SetProvenance(0, 0, new KindProvenance(137, -1, 4) { Batch = 9 });
            *(uint*)((byte*)a->At(0, 0) + 8) = 654321;
            Add(a, 2, 2, 41, KindEntryFlags.Pulse);
            a->SetProvenance(2, 0, new KindProvenance(256, 1, 6));
            a->SetEnabled(1, false);
            Add(b, 1, 3, 99);
            image.Begin(true);
            image.Of<byte>(29);
            a->Image(image);
            image.End();
            Assert.Equal(1 + 16 + 6 + 6 + 2 * 16 + 4 + 8, image.Length);

            image.Begin(false);
            Assert.Equal((byte)29, image.Of<byte>(0));
            Assert.Equal(5ul, image.Of(0ul));
            Assert.Equal(5ul, image.Of(0ul));
            Assert.Equal((ushort)1, image.Of<ushort>(0));
            Assert.Equal((ushort)0, image.Of<ushort>(0));
            Assert.Equal((ushort)0, image.Of<ushort>(0));
            Assert.Equal((ushort)1, image.Of<ushort>(0));
            Assert.Equal((ushort)1, image.Of<KindEntry>(default).Timeline);
            Assert.Equal(654321u, image.Of(0u));
            Assert.Equal(0u, image.Of(0u));
            Assert.Equal(1, image.Of(0));
            var deferred = image.Of<KindProvenance>(default);
            Assert.Equal(((ushort)137, (sbyte)-1, (byte)4, 9), (deferred.Tick, deferred.Direction, deferred.Substep, deferred.Batch));
            Assert.Equal((ushort)0, image.Of<ushort>(0));
            Assert.Equal((ushort)1, image.Of<ushort>(0));
            Assert.Equal((ushort)2, image.Of<KindEntry>(default).Timeline);
            Assert.Equal(0u, image.Of(0u));
            var firing = image.Of(0u);
            var firingBytes = (byte*)&firing;
            Assert.Equal((ushort)256, *(ushort*)firingBytes);
            Assert.Equal((byte)1, firingBytes[2]);
            Assert.Equal((byte)6, firingBytes[3]);
            image.End();

            image.Begin(false, true);
            image.Of<byte>(0);
            b->Image(image);
            image.End();
            image.Begin(false);
            image.Of<byte>(0);
            b->Image(image);
            image.End();
            Assert.Equal(0, b->Length[1]);
            Assert.Equal(1, b->Disabled);
            Assert.Equal(9, b->Provenance(0, 0).Batch);
            Assert.Equal((ushort)256, b->Provenance(2, 0).Tick);
        }
        finally { KindTable.Free(a); KindTable.Free(b); }
    }

    [Fact]
    public void OrderedRowGrowthReachesUshortMaxWithoutLosingEntries() => With([0], 4, sizeof(KindEntry), p =>
    {
        var table = (KindTable*)p;
        for (var i = 0; i < 32_769; i++) Add(table, 0, 1, (ushort)i);
        Assert.Equal(32_769, table->Length[0]);
        Assert.Equal(Enumerable.Range(0, 32_769).Select(i => (ushort)i), Steps(table, 0));
        for (var i = 32_769; i < ushort.MaxValue; i++) Add(table, 0, 1, (ushort)i);
        Assert.Equal(ushort.MaxValue, table->Length[0]);
        table->SetProvenance(0, ushort.MaxValue - 1, new KindProvenance(42, -1, 15));
        Assert.Throws<InvalidOperationException>(() => table->Append(0));
        Assert.Equal((ushort)42, table->Provenance(0, ushort.MaxValue - 1).Tick);
        Assert.Equal(ushort.MaxValue, table->Length[0]);
        Assert.Equal(Enumerable.Range(0, ushort.MaxValue).Select(i => (ushort)i), Steps(table, 0));
    });

    [Fact]
    public void RowsStartEmptyEnabledAndInactive() => With([3, 5, 9], 2, sizeof(KindEntry), p =>
    {
        var table = (KindTable*)p;
        Assert.Equal(3, table->Rows);
        for (var r = 0; r < 3; r++)
        {
            Assert.False(table->IsActive(r));
            Assert.Equal(0, table->Length[r]);
        }
        Assert.Equal(0b111ul, table->Enabled[0]);
    });

    [Theory]
    [InlineData(2, 8)]
    [InlineData(5, 12)]
    public void StorageBytesPerRowIncludesTheInlineFiringCells(int inline, int stride) => With([3, 5], inline, stride, p =>
    {
        var table = (KindTable*)p;
        var actualInlineBytes = table->Data(1) - table->Data(0);
        Assert.Equal(inline * (stride + sizeof(uint)), actualInlineBytes);
        Assert.Equal(6 + actualInlineBytes, table->StorageBytesPerRow);
    });

    [Fact]
    public void ClearingABurstReleasesItsHeapAndClearingASmallRowKeepsIt() => With([0, 1], 2, sizeof(KindEntry), p =>
    {
        var table = (KindTable*)p;
        for (ushort i = 0; i < 40; i++) Add(table, 0, 1, i);
        for (ushort i = 0; i < 9; i++) Add(table, 1, 1, i);
        Assert.Equal(2, table->Stats().Overflows);
        table->Clear(0);
        table->Clear(1);
        Assert.Equal(1, table->Stats().Overflows);
        Assert.True((table->Spilled[0] & 1ul) == 0);
        for (ushort i = 0; i < 40; i++) Add(table, 0, 2, i);
        Assert.Equal(Enumerable.Range(0, 40).Select(i => (ushort)i), Steps(table, 0));
        Assert.Equal(2, table->At(0, 39)->Timeline);
    });

    [Fact]
    public void AnInlineFreeTableReleasesABurstAndGrowsAgain() => With([0], 0, sizeof(KindEntry), p =>
    {
        var table = (KindTable*)p;
        for (ushort i = 0; i < 64; i++) Add(table, 0, 1, i);
        table->Clear(0);
        Assert.Equal(0, table->Stats().Overflows);
        Add(table, 0, 3, 7);
        Assert.Equal([(ushort)7], Steps(table, 0));
    });

    [Fact]
    public void AppendKeepsOrderAndSpillsToTheHeapPastInline() => With([0, 1], 2, sizeof(KindEntry), p =>
    {
        var table = (KindTable*)p;
        for (ushort i = 0; i < 9; i++) Add(table, 0, 1, i);
        Add(table, 1, 1, 100);
        Assert.Equal(Enumerable.Range(0, 9).Select(i => (ushort)i), Steps(table, 0));
        Assert.Equal([(ushort)100], Steps(table, 1));
        Assert.Equal(9, table->Stats().MaxLength);
        Assert.Equal(1, table->Stats().Overflows);
        Assert.True(table->IsActive(0));
        Assert.True((table->Spilled[0] & 1ul) != 0);
        Assert.True((table->Spilled[0] & 2ul) == 0);
    });

    [Fact]
    public void InlineZeroRowsSpillThroughTheDensePointerArray() => With([0, 1], 0, sizeof(KindEntry), p =>
    {
        var table = (KindTable*)p;
        for (ushort i = 0; i < 5; i++) Add(table, 0, 1, i);
        Add(table, 1, 1, 7);
        Assert.Equal(Enumerable.Range(0, 5).Select(i => (ushort)i), Steps(table, 0));
        Assert.Equal([(ushort)7], Steps(table, 1));
        Assert.True((table->Spilled[0] & 1ul) != 0);
        Assert.True((table->Spilled[0] & 2ul) != 0);
    });

    [Fact]
    public void ClearEmptiesARowAndDropsItsActiveBit() => With([0, 1], 2, sizeof(KindEntry), p =>
    {
        var table = (KindTable*)p;
        Add(table, 0, 1, 1, KindEntryFlags.Pulse);
        Add(table, 0, 1, 2, KindEntryFlags.Pulse);
        Add(table, 1, 1, 3, KindEntryFlags.Pulse);
        Assert.True(table->IsActive(0));
        table->Clear(0);
        Assert.True(table->IsActive(1));
        Assert.False(table->IsActive(0));
        Assert.Equal(0, table->Length[0]);
    });

    [Fact]
    public void EnabledBitsToggleIndependentlyOfActive() => With(Enumerable.Range(0, 70).ToArray(), 1, 8, p =>
    {
        var table = (KindTable*)p;
        Assert.Equal(2, table->Words);
        Assert.Equal((1ul << 6) - 1, table->Enabled[1]);
        table->SetEnabled(65, false);
        Assert.Equal((1ul << 6) - 1 & ~(1ul << 1), table->Enabled[1]);
        table->SetEnabled(65, true);
        Assert.Equal((1ul << 6) - 1, table->Enabled[1]);
    });

    [Theory]
    [InlineData(false, 8)]
    [InlineData(true, 12)]
    public void PulseProvenanceKeepsItsRouteAndPayloadAcrossGrowthPurgeAndImage(bool grouped, int valueAt)
    {
        var table = KindTable.Create(1, [0], 1, valueAt + sizeof(int), grouped);
        try
        {
            Assert.Equal(8, sizeof(KindEntry));
            Assert.Equal(valueAt, table->ValueAt);
            Assert.Equal(valueAt + sizeof(int), table->Stride);
            for (var i = 0; i < 16; i++)
            {
                var entry = table->Append(0);
                *entry = new KindEntry { Timeline = 1, Slot = (byte)i, Owner = 7, Flags = KindEntryFlags.Pulse };
                if (grouped) *(ushort*)((byte*)entry + 8) = 6;
                *(int*)((byte*)entry + valueAt) = 1024 + i;
                table->SetProvenance(0, i, new KindProvenance((ushort)(i + 30), -1, (byte)i));
            }
            Assert.Equal(0, table->Deferred[0]);
            table->Defer();
            Assert.Equal(16, table->Deferred[0]);
            table->Purge(0, 0, 1);
            Assert.Equal(15, table->Deferred[0]);
            using var image = new PlaybackImage();
            image.Begin(true);
            table->Image(image);
            image.End();
            table->Clear(0);
            table->Append(0);
            Assert.Equal(default, table->Provenance(0, 0));
            image.Begin(false);
            table->Image(image);
            image.End();
            Assert.Equal(15, table->Length[0]);
            Assert.Equal(15, table->Deferred[0]);
            for (var i = 0; i < 15; i++)
            {
                var entry = table->At(0, i);
                Assert.Equal(7, entry->Owner);
                Assert.Equal(grouped ? 6 : 1, table->KindOf(entry));
                Assert.Equal(1025 + i, *(int*)((byte*)entry + valueAt));
                var fired = table->Provenance(0, i);
                Assert.Equal(31 + i, fired.Tick);
                Assert.Equal(-1, fired.Direction);
                Assert.Equal(1 + i, fired.Substep);
            }
        }
        finally { KindTable.Free(table); }
    }

}
