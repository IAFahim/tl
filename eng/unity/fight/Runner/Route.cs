using UnityEngine;

namespace FightHost
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class Route
    {
        public readonly string Name;
        public readonly string Version;
        public readonly string Change;
        readonly bool _packs;
        byte[] _library, _rules;

        public Route(string name, string version, bool packs, string change = "")
        {
            Name = name;
            Version = version;
            Change = change;
            _packs = packs;
        }

        public static readonly Route[] All =
        {
            new Route("automatic", "written", false),
            new Route("fused", "fused", true),
            new Route("fused-exact", "fused", false),
        };

        public Route With(string change) => new Route(Name, Version, _packs, change);

        public string Expected => File("expected").text;

        public int LibraryBytes => File("library").bytes.Length;

        TextAsset File(string kind)
        {
            var name = Version + (Change.Length == 0 ? "" : "-" + Change) + "-" + kind;
            return Resources.Load<TextAsset>(name) ?? throw new System.IO.FileNotFoundException("No " + name + " in this player. prepare.sh --tracks makes the libraries with other tracks.");
        }

        public IFight Create(Shape shape)
        {
            _library ??= File("library").bytes;
            _rules ??= File("rules").bytes;
            return Version == "fused" ? new FightFused.FightWorld(_library, _rules, shape, _packs) : (IFight)new Fight.FightWorld(_library, _rules, shape, _packs);
        }
    }
}
