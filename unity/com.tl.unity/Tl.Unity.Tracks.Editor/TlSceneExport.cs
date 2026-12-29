using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
#if TL_ENTITIES || TL_STANDIN
using System.Reflection;
using Tl.Gen.Tlb;
using Unity.Collections;
using Unity.Entities;
#endif
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;

namespace Tl.Unity.Editor
{
    public static class TlSceneExport
    {
#if TL_ENTITIES || TL_STANDIN
        public const string SceneFile = "export.scene.json";
#endif
        internal const string UiFile = "export.ui.json";

        internal static GameObject[] SelectedRoots()
        {
            if (Selection.objects.Length != 0)
            {
                if (Selection.objects.Any(item => !(item is GameObject go) || !go.scene.isLoaded || EditorUtility.IsPersistent(go)))
                    return Array.Empty<GameObject>();
                return Selection.GetFiltered<GameObject>(SelectionMode.Editable | SelectionMode.TopLevel);
            }
            var roots = new List<GameObject>();
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded && !UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(scene))
                    roots.AddRange(scene.GetRootGameObjects());
            }
            return roots.ToArray();
        }

        static IEnumerable<TimelineAsset> Timelines(IEnumerable<GameObject> roots)
            => roots.SelectMany(root => root.GetComponentsInChildren<PlayableDirector>(true))
                .SelectMany(d => TlDirectorTimelines.Roots(d, d.GetComponent<TlAlsoPlays>()));

        internal static bool HasTimelines(IEnumerable<GameObject> roots) => Timelines(roots).Any(TlDirectorTimelines.HasTl);

#if TL_ENTITIES || TL_STANDIN
        [MenuItem("Tl/Export Scene JSON")]
        static void ExportSelected()
        {
            var objects = SelectedRoots();
            if (EditorApplication.isPlayingOrWillChangePlaymode || !HasTimelines(objects))
            {
                EditorUtility.DisplayDialog("Export Scene JSON", "In Edit mode select hierarchy roots with Tl timelines, or clear the selection to export open scenes.", "OK");
                return;
            }
            var directory = EditorUtility.SaveFolderPanel("Export Scene JSON", "", "");
            if (string.IsNullOrEmpty(directory))
                return;
            try
            {
                var path = Export(objects, directory, "Export Scene JSON");
                if (path != null)
                    Debug.Log("Tl exported the timelines, tl.project.json and the scene to " + path);
            }
            catch (Exception error)
            {
                EditorUtility.DisplayDialog("Export Scene JSON", error.Message, "OK");
            }
        }

#endif
        public static string Export(IReadOnlyList<GameObject> objects, string directory)
            => Export(objects, directory, null);

        static string Export(IReadOnlyList<GameObject> objects, string directory, string dialogTitle)
        {
            var roots = objects.SelectMany(root => root.GetComponentsInChildren<PlayableDirector>(true)).Distinct().ToList();
            if (roots.Count == 0)
                throw new InvalidOperationException("Tl: none of the objects has a Playable Director with a Timeline.");
#if TL_ENTITIES || TL_STANDIN
            var selection = new HashSet<GameObject>(objects);
            foreach (var director in roots)
            {
                var timelines = TlDirectorTimelines.Closure(TlDirectorTimelines.Roots(director, director.GetComponent<TlAlsoPlays>()));
                foreach (var actor in TlTrackRoute.Actors(director, timelines))
                    selection.Add(actor);
            }
            var bakeRoots = selection.Where(item => !selection.Any(other => item != other && item.transform.IsChildOf(other.transform))).ToArray();
#endif
            var files = TlExport.PrepareDirectors(roots, out var names, out var channels, out var rate);
#if TL_ENTITIES || TL_STANDIN
            var sorted = names.OrderBy(n => n, StringComparer.Ordinal).ToList();
            var manifest = LibraryBake.Manifest(sorted, channels, rate);
            var scene = new TlScene { Project = TlExport.ProjectFile };
            var columns = KindColumns();
            var hybrid = typeof(Baker<>).Assembly;
            var utility = hybrid.GetType("Unity.Entities.BakingUtility", true);
            var flags = Enum.Parse(utility.GetNestedType("BakingFlags", BindingFlags.Public | BindingFlags.NonPublic), "AssignName");
            using var world = new World("TlSceneExport");
            using var blobs = new BlobAssetStore(128);
            var settings = Activator.CreateInstance(hybrid.GetType("Unity.Entities.BakingSettings", true), flags, blobs);
            TlTrackRoute.FindsPicksNow = true;
            try
            {
                utility.GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { world, bakeRoots, settings });
            }
            finally
            {
                TlTrackRoute.FindsPicksNow = false;
            }
            var manager = world.EntityManager;
            using var query = manager.CreateEntityQuery(ComponentType.ReadOnly<TlTimelineSet>(), ComponentType.ReadOnly<Playback>());
            using var entities = query.ToEntityArray(Allocator.Temp);
            var owners = new Dictionary<Entity, Entity>();
            foreach (var owner in entities)
                if (manager.HasBuffer<TlBoundActor>(owner))
                    foreach (var link in manager.GetBuffer<TlBoundActor>(owner, true))
                        owners.Add(link.Target, owner);
            foreach (var entity in entities)
            {
                var item = new TlScene.Entity { Name = manager.GetName(entity) };
                foreach (var type in columns)
                {
                    var bytes = TlSceneRun.ReadState(manager, entity, type);
                    if (bytes != null)
                        item.States.Add((type, bytes));
                }
                var set = manager.GetBuffer<TlTimelineSet>(entity, true);
                var clock = owners.TryGetValue(entity, out var owner) ? owner : entity;
                if (manager.HasComponent<TlPlayOnAwake>(clock))
                {
                    var start = manager.GetComponentData<TlPlayOnAwake>(clock);
                    if (start.Slot != -1)
                        item.Play.Add((AwakeId(item.Name, start.Slot, set, sorted), start.At));
                }
                if (manager.HasBuffer<TlAlsoPlayOnAwake>(clock))
                    foreach (var alsoOnAwake in manager.GetBuffer<TlAlsoPlayOnAwake>(clock, true))
                        item.Play.Add((AwakeId(item.Name, alsoOnAwake.Slot, set, sorted), (ushort)0));
                scene.Entities.Add(item);
            }
            if (scene.Entities.Count == 0)
                throw new InvalidOperationException("Tl: baking produced no timeline entities. Check the directors and the Console for baking errors.");
            files.Add((SceneFile, scene.ToJson(manifest)));
            string screenJson = null;
            var screens = Type.GetType("TlUi.Editor.TlUiScreens, Tl.Unity.UI.Editor");
            if (screens != null)
            {
                var method = screens.GetMethod("ScreenJson", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                    ?? throw new InvalidOperationException("Tl: install matching Tl UI and playback packages to export screen bindings.");
                var bindings = method.CreateDelegate<Func<IReadOnlyList<GameObject>, IReadOnlyList<string>, string>>();
                screenJson = bindings(objects, names);
            }
            if (screenJson != null)
                files.Add((UiFile, screenJson));
            else if (TlExport.ExistingAttributes(Path.Combine(Path.GetFullPath(directory), UiFile)).HasValue)
                throw new InvalidOperationException("Tl: this scene has no screen bindings but the folder contains " + UiFile + ". Choose a fresh folder.");
            return TlExport.WriteJson(directory, files, dialogTitle) ? Path.Combine(directory, SceneFile) : null;
        }

        static ushort AwakeId(string entity, int slot, DynamicBuffer<TlTimelineSet> set, List<string> names)
        {
            if (slot < 0 || slot >= set.Length || !set[slot].Blob.IsCreated)
                throw new InvalidOperationException("Tl: " + entity + " has an invalid Play On Awake timeline slot (" + slot + ").");
            var blob = set[slot].Blob;
            var name = TlTimelineBlobs.NameOf(ref blob.Value);
            var index = names.IndexOf(name);
            if (index < 0 || index >= ushort.MaxValue)
                throw new InvalidOperationException("Tl: " + entity + " plays " + name + " on awake, but that Timeline is missing from the export.");
            return (ushort)(index + 1);
        }

        static List<Type> KindColumns()
        {
            var registry = KindRegistry.Discover();
            var found = new Dictionary<string, Type>(StringComparer.Ordinal);
            for (var k = 0; k < registry.Count; k++)
                foreach (var column in registry[k].Columns)
                    found[(column.Namespace == null ? string.Empty : column.Namespace + ".") + column.Name] = column;
            return found.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => p.Value).ToList();
        }
#else
            return TlExport.WriteJson(directory, files, dialogTitle) ? Path.Combine(directory, TlExport.ProjectFile) : null;
        }
#endif
    }
}
