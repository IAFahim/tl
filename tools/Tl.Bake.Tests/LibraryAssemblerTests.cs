using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using Tl;
using Tl.Bake;
using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Bake.Tests;

public sealed unsafe class LibraryAssemblerTests
{
    static string Golden(params string[] parts)
    {
        var dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!;
        return Path.Combine([dir, "golden", .. parts]);
    }

    static LibraryPack.LibraryKindInputs Inputs(string folder = "kinds")
        => LibraryPack.LoadKindInputs(Golden(folder), [typeof(KindFixture.Damage).Assembly.Location], false);

    [Fact]
    public void AssemblesTheGoldenKindLibraryFromPerTimelineParts()
    {
        var input = Inputs();
        var bytes = LibraryAssembler.Assemble(input.Parts, input.TickRate, input.Settings);
        Assert.Equal(File.ReadAllBytes(Golden("kinds", "game.tlib")), bytes);
    }

    [Fact]
    public void ReadsBackEveryTimelineAndEveryCapacity()
    {
        var input = Inputs();
        var bytes = LibraryAssembler.Assemble(input.Parts, input.TickRate, input.Settings, out var capacities);
        using var world = new TimelineWorld(bytes);
        var view = world.View;
        Assert.Equal(input.Parts.Count, view.TimelineCount);
        Assert.Equal(input.TickRate, BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(24)));
        for (var i = 0; i < input.Parts.Count; i++)
        {
            var row = 64 + 32 * i;
            var name = Encoding.UTF8.GetString(bytes, (int)U32(bytes, row + 8), (int)U32(bytes, row + 12));
            Assert.Equal(input.Parts[i].Name, name);
            Assert.Equal(input.Parts[i].Tlb, bytes.AsSpan((int)U32(bytes, row + 16), (int)U32(bytes, row + 20)).ToArray());
            Assert.Equal(LibraryAssembler.ChannelOf(input.Parts[i].Tlb), U32(bytes, row + 4));
        }
        var kinds = view.Kinds;
        Assert.False(kinds.IsEmpty);
        var plain = capacities.Where(c => !c.Group).ToList();
        Assert.Equal(plain.Count, kinds.KindCount);
        for (var k = 0; k < kinds.KindCount; k++)
        {
            Assert.Equal(plain[k].Name, kinds.NameOf(k));
            Assert.Equal((uint)plain[k].Capacity, kinds.Kinds[k].Capacity);
            var group = kinds.GroupOf(k);
            if (group.Length > 0)
                Assert.Equal((uint)capacities.Single(c => c.Group && c.Name == group).Capacity, kinds.Kinds[k].GroupCapacity);
        }
        for (var i = 0; i < input.Parts.Count; i++)
            Assert.Equal(KindPayload.Read(input.Parts[i].Kinds, input.Parts[i].Name)!.KindMask, kinds.Timelines[i].KindMask);
        Assert.Equal(capacities.Select(c => c.Capacity), LibraryAssembler.Capacities(input.Parts, input.Settings).Select(c => c.Capacity));
    }

    [Fact]
    public void PayloadRoundTripsItsColumnsAndCatalog()
    {
        var input = Inputs();
        var first = KindPayload.Read(input.Parts[0].Kinds, input.Parts[0].Name)!;
        var again = KindPayload.Write(first.MaxSpans, first.MaxPulses, first.Inline, first.GamePulses, first.Section);
        Assert.Equal(input.Parts[0].Kinds, again);
        foreach (var part in input.Parts)
            Assert.True(first.SameCatalog(KindPayload.Read(part.Kinds, part.Name)!));
        Assert.Null(KindPayload.Read(null, "none"));
        var bad = (byte[])input.Parts[0].Kinds!.Clone();
        bad[0] ^= 1;
        Assert.Contains("unknown format", Assert.Throws<InvalidOperationException>(() => KindPayload.Read(bad, "x")).Message);
    }

    [Fact]
    public void OnlyIndividualKindsCanReserveGamePulses()
    {
        var input = Inputs();
        var settings = input.Settings;
        settings.Kinds = new Dictionary<string, KindOverride> { ["Effects"] = new(gamePulses: 1) };
        var error = Assert.Throws<InvalidOperationException>(() => LibraryAssembler.Assemble(input.Parts, input.TickRate, settings));
        Assert.Contains("Effects", error.Message);
        Assert.Contains("gamePulses", error.Message);
    }

    [Fact]
    public void OverridesSetCapacityAndUnknownNamesFail()
    {
        var input = Inputs();
        var settings = input.Settings;
        settings.Kinds = new Dictionary<string, KindOverride> { ["KindFixture.Damage"] = new(inline: 7), ["Effects"] = new(inline: 3) };
        var capacities = LibraryAssembler.Capacities(input.Parts, settings);
        Assert.Equal(7, capacities.Single(c => c.Name == "KindFixture.Damage").Capacity);
        Assert.Equal(3, capacities.Single(c => c.Group && c.Name == "Effects").Capacity);
        settings.Kinds = new Dictionary<string, KindOverride> { ["Nope"] = new(inline: 1) };
        var error = Assert.Throws<InvalidOperationException>(() => LibraryAssembler.Assemble(input.Parts, input.TickRate, settings));
        Assert.Contains("'Nope' is not a kind or kind group", error.Message);
    }

    [Fact]
    public void ByteBudgetSelectsTheSameInlineCapacityForReassembledParts()
    {
        var input = Inputs();
        var settings = input.Settings;
        settings.Kinds = new Dictionary<string, KindOverride>
        {
            ["KindFixture.Damage"] = new(gamePulses: 32, maxInlineBytes: 128),
        };
        var bytes = LibraryAssembler.Assemble(input.Parts, input.TickRate, settings, out var capacities);
        var damage = capacities.Single(c => c.Name == "KindFixture.Damage");
        Assert.Equal(12, damage.EntryBytes);
        Assert.Equal(10, damage.Capacity);
        using var world = new TimelineWorld(bytes);
        var kinds = world.View.Kinds;
        var index = Enumerable.Range(0, kinds.KindCount).Single(k => kinds.NameOf(k) == damage.Name);
        Assert.Equal(10u, kinds.Kinds[index].Capacity);
    }

    [Fact]
    public void PartsBakedAgainstDifferentKindsFail()
    {
        var input = Inputs();
        var parts = input.Parts.ToList();
        var payload = KindPayload.Read(parts[1].Kinds, parts[1].Name)!;
        var inline = payload.Inline.ToArray();
        inline[0] = 99;
        var changed = parts[1];
        changed.Kinds = KindPayload.Write(payload.MaxSpans, payload.MaxPulses, inline, payload.GamePulses, payload.Section);
        parts[1] = changed;
        var error = Assert.Throws<InvalidOperationException>(() => LibraryAssembler.Assemble(parts, input.TickRate, input.Settings));
        Assert.Contains("different kinds", error.Message);
    }

    [Fact]
    public void PatchesNextAndTimelineReferences()
    {
        var input = Inputs("library");
        var parts = input.Parts.ToList();
        var withNext = parts.FindIndex(p => LibraryAssembler.NextOf(p.Tlb) != 0);
        Assert.True(withNext >= 0);
        var part = parts[withNext];
        part.Next = (ushort)parts.Count;
        part.Refs = [0u, 1u];
        parts[withNext] = part;
        var bytes = LibraryAssembler.Assemble(parts, input.TickRate, input.Settings);
        var row = 64 + 32 * withNext;
        var tlb = bytes.AsSpan((int)U32(bytes, row + 16), (int)U32(bytes, row + 20));
        Assert.Equal((uint)parts.Count, LibraryAssembler.NextOf(tlb));
        Assert.Equal(1, BinaryPrimitives.ReadUInt16LittleEndian(tlb));
        Assert.Equal(input.Parts[withNext].Tlb, part.Tlb);
        part.Refs = [(uint)part.Tlb.Length, 1u];
        parts[withNext] = part;
        Assert.Contains("outside its data", Assert.Throws<InvalidOperationException>(() => LibraryAssembler.Assemble(parts, input.TickRate, input.Settings)).Message);
    }

    [Fact]
    public void DeduplicatesPatchedContentInFirstOccurrenceOrderWithoutMutatingInputs()
    {
        var original = File.ReadAllBytes(Golden("fixtures", "minimal.tlb"));
        var clip = checked((int)(U32(original, 28) + U32(original, (int)U32(original, 28) + 24)));
        var different = (byte[])original.Clone();
        BinaryPrimitives.WriteUInt16LittleEndian(different.AsSpan(clip), 3);
        var parts = new List<LibraryPart>
        {
            new() { Name = "a-original", Tlb = original },
            new() { Name = "b-different", Tlb = different },
            new() { Name = "c-patched", Tlb = original, Refs = [(uint)clip, 2u, (uint)clip, 3u] },
            new() { Name = "d-original-copy", Tlb = (byte[])original.Clone() },
            new() { Name = "e-unchanged-ref", Tlb = different, Refs = [(uint)clip, 3u] },
        };
        for (var i = 0; i < 48; i++)
            parts.Add(new LibraryPart { Name = $"f-duplicate-{i:D2}", Tlb = original });

        var bytes = LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
        uint Offset(int i) => U32(bytes, 64 + 32 * i + 16);
        Assert.Equal(Offset(0) + (uint)((original.Length + 7) & ~7), Offset(1));
        Assert.Equal(Offset(1), Offset(2));
        Assert.Equal(Offset(0), Offset(3));
        Assert.Equal(Offset(1), Offset(4));
        Assert.Equal(Offset(0), Offset(parts.Count - 1));
        Assert.Equal(File.ReadAllBytes(Golden("fixtures", "minimal.tlb")), original);
        Assert.Equal(different, bytes.AsSpan((int)Offset(1), different.Length).ToArray());
        using var world = new TimelineWorld(bytes);
        Assert.Equal(parts.Count, world.View.TimelineCount);
    }

    [Fact]
    public void NoKindDataGivesAVersionOneLibrary()
    {
        var input = Inputs();
        var parts = input.Parts.Select(p => new LibraryPart { Name = p.Name, Tlb = p.Tlb, Next = p.Next }).ToList();
        var bytes = LibraryAssembler.Assemble(parts, input.TickRate, input.Settings, out var capacities);
        Assert.Empty(capacities);
        Assert.Equal(1u, U32(bytes, 4));
        using var world = new TimelineWorld(bytes);
        Assert.True(world.View.Kinds.IsEmpty);
    }

    const string ReservedStat = "KindFixture.StatChange";

    static LibraryPart Blank(BakeKinds kinds)
    {
        var tlb = LibraryBake.BakeTyped(new TypedTimeline { Name = "blank", Duration = 2 });
        return new LibraryPart { Name = "blank", Tlb = tlb, Kinds = LibraryBake.KindPayload("blank", tlb, kinds) };
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void ExplicitPulseReserveWithoutAuthoredKindReachFails(int pulses)
    {
        var part = Blank(LibraryBake.Kinds([typeof(KindFixture.StatChange).Assembly]));
        Assert.Equal(0ul, KindPayload.Read(part.Kinds, part.Name)!.KindMask);
        var settings = LibrarySettings.Default;
        settings.Kinds = new Dictionary<string, KindOverride> { [ReservedStat] = new(gamePulses: pulses) };
        var plan = Assert.Throws<InvalidOperationException>(() => LibraryAssembler.Capacities([part], settings));
        var assemble = Assert.Throws<InvalidOperationException>(() => LibraryAssembler.Assemble([part], 60, settings));
        Assert.Equal(plan.Message, assemble.Message);
        Assert.Contains(ReservedStat, assemble.Message);
        Assert.Contains("gamePulses", assemble.Message);
        Assert.Contains("authored kind reach", assemble.Message);
        var noPayload = new LibraryPart { Name = "none", Tlb = part.Tlb };
        Assert.Throws<InvalidOperationException>(() => LibraryAssembler.Assemble([noPayload, part], 60, settings));
        Assert.Throws<InvalidOperationException>(() => LibraryAssembler.Assemble([part, noPayload], 60, settings));
    }

    [Fact]
    public void UnreachedExplicitZeroAndSpansOnlyReserveKeepKindFreeBytes()
    {
        var part = Blank(LibraryBake.Kinds([typeof(KindFixture.StatChange).Assembly]));
        var settings = LibrarySettings.Default;
        settings.Kinds = new Dictionary<string, KindOverride>
        {
            [ReservedStat] = new(gamePulses: 0),
            ["KindFixture.Locomotion"] = new(gamePulses: 3),
        };
        var bytes = LibraryAssembler.Assemble([part], 60, settings, out var rows);
        Assert.Equal(0, rows.Single(r => r.Name == ReservedStat).Capacity);
        Assert.Equal(0, rows.Single(r => r.Name == "KindFixture.Locomotion").Capacity);
        part.Kinds = null;
        Assert.Equal(LibraryAssembler.Assemble([part], 60, LibrarySettings.Default), bytes);
        Assert.Equal(1u, U32(bytes, 4));
    }

    [Fact]
    public void IncidentalAttributeDefaultAndEqualLegacyOverrideKeepKindFreeBytes()
    {
        const string name = "ReservationFixture.Defaulted";
        var asm = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("TlDefaultReservation" + Guid.NewGuid().ToString("N")), AssemblyBuilderAccess.Run);
        var module = asm.DefineDynamicModule("m");
        var kind = module.DefineType(name, TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.SequentialLayout, typeof(ValueType));
        var attr = typeof(TlKindAttribute);
        kind.SetCustomAttribute(new CustomAttributeBuilder(attr.GetConstructor(Type.EmptyTypes)!, [],
            [attr.GetProperty(nameof(TlKindAttribute.Accepts))!, attr.GetProperty(nameof(TlKindAttribute.Mode))!, attr.GetProperty(nameof(TlKindAttribute.GamePulses))!],
            [KindEntries.Pulses, KindMode.Each, 3]));
        kind.DefineMethod("Apply", MethodAttributes.Public | MethodAttributes.Static, typeof(void), [typeof(int).MakeByRefType()]).GetILGenerator().Emit(OpCodes.Ret);
        kind.CreateType();
        var incidental = Blank(LibraryBake.Kinds([asm]));
        var overrideOnly = Blank(LibraryBake.Kinds([asm], new Dictionary<string, KindOverride> { [name] = new(gamePulses: 3) }));
        Assert.Equal(incidental.Kinds, overrideOnly.Kinds);
        Assert.Equal(0ul, KindPayload.Read(incidental.Kinds, incidental.Name)!.KindMask);
        var settings = LibrarySettings.Default;
        var bytes = LibraryAssembler.Assemble([incidental], 60, settings, out var rows);
        Assert.Equal(3, Assert.Single(rows).Capacity);
        Assert.Equal(bytes, LibraryAssembler.Assemble([overrideOnly], 60, settings));
        settings.Kinds = new Dictionary<string, KindOverride> { [name] = new(gamePulses: 0) };
        Assert.Equal(bytes, LibraryAssembler.Assemble([incidental], 60, settings, out rows));
        Assert.Equal(0, Assert.Single(rows).Capacity);
        incidental.Kinds = null;
        Assert.Equal(bytes, LibraryAssembler.Assemble([incidental], 60, LibrarySettings.Default));
        settings.Kinds = new Dictionary<string, KindOverride> { [name] = new(gamePulses: 3) };
        Assert.Throws<InvalidOperationException>(() => LibraryAssembler.Assemble([overrideOnly], 60, settings));
    }

    [Fact]
    public void ExplicitPulseReserveWorksWhenAnyOtherKindIsAuthored()
    {
        var input = Inputs();
        var run = input.Parts.Single(p => p.Name == "run");
        var kinds = LibraryBake.Kinds([typeof(KindFixture.StatChange).Assembly]);
        var blank = Blank(kinds);
        run.Kinds = LibraryBake.KindPayload(run.Name, run.Tlb, kinds);
        var payload = KindPayload.Read(run.Kinds, run.Name)!;
        var index = kinds.Names.ToList().IndexOf(ReservedStat);
        Assert.True(index >= 0);
        Assert.NotEqual(0ul, payload.KindMask);
        Assert.Equal(0ul, payload.KindMask & (1ul << index));
        var settings = LibrarySettings.Default;
        settings.Kinds = new Dictionary<string, KindOverride> { [ReservedStat] = new(gamePulses: 3) };
        var bytes = LibraryAssembler.Assemble([blank, run], input.TickRate, settings, out var rows);
        var row = rows.Single(r => r.Name == ReservedStat);
        Assert.Equal(3, row.Worst);
        Assert.Equal(3, row.Capacity);
        using var world = new TimelineWorld(bytes);
        using var players = new PlaybackTable(1);
        using var store = new KindStore(world, players);
        Assert.True(store.IndexOf(ReservedStat) >= 0);
        _ = store.Pulses<int>(ReservedStat);
    }

    static uint U32(byte[] bytes, int at) => BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(at));
}
