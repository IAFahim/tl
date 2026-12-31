global using System;
global using System.Collections.Generic;
global using System.IO;
global using System.Linq;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Tl.Unity.ParityTests")]

namespace Tl.Systems.Tests
{
    static class TestDomain
    {
        public static byte[] Pack(params object[] values)
        {
            var bytes = new List<byte>();
            var align = 1;
            foreach (var value in values)
            {
                var piece = value switch { float f => BitConverter.GetBytes(f), int i => BitConverter.GetBytes(i), bool b => [(byte)(b ? 1 : 0)], _ => throw new ArgumentException(value.GetType().Name) };
                align = Math.Max(align, piece.Length);
                while (bytes.Count % piece.Length != 0) bytes.Add(0);
                bytes.AddRange(piece);
            }
            while (bytes.Count % align != 0) bytes.Add(0);
            return bytes.ToArray();
        }
    }

    public readonly record struct Heard(int Row, int Slot, string Kind, string Value);

    public interface ICrossHost : IDisposable
    {
        void Send(in PackAct act);
        void Tick(bool forward);
        void Run(bool forward);
        void Reload(byte[] library);
        byte[] Column(int index);
        int Slots(int row, ulong[] words);
        ulong SlotHash(int row);
        List<Heard> Events();
        (long Pulses, long Starts) Dropped { get; }
    }

    public static class CrossRules
    {
        public static string PulseOf(int kind)
        {
            if (kind < PackScript.IntPulses.Length) return "PackGame." + PackScript.IntPulses[kind];
            kind -= PackScript.IntPulses.Length;
            if (kind < PackScript.FloatPulses.Length) return "PackGame." + PackScript.FloatPulses[kind];
            return (kind - PackScript.FloatPulses.Length) switch { 0 => "PackGame.PulsePick", 1 => "Tl.Derived.Sum_PackGame_Purse", _ => "Tl.Derived.Set_PackGame_Heading" };
        }

        public static bool SharesATable(string kind) => kind is "PackGame.Burn" or "PackGame.Blaze" or "PackGame.Chill";
    }
}
