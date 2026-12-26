using Tl.Generated;
using Tl.Unity;
using Tl.Unity.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;

namespace Tl.Demo
{
    static class LiftCubeBuilder
    {
        [MenuItem("Tl/Samples/Lift Cube")]
        static void Create()
        {
            var timeline = TlTimelines.CreateAsset();
            AssetDatabase.CreateAsset(timeline, AssetDatabase.GenerateUniqueAssetPath("Assets/Lift Cube.playable"));
            var track = timeline.CreateTrack<TlTrack>(null, "Lift");
            track.Template = new Tl_Unity_Lift_TlData();
            Add(0.5, 2);
            Add(1.5, 0);
            EditorUtility.SetDirty(track);
            EditorUtility.SetDirty(timeline);
            AssetDatabase.SaveAssetIfDirty(timeline);

            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "Lift Cube";
            var player = cube.AddComponent<PlayableDirector>();
            player.playOnAwake = true;
            player.extrapolationMode = DirectorWrapMode.Loop;
            player.playableAsset = timeline;
            var lift = cube.AddComponent<TlLift>();
            cube.AddComponent<TlDirector>().Bind(lift);
            Undo.RegisterCreatedObjectUndo(cube, "Create Lift Cube");
            Selection.activeGameObject = cube;

            void Add(double start, float height)
            {
                var clip = track.CreateClip<TlClip>();
                clip.start = start;
                clip.duration = 1.5;
                ((TlClip)clip.asset).Data = new Tl_Unity_Lift_TlData { Height = height };
                EditorUtility.SetDirty(clip.asset);
            }
        }
    }
}
