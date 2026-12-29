using System.ComponentModel;
using UnityEngine;
using UnityEngine.Timeline;

namespace Tl.Unity
{
    [HideInMenu]
    [DisplayName("Tl Marker")]
    public sealed class TlMarker : Marker
    {
#if UNITY_EDITOR
        [SerializeField, HideInInspector] internal uint bakedRate = TlPreviewHook.AuthoringRate;
#else
        [SerializeField, HideInInspector] internal uint bakedRate = 60;
#endif
        [SerializeReference] public TlMarkerData Data;
    }
}
