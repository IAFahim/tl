using System.ComponentModel;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Tl.Unity
{
    [System.Serializable]
    public abstract class TlTrackPick
    {
        public abstract ulong Who { get; }

        public abstract GameObject Find(GameObject player);
    }

    [HideInMenu]
    [DisplayName("Tl Track")]
    [TrackBindingType(typeof(GameObject))]
    [TrackClipType(typeof(TlClip))]
    public sealed class TlTrack : TrackAsset
    {
#if UNITY_EDITOR
        [SerializeField, HideInInspector] internal uint bakedRate = TlPreviewHook.AuthoringRate;
#else
        [SerializeField, HideInInspector] internal uint bakedRate = 60;
#endif
        [SerializeReference, HideInInspector] public TlClipData Template;

        [SerializeReference, Tooltip("Who this track acts on. Leave it on Track Binding to use the object in the track's header.")]
        public TlTrackPick Pick;

        [System.NonSerialized] System.Func<PlayableDirector, UnityEngine.Object, bool> hasBinding;

        bool HasBinding(PlayableDirector director)
        {
            hasBinding ??= typeof(PlayableDirector).GetMethod("HasGenericBinding", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
                ?.CreateDelegate(typeof(System.Func<PlayableDirector, UnityEngine.Object, bool>)) as System.Func<PlayableDirector, UnityEngine.Object, bool>;
            return hasBinding != null && hasBinding(director, this);
        }

        public static GameObject TargetOf(PlayableDirector director, TlTrack track)
        {
            if (director == null || track == null) return null;
            if (track.Pick != null)
                return track.Pick.Find(director.gameObject) is GameObject picked && picked != null && picked.activeInHierarchy ? picked : null;
            var value = director.GetGenericBinding(track);
            if (ReferenceEquals(value, null))
                return track.HasBinding(director) ? null : director.gameObject;
            if (value == null || value is Behaviour behaviour && !behaviour.isActiveAndEnabled)
                return null;
            var actor = value is UnityEngine.Component component ? component.gameObject : value as GameObject;
            return actor != null && actor.activeInHierarchy ? actor : null;
        }

        internal bool NamesItsActor(PlayableDirector director) => Pick != null || director.GetGenericBinding(this) != null;

        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            var mixer = ScriptPlayable<TlPreviewMixer>.Create(graph, inputCount);
            if (graph.GetResolver() is PlayableDirector director && director.TryGetComponent<TlDirector>(out var host))
            {
                mixer.GetBehaviour().Host = host;
                mixer.GetBehaviour().Binding = director.GetGenericBinding(this);
            }
            return mixer;
        }

        public override void GatherProperties(PlayableDirector director, IPropertyCollector driver)
        {
            var actor = TargetOf(director, this);
            if (actor != null)
                foreach (var property in TlPreviewProperties.Transform)
                    driver.AddFromName<Transform>(actor, property);
            base.GatherProperties(director, driver);
        }

        protected override void OnCreateClip(TimelineClip clip)
        {
            if (Template == null)
                return;
            if (clip.asset is TlClip tl && tl.Data == null)
                tl.Data = Template.CreateDefault();
            clip.displayName = TlMenu.ShortName(Template.MenuName);
        }
    }
}
