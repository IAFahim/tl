using System;

namespace Tl.Unity
{
    public readonly struct TlClipChain
    {
        public readonly string Field;
        public readonly string Param;

        public TlClipChain(string field, string param)
        {
            Field = field;
            Param = param;
        }
    }

    [Serializable]
#if UNITY_7000_0_OR_NEWER
    [global::Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public abstract class TlClipData
    {
#if TL_ENTITIES || TL_STANDIN
        public static Func<UnityEngine.Object, global::Unity.Entities.Hash128> AssetResolver;
#elif UNITY_EDITOR
        public static Func<UnityEngine.Object, TlAssetId> AssetResolver;
#endif
        public static Func<UnityEngine.Object, ushort> LocalIdResolver;
        public static Action<string> TextCollector;

        public abstract string MenuName { get; }
        public abstract Type ClipType { get; }
        public abstract int ClipSize { get; }
        public abstract TlClipData CreateDefault();
        public abstract void WriteClip(byte[] destination, int offset);
        public abstract void Bake(ref TlBaker baker);

        public virtual void Chains(System.Collections.Generic.List<TlClipChain> chains)
        {
        }

        public static TlTimeline TimelineOf(UnityEngine.Object timeline)
        {
#if TL_ENTITIES || TL_STANDIN
            return timeline == null || AssetResolver == null ? default : new TlTimeline { Asset = AssetResolver(timeline).ToAssetId() };
#elif UNITY_EDITOR
            return timeline == null || AssetResolver == null ? default : new TlTimeline { Asset = AssetResolver(timeline) };
#else
            return default;
#endif
        }

        public static global::Tl.TimelineId IdOf(UnityEngine.Object timeline)
        {
            return new global::Tl.TimelineId(timeline == null || LocalIdResolver == null ? (ushort)0 : LocalIdResolver(timeline));
        }

        public static global::Tl.TlText TextOf(string text)
        {
            if (!string.IsNullOrEmpty(text))
                TextCollector?.Invoke(text);
            return global::Tl.TlText.Of(text);
        }
    }
}
