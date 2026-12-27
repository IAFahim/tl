using System;
using System.Collections.Generic;
using Tl.Pack.Motion;
using Tl.Unity.Editor;
using Unity.Entities;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;

namespace TlPacks.Motion.Editor
{
    [InitializeOnLoad]
#if UNITY_7000_0_OR_NEWER
    [global::Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class MotionTintPreview
    {
        sealed class DirectorPreview
        {
            public bool Initialized;
            public long Version;
            public readonly Dictionary<GameObject, List<Renderer>> ActorRenderers = new Dictionary<GameObject, List<Renderer>>();
            public readonly Dictionary<Renderer, MaterialPropertyBlock> Saved = new Dictionary<Renderer, MaterialPropertyBlock>();
            public readonly HashSet<Renderer> ActiveThisTick = new HashSet<Renderer>();
            public readonly List<Renderer> ToRestore = new List<Renderer>();
            public readonly List<GameObject> ClipActors = new List<GameObject>();
            public readonly HashSet<GameObject> ExplicitBoundaries = new HashSet<GameObject>();
        }

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int LegacyColor = Shader.PropertyToID("_Color");
        static readonly Dictionary<PlayableDirector, DirectorPreview> s_Directors = new Dictionary<PlayableDirector, DirectorPreview>();
        static readonly Dictionary<Renderer, DirectorPreview> s_Owners = new Dictionary<Renderer, DirectorPreview>();
        static readonly Dictionary<(PlayableDirector Director, GameObject Actor, string Track), (double Until, string Message)> s_Diagnostics = new Dictionary<(PlayableDirector, GameObject, string), (double, string)>();
        static MaterialPropertyBlock s_Scratch;
        internal static int CacheRebuildCount;

        static MotionTintPreview()
        {
            if (AssetDatabase.IsAssetImportWorkerProcess())
                return;
            TlPreview.PreviewedActors += ShowActors;
            TlPreview.PreviewEnded += PutBack;
            TlTargetTrackEditor.TrackProblem += ValidateTrack;
            EditorApplication.hierarchyChanged += InvalidateDiagnostics;
            Undo.undoRedoPerformed += InvalidateDiagnostics;
            EditorApplication.projectChanged += InvalidateDiagnostics;
            AssemblyReloadEvents.beforeAssemblyReload += Release;
        }

        static void Release()
        {
            foreach (var director in new List<PlayableDirector>(s_Directors.Keys))
                PutBack(director);
            TlPreview.PreviewedActors -= ShowActors;
            TlPreview.PreviewEnded -= PutBack;
            TlTargetTrackEditor.TrackProblem -= ValidateTrack;
            EditorApplication.hierarchyChanged -= InvalidateDiagnostics;
            Undo.undoRedoPerformed -= InvalidateDiagnostics;
            EditorApplication.projectChanged -= InvalidateDiagnostics;
            InvalidateDiagnostics();
            AssemblyReloadEvents.beforeAssemblyReload -= Release;
        }

        static void InvalidateDiagnostics() => s_Diagnostics.Clear();

        static bool IsOwnedBy(GameObject rendererObject, GameObject actor, GameObject directorObject, HashSet<GameObject> explicitBoundaries)
        {
            var current = rendererObject;
            while (current != null && current != actor)
            {
                if (current == directorObject || current.GetComponent<PlayableDirector>() != null || explicitBoundaries.Contains(current))
                    return false;
                var parent = current.transform.parent;
                current = parent == null ? null : parent.gameObject;
            }
            return current == actor;
        }

        static bool IsActiveInContext(GameObject target, PlayableDirector director, bool baking)
        {
            if (!baking || !PrefabUtility.IsPartOfPrefabAsset(director))
                return target.activeInHierarchy;
            for (var current = target.transform; current != null; current = current.parent)
                if (!current.gameObject.activeSelf)
                    return false;
            return true;
        }

        static void CollectOwnedRenderers(GameObject actor, GameObject directorObject, HashSet<GameObject> explicitBoundaries, bool includeInactive, List<Renderer> output)
        {
            var found = new List<Renderer>();
            actor.GetComponentsInChildren(includeInactive, found);
            foreach (var renderer in found)
                if (renderer != null && IsOwnedBy(renderer.gameObject, actor, directorObject, explicitBoundaries))
                    output.Add(renderer);
        }

        public static List<Renderer> RenderersTintedBy(PlayableDirector director)
        {
            var tinted = new List<Renderer>();
            if (director == null)
                return tinted;
            var clipActors = new List<GameObject>();
            var explicitBoundaries = new HashSet<GameObject>();
            if (!TlDirectorTimelines.CollectPreviewActors(director, typeof(TintClip), clipActors, explicitBoundaries, out var hasTintTracks))
                return tinted;
            TlDirectorTimelines.AddOtherActors(director, typeof(TintClip), explicitBoundaries);
            var seen = new HashSet<Renderer>();
            if (hasTintTracks)
            {
                var perActor = new List<Renderer>();
                foreach (var actor in clipActors)
                {
                    perActor.Clear();
                    CollectOwnedRenderers(actor, director.gameObject, explicitBoundaries, false, perActor);
                    foreach (var renderer in perActor)
                        if (seen.Add(renderer))
                            tinted.Add(renderer);
                }
                return tinted;
            }
            CollectOwnedRenderers(director.gameObject, director.gameObject, explicitBoundaries, false, tinted);
            return tinted;
        }

        internal static List<Renderer> RenderersTintedBy(PlayableDirector director, GameObject actor)
        {
            var tinted = new List<Renderer>();
            if (director == null || actor == null)
                return tinted;
            var clipActors = new List<GameObject>();
            var explicitBoundaries = new HashSet<GameObject>();
            if (!TlDirectorTimelines.CollectPreviewActors(director, typeof(TintClip), clipActors, explicitBoundaries, out _))
                return tinted;
            TlDirectorTimelines.AddOtherActors(director, typeof(TintClip), explicitBoundaries);
            CollectOwnedRenderers(actor, director.gameObject, explicitBoundaries, false, tinted);
            return tinted;
        }

        static void ShowActors(EntityManager entities, PlayableDirector director, long sessionVersion, IReadOnlyList<TlPreview.PreviewActor> previewActors)
        {
            if (director == null)
                return;
            if (!s_Directors.TryGetValue(director, out var state))
            {
                state = new DirectorPreview();
                s_Directors[director] = state;
            }
            if (!state.Initialized || state.Version != sessionVersion)
            {
                RebuildCache(entities, state, director, sessionVersion, previewActors);
                CacheRebuildCount++;
            }
            state.ActiveThisTick.Clear();
            for (var i = 0; i < previewActors.Count; i++)
            {
                var entry = previewActors[i];
                if (entry.Actor == null || !entry.Actor.activeInHierarchy || !entities.HasComponent<Tint>(entry.Entity))
                    continue;
                var tint = entities.GetComponentData<Tint>(entry.Entity);
                if (tint.Has == 0)
                    continue;
                if (!state.ActorRenderers.TryGetValue(entry.Actor, out var renderers))
                    continue;
                var color = new Color(tint.Color.R, tint.Color.G, tint.Color.B, tint.Color.A);
                for (var r = 0; r < renderers.Count; r++)
                {
                    var renderer = renderers[r];
                    if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                        continue;
                    if (!state.Saved.ContainsKey(renderer))
                    {
                        MaterialPropertyBlock before = null;
                        if (s_Owners.TryGetValue(renderer, out var previous))
                        {
                            before = previous.Saved[renderer];
                            previous.Saved.Remove(renderer);
                        }
                        else if (renderer.HasPropertyBlock())
                        {
                            before = new MaterialPropertyBlock();
                            renderer.GetPropertyBlock(before);
                        }
                        state.Saved[renderer] = before;
                        s_Owners[renderer] = state;
                    }
                    state.ActiveThisTick.Add(renderer);
                    s_Scratch ??= new MaterialPropertyBlock();
                    s_Scratch.Clear();
                    renderer.GetPropertyBlock(s_Scratch);
                    s_Scratch.SetColor(BaseColor, color);
                    s_Scratch.SetColor(LegacyColor, color);
                    renderer.SetPropertyBlock(s_Scratch);
                }
            }
            state.ToRestore.Clear();
            foreach (var pair in state.Saved)
                if (pair.Key == null || !state.ActiveThisTick.Contains(pair.Key))
                    state.ToRestore.Add(pair.Key);
            for (var i = 0; i < state.ToRestore.Count; i++)
            {
                var renderer = state.ToRestore[i];
                var before = state.Saved[renderer];
                if (renderer != null)
                    renderer.SetPropertyBlock(before);
                state.Saved.Remove(renderer);
                s_Owners.Remove(renderer);
            }
        }

        static void RebuildCache(EntityManager entities, DirectorPreview state, PlayableDirector director, long sessionVersion, IReadOnlyList<TlPreview.PreviewActor> previewActors)
        {
            state.ActorRenderers.Clear();
            TlDirectorTimelines.CollectPreviewActors(director, typeof(TintClip), state.ClipActors, state.ExplicitBoundaries, out _);
            TlDirectorTimelines.AddOtherActors(director, typeof(TintClip), state.ExplicitBoundaries);
            for (var i = 0; i < previewActors.Count; i++)
            {
                var actor = previewActors[i].Actor;
                if (actor != null && entities.HasComponent<Tint>(previewActors[i].Entity))
                    state.ExplicitBoundaries.Add(actor);
            }
            for (var i = 0; i < previewActors.Count; i++)
            {
                var actor = previewActors[i].Actor;
                if (actor == null || !state.ExplicitBoundaries.Contains(actor) || state.ActorRenderers.ContainsKey(actor))
                    continue;
                var renderers = new List<Renderer>();
                CollectOwnedRenderers(actor, director.gameObject, state.ExplicitBoundaries, true, renderers);
                state.ActorRenderers[actor] = renderers;
            }
            state.Version = sessionVersion;
            state.Initialized = true;
        }

        static void PutBack(PlayableDirector director)
        {
            if (ReferenceEquals(director, null) || !s_Directors.TryGetValue(director, out var state))
                return;
            foreach (var pair in state.Saved)
            {
                s_Owners.Remove(pair.Key);
                if (pair.Key != null)
                    pair.Key.SetPropertyBlock(pair.Value);
            }
            s_Directors.Remove(director);
        }

        static string ValidateTrack(PlayableDirector director, string trackName, Type clipType, GameObject actor, bool baking)
        {
            if (clipType != typeof(TintClip) || director == null || actor == null)
                return null;
            if (baking || Event.current == null)
                return InspectTarget(director, trackName, actor, baking);
            var key = (director, actor, trackName);
            var now = EditorApplication.timeSinceStartup;
            if (s_Diagnostics.TryGetValue(key, out var cached) && now < cached.Until)
                return cached.Message;
            var problem = InspectTarget(director, trackName, actor, false);
            if (s_Diagnostics.Count >= 128)
                s_Diagnostics.Clear();
            s_Diagnostics[key] = (now + 0.5, problem);
            return problem;
        }

        static string InspectTarget(PlayableDirector director, string trackName, GameObject actor, bool baking)
        {
            if (actor != director.gameObject && actor.GetComponent<PlayableDirector>() != null)
                return trackName + " (Tint) targets " + actor.name + ", which has its own PlayableDirector. Give that actor its own Tint track or target a GameObject without a PlayableDirector.";
            var clipActors = new List<GameObject>();
            var explicitBoundaries = new HashSet<GameObject>();
            TlDirectorTimelines.CollectPreviewActors(director, typeof(TintClip), clipActors, explicitBoundaries, out _);
            if (!baking)
                TlDirectorTimelines.AddOtherActors(director, typeof(TintClip), explicitBoundaries);
            explicitBoundaries.Add(actor);
            var owned = new List<Renderer>();
            CollectOwnedRenderers(actor, director.gameObject, explicitBoundaries, true, owned);
            if (owned.Count == 0)
                return trackName + " (Tint) on " + actor.name + " has no owned Renderer. Add a single-material MeshRenderer to " + actor.name + " or a child object.";
            var activeOwned = new List<Renderer>();
            foreach (var renderer in owned)
                if (renderer != null && renderer.enabled && IsActiveInContext(renderer.gameObject, director, baking))
                    activeOwned.Add(renderer);
            if (activeOwned.Count == 0)
                return trackName + " (Tint) on " + actor.name + " has no active enabled Renderer in scope. Enable a MeshRenderer on " + actor.name + " or a child object.";
            foreach (var renderer in activeOwned)
                if (!(renderer is MeshRenderer || renderer is SkinnedMeshRenderer))
                    return trackName + " (Tint) on " + actor.name + " includes " + renderer.GetType().Name + " on " + renderer.gameObject.name + ". ECS Motion/Tint requires a single-material URP MeshRenderer or SkinnedMeshRenderer with Entities Graphics support.";
            foreach (var renderer in activeOwned)
            {
                var materials = renderer.sharedMaterials;
                if (materials.Length > 1)
                    return trackName + " (Tint) on " + actor.name + " includes multi-material " + renderer.GetType().Name + " on " + renderer.name + " (" + materials.Length + " materials). Use a single material for ECS Motion/Tint.";
            }
#if !TL_URP
            return trackName + " (Tint) on " + actor.name + " requires Universal RP (com.unity.render-pipelines.universal) for ECS tinting. Preview uses MaterialPropertyBlock without modifying shared materials.";
#else
            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            if (pipeline == null)
                return trackName + " (Tint) on " + actor.name + " uses the Built-in Render Pipeline, which does not apply URPMaterialPropertyBaseColor in ECS. Switch to Universal RP for ECS tinting.";
            if (!pipeline.GetType().Name.Contains("Universal"))
                return trackName + " (Tint) on " + actor.name + " uses render pipeline '" + pipeline.GetType().Name + "', which does not apply URPMaterialPropertyBaseColor in ECS. Switch to Universal RP for ECS tinting.";
            foreach (var renderer in activeOwned)
            {
                var material = renderer.sharedMaterial;
                if (material == null)
                    return trackName + " (Tint) on " + actor.name + " has no material assigned on " + renderer.name + ". Assign a URP material with a _BaseColor property.";
                if (!material.HasProperty(BaseColor))
                    return trackName + " (Tint) on " + actor.name + " uses material '" + material.name + "' on " + renderer.name + ", which has no _BaseColor property required by URPMaterialPropertyBaseColor.";
            }
            return null;
#endif
        }
    }
}
