using Xunit;

namespace Tl.Core.Tests;

public sealed unsafe class KindTableTests
{
    [Fact]
    public void ClearingTheBatchAllowsAPulseToBeDeferredAgain()
    {
        var table = KindTable.Create(0, 1, null, 12);
        try
        {
            table->Append(0)->Flags = KindEntryFlags.Pulse;
            table->SetProvenance(0, 0, new KindProvenance(3, -1, 2) { Batch = 4 });
            table->SetProvenance(0, 0, new KindProvenance(3, -1, 2));
            Assert.Equal(0, table->DeferredOf(0));
            Assert.False((table->At(0, 0)->Flags & KindEntryFlags.Deferred) != 0);
            Assert.Equal(3, table->Provenance(0, 0).Tick);
            Assert.Equal(-1, table->Provenance(0, 0).Direction);
            table->Defer();
            Assert.Equal(1, table->DeferredOf(0));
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

    static ushort[] Steps(KindTable* table, int row) => Enumerable.Range(0, table->LengthOf(row)).Select(i => table->At(row, i)->Step).ToArray();

    static void With(int rows, int entryBytes, Action<nint> body)
    {
        var table = KindTable.Create(0, rows, null, entryBytes);
        try { body((nint)table); }
        finally { KindTable.Free(table); }
    }

    [Fact]
    public void AnImageHoldsOnlyRowsWithEntriesAndPutsThemBack()
    {
        var a = KindTable.Create(0, 200, null, 12);
        var b = KindTable.Create(0, 200, null, 12);
        using var image = new PlaybackImage();
        try
        {
            Add(a, 0, 1, 40, KindEntryFlags.Pulse);
            a->SetProvenance(0, 0, new KindProvenance(137, -1, 4) { Batch = 9 });
            *(uint*)((byte*)a->At(0, 0) + 8) = 654321;
            Add(a, 199, 2, 41, KindEntryFlags.Pulse);
            a->SetProvenance(199, 0, new KindProvenance(256, 1, 6));
            a->SetEnabled(1, false);
            Add(b, 1, 3, 99);
            image.Begin(true);
            image.Of<byte>(29);
            a->Image(image);
            image.End();
            Assert.Equal(1 + 4 * 8 + 2 * (4 + 8 + 2 + 2 + a->Stride) + 4, image.Length);

            image.Begin(false, true);
            image.Of<byte>(0);
            b->Image(image);
            image.End();
            Assert.Equal([(ushort)99], Steps(b, 1));
            image.Begin(false);
            Assert.Equal((byte)29, image.Of<byte>(0));
            b->Image(image);
            image.End();
            Assert.Equal(0, b->LengthOf(1));
            Assert.Equal(1, b->Disabled);
            Assert.Equal((1, 0), (b->DeferredOf(0), b->DeferredOf(199)));
            Assert.Equal((1, 40, 654321u), (b->At(0, 0)->Timeline, b->At(0, 0)->Step, *(uint*)((byte*)b->At(0, 0) + 8)));
            var deferred = b->Provenance(0, 0);
            Assert.Equal(((ushort)137, (sbyte)-1, (byte)4, 9), (deferred.Tick, deferred.Direction, deferred.Substep, deferred.Batch));
            Assert.Equal(((ushort)256, (sbyte)1, (byte)6, 0), (b->Provenance(199, 0).Tick, b->Provenance(199, 0).Direction, b->Provenance(199, 0).Substep, b->Provenance(199, 0).Batch));
        }
        finally { KindTable.Free(a); KindTable.Free(b); }
    }

    [Fact]
    public void OrderedRowGrowthReachesUshortMaxWithoutLosingEntries() => With(1, sizeof(KindEntry), p =>
    {
        var table = (KindTable*)p;
        for (var i = 0; i < 32_769; i++) Add(table, 0, 1, (ushort)i);
        Assert.Equal(32_769, table->LengthOf(0));
        Assert.Equal(Enumerable.Range(0, 32_769).Select(i => (ushort)i), Steps(table, 0));
        for (var i = 32_769; i < ushort.MaxValue; i++) Add(table, 0, 1, (ushort)i);
        Assert.Equal(ushort.MaxValue, table->LengthOf(0));
        table->SetProvenance(0, ushort.MaxValue - 1, new KindProvenance(42, -1, 15));
        Assert.Throws<InvalidOperationException>(() => table->Append(0));
        Assert.Equal((ushort)42, table->Provenance(0, ushort.MaxValue - 1).Tick);
        Assert.Equal(ushort.MaxValue, table->LengthOf(0));
        Assert.Equal(Enumerable.Range(0, ushort.MaxValue).Select(i => (ushort)i), Steps(table, 0));
    });

    [Fact]
    public void RowsStartEmptyEnabledAndInactive() => With(3, sizeof(KindEntry), p =>
    {
        var table = (KindTable*)p;
        Assert.Equal(3, table->Rows);
        for (var r = 0; r < 3; r++)
        {
            Assert.False(table->IsActive(r));
            Assert.Equal(0, table->LengthOf(r));
        }
        Assert.Equal(0b111ul, table->Enabled[0]);
    });

    [Fact]
    public void ATableWhereNothingFiredKeepsNothingPerRow() => With(6400, 40, p =>
    {
        var table = (KindTable*)p;
        Assert.Equal(3200, table->Stats().Bytes);
        TrimAll(table);
        table->Clear(5);
        table->Purge(5, 0, 0);
        Assert.Equal((0, 0), (table->LengthOf(5), table->DeferredOf(5)));
        Assert.Equal(0, table->Read(5, out _, out var deferred) + deferred);
        Assert.Equal(3200, table->Stats().Bytes);
    });

    [Fact]
    public void ABlockTakesThePageThatAnotherOneEmptied() => With(256, 40, p =>
    {
        var table = (KindTable*)p;
        for (var row = 0; row < 64; row++) Add(table, row, 1, (ushort)row);
        var bytes = table->Stats().Bytes;
        for (var step = 1; step < 40; step++)
        {
            for (var row = 0; row < 256; row++) table->Clear(row);
            TrimAll(table);
            var first = 64 * (step & 3);
            for (var row = first; row < first + 64; row++) Add(table, row, 1, (ushort)(step + row));
            Assert.Equal(bytes, table->Stats().Bytes);
            for (var row = first; row < first + 64; row++) Assert.Equal([(ushort)(step + row)], Steps(table, row));
        }
    });

    [Fact]
    public void APageFromABurstIsNotKeptForAFewEntries() => With(64, 40, p =>
    {
        var table = (KindTable*)p;
        for (var row = 0; row < 64; row++) for (var n = 0; n < 7; n++) Add(table, row, 1, (ushort)row);
        Assert.True(table->Stats().Bytes > 64 * 7 * 48);
        for (var row = 0; row < 64; row++) table->Clear(row);
        TrimAll(table);
        for (var step = 0; step < 3; step++)
        {
            Add(table, 9, 1, 4);
            table->Clear(9);
            TrimAll(table);
        }
        Assert.InRange(table->Stats().Bytes, 0, 1000);
    });

    int _step;

    void TrimAll(KindTable* table)
    {
        for (var n = 0; n < KindTable.Visits; n++) table->Trim(_step++);
    }

    [Fact]
    public void APageThatEmptiedIsFilledFromItsStartAndGoesWhenNothingUsesIt() => With(64, 40, p =>
    {
        var table = (KindTable*)p;
        for (var row = 0; row < 64; row++) Add(table, row, 1, (ushort)row);
        var bytes = table->Stats().Bytes;
        Assert.InRange(bytes, 64 * 48, 4 * 64 * 48);
        for (var step = 0; step < 1000; step++)
        {
            for (var row = 0; row < 64; row++) table->Clear(row);
            for (var row = 63; row >= 0; row--) Add(table, row, 1, (ushort)(step + row));
        }
        Assert.Equal(bytes, table->Stats().Bytes);
        for (var row = 0; row < 64; row++) Assert.Equal([(ushort)(999 + row)], Steps(table, row));
        TrimAll(table);
        Assert.Equal(bytes, table->Stats().Bytes);
        for (var row = 0; row < 64; row++) table->Clear(row);
        TrimAll(table);
        Assert.Equal(bytes, table->Stats().Bytes);
        for (var row = 0; row < 64; row++) Add(table, row, 1, 4);
        Assert.Equal(bytes, table->Stats().Bytes);
        for (var row = 0; row < 64; row++) table->Clear(row);
        for (var round = 0; round <= 2 * KindTable.Rounds; round++) TrimAll(table);
        Assert.Equal(32, table->Stats().Bytes);
        Add(table, 9, 1, 5);
        Assert.Equal([(ushort)5], Steps(table, 9));
    });

    [Fact]
    public void ARowThatNeverEmptiesDoesNotLetItsPageGrow() => With(64, 12, p =>
    {
        var table = (KindTable*)p;
        Add(table, 0, 1, 7);
        for (var step = 0; step < 20_000; step++)
        {
            var row = 1 + step % 63;
            for (ushort i = 0; i < 5; i++) Add(table, row, 1, i);
            table->Clear(row);
        }
        Assert.InRange(table->Stats().Bytes, 0, 4096);
        Assert.Equal([(ushort)7], Steps(table, 0));
    });

    [Fact]
    public void ABurstInOneRowLeavesTheOthersAlone() => With(2, sizeof(KindEntry), p =>
    {
        var table = (KindTable*)p;
        for (ushort i = 0; i < 40; i++)
        {
            if (i % 8 == 0) Add(table, 1, 1, i);
            Add(table, 0, 1, i);
        }
        Assert.Equal(40, table->Stats().MaxLength);
        table->Clear(0);
        for (ushort i = 0; i < 40; i++) Add(table, 0, 2, i);
        Assert.Equal(Enumerable.Range(0, 40).Select(i => (ushort)i), Steps(table, 0));
        Assert.Equal(2, table->At(0, 39)->Timeline);
        Assert.Equal([(ushort)0, 8, 16, 24, 32], Steps(table, 1));
    });

    [Theory]
    [InlineData(1, 8)]
    [InlineData(2, 12)]
    [InlineData(3, 52)]
    public void RandomEditsMatchAListForEveryRow(int seed, int entryBytes) => With(150, entryBytes, p =>
    {
        var table = (KindTable*)p;
        var random = new Random(seed);
        var rows = Enumerable.Range(0, table->Rows).Select(static _ => new List<(ushort Step, byte Slot, KindProvenance From)>()).ToArray();
        List<(ushort, byte, KindProvenance)>[]? saved = null;
        using var image = new PlaybackImage();
        ushort next = 0;
        for (var n = 0; n < 60_000; n++)
        {
            var row = random.Next(3) == 0 ? random.Next(table->Rows) : random.Next(8) * 19;
            var list = rows[row];
            switch (random.Next(n / 2000 % 2 == 0 ? 14 : 9))
            {
                case 0:
                    table->Clear(row);
                    list.Clear();
                    break;
                case 1:
                    var slot = (byte)random.Next(3);
                    table->Purge(row, slot, 0);
                    list.RemoveAll(entry => entry.Slot == slot);
                    break;
                case 2:
                    var kept = random.Next(list.Count + 1);
                    if (list.Count == 0) break;
                    table->Keep(row, kept);
                    list.RemoveRange(kept, list.Count - kept);
                    break;
                case 3:
                    if (list.Count < 2) break;
                    int from = random.Next(list.Count), to = random.Next(list.Count);
                    if (((table->At(row, from)->Flags ^ table->At(row, to)->Flags) & KindEntryFlags.Deferred) != 0) break;
                    table->CopyEntry(row, from, to);
                    list[to] = list[from];
                    break;
                case 4:
                    if (list.Count == 0) break;
                    var at = random.Next(list.Count);
                    var value = new KindProvenance((ushort)random.Next(999), 1, (byte)random.Next(9)) { Batch = random.Next(3) };
                    table->SetProvenance(row, at, value);
                    list[at] = list[at] with { From = value };
                    break;
                case 5:
                    TrimAll(table);
                    break;
                case 6 when random.Next(40) == 0:
                    image.Begin(true);
                    table->Image(image);
                    image.End();
                    saved = Array.ConvertAll(rows, static list => list.ToList());
                    break;
                case 7 when saved != null && random.Next(40) == 0:
                    foreach (var reserving in new[] { true, false })
                    {
                        image.Begin(false, reserving);
                        table->Image(image);
                        image.End();
                    }
                    rows = Array.ConvertAll(saved, static list => list.ToList());
                    break;
                default:
                    var entry = table->Append(row);
                    var owner = (byte)random.Next(3);
                    *entry = new KindEntry { Timeline = 1, Step = ++next, Slot = owner };
                    for (var b = sizeof(KindEntry); b < entryBytes; b++) ((byte*)entry)[b] = (byte)(next + b);
                    list.Add((next, owner, default));
                    break;
            }
            if (n % 500 != 0) continue;
            for (var r = 0; r < rows.Length; r++)
            {
                Assert.Equal(rows[r].Count, table->LengthOf(r));
                Assert.Equal(rows[r].Count != 0, table->IsActive(r));
                Assert.Equal(rows[r].Count(static e => e.From.Batch != 0), table->DeferredOf(r));
                for (var i = 0; i < rows[r].Count; i++)
                {
                    var (step, slot, source) = rows[r][i];
                    var entry = table->At(r, i);
                    Assert.Equal((step, slot, source), (entry->Step, entry->Slot, table->Provenance(r, i)));
                    for (var b = sizeof(KindEntry); b < entryBytes; b++) Assert.Equal((byte)(step + b), ((byte*)entry)[b]);
                }
            }
        }
    });

    [Fact]
    public void ClearEmptiesARowAndDropsItsActiveBit() => With(2, sizeof(KindEntry), p =>
    {
        var table = (KindTable*)p;
        Add(table, 0, 1, 1, KindEntryFlags.Pulse);
        Add(table, 0, 1, 2, KindEntryFlags.Pulse);
        Add(table, 1, 1, 3, KindEntryFlags.Pulse);
        Assert.True(table->IsActive(0));
        table->Clear(0);
        Assert.True(table->IsActive(1));
        Assert.False(table->IsActive(0));
        Assert.Equal(0, table->LengthOf(0));
    });

    [Fact]
    public void EnabledBitsToggleIndependentlyOfActive() => With(70, 8, p =>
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
        var table = KindTable.Create(1, 1, null, valueAt + sizeof(int), grouped);
        try
        {
            Assert.Equal(8, sizeof(KindEntry));
            Assert.Equal(valueAt, table->ValueAt);
            Assert.Equal(valueAt + sizeof(int) + sizeof(KindProvenance), table->Stride);
            for (var i = 0; i < 16; i++)
            {
                var entry = table->Append(0);
                *entry = new KindEntry { Timeline = 1, Slot = (byte)i, Owner = 7, Flags = KindEntryFlags.Pulse };
                if (grouped) *(ushort*)((byte*)entry + 8) = 6;
                *(int*)((byte*)entry + valueAt) = 1024 + i;
                table->SetProvenance(0, i, new KindProvenance((ushort)(i + 30), -1, (byte)i));
            }
            Assert.Equal(0, table->DeferredOf(0));
            table->Defer();
            Assert.Equal(16, table->DeferredOf(0));
            table->Purge(0, 0, 1);
            Assert.Equal(15, table->DeferredOf(0));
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
            Assert.Equal(15, table->LengthOf(0));
            Assert.Equal(15, table->DeferredOf(0));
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
