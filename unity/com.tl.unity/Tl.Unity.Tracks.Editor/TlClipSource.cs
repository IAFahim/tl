using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.Timeline;
using UnityEngine;
using UnityEngine.Timeline;
using UnityEngine.Playables;

namespace Tl.Unity.Editor
{
    internal sealed class TlClipSource
    {
        const string Tokens = @"//[^\n]*|/\*[\s\S]*?\*/|@""(?:[^""]|"""")*""|""(?:\\.|[^""\\\n])*""|'(?:\\.|[^'\\\n])+'|(?<mark>[{};])"
            + @"|\bnamespace\s+(?<space>[\w.]+)|\b(?:struct|class|interface)\s+(?<type>\w+)";

        readonly Type _type;
        readonly string _package;

        public readonly MonoScript Script;
        public readonly int Line;

        TlClipSource(Type type)
        {
            _type = type;
            _package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(type.Assembly)?.displayName;
            var name = type.Assembly.GetName().Name;
#if TL_SCRIPT_PROJECTS
            var sources = Array.Find(CompilationPipeline.GetProjects(ProjectTarget.Editor), item => item.name == name)?.sourceFileRelativePaths;
#else
            var sources = Array.Find(CompilationPipeline.GetAssemblies(AssembliesType.Editor), item => item.name == name)?.sourceFiles;
#endif
            if (sources == null)
                return;
            var paths = sources.Select(path => path.Replace('\\', '/'));
            foreach (var path in paths.OrderByDescending(path => Path.GetFileNameWithoutExtension(path) == type.Name))
            {
                Line = LineOf(File.ReadAllText(FileUtil.GetPhysicalPath(path)), type);
                if (Line == 0)
                    continue;
                Script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
                return;
            }
        }

        public static TlClipSource Of(TlClipSource known, Type type)
            => type == null ? null : known != null && known._type == type ? known : new TlClipSource(type);

        internal static int LineOf(string text, Type type)
        {
            if (text.IndexOf(type.Name, StringComparison.Ordinal) < 0)
                return 0;
            var wanted = type.FullName.Replace('+', '.');
            var scopes = new Stack<string>();
            var file = "";
            var pending = "";
            var isSpace = false;
            foreach (Match token in Regex.Matches(text, Tokens))
            {
                if (token.Groups["space"].Success)
                {
                    pending = token.Groups["space"].Value;
                    isSpace = true;
                }
                else if (token.Groups["type"].Success && pending == "")
                {
                    pending = token.Groups["type"].Value;
                    if (string.Join(".", scopes.Reverse().Prepend(file).Append(pending).Where(name => name != "")) == wanted)
                        return text.Take(token.Index).Count(letter => letter == '\n') + 1;
                }
                if (!token.Groups["mark"].Success)
                    continue;
                if (token.Value == "{")
                    scopes.Push(pending);
                else if (token.Value == "}" && scopes.Count > 0)
                    scopes.Pop();
                else if (token.Value == ";" && isSpace)
                    file = pending;
                pending = "";
                isSpace = false;
            }
            return 0;
        }

        public void Draw(string menu)
        {
            EditorGUILayout.LabelField("Clip", menu + " (" + _type.Name + ")");
            EditorGUILayout.LabelField("Package", _package ?? "None (" + _type.Assembly.GetName().Name + ")");
            if (Script == null)
                EditorGUILayout.LabelField("Script", "No source in this project");
            else
                DrawObject(new GUIContent("Script", "The code of this clip. Edit opens it at " + _type.Name + "."), Script, typeof(MonoScript), Script, Line);
        }

        internal static TlDirector HostFor(TlClip clip, PlayableDirector director, out TlTrack track)
        {
            track = clip != null && director != null && director.playableAsset is TimelineAsset timeline
                ? timeline.GetOutputTracks().OfType<TlTrack>().FirstOrDefault(item => item.GetClips().Any(window => window.asset == clip)) : null;
            return track != null ? director.GetComponent<TlDirector>() : null;
        }

        public static bool DrawReceiver(TlClip clip)
        {
            var director = TimelineEditor.inspectedDirector;
            var host = HostFor(clip, director, out var track);
            if (track == null)
                return false;
            var receiver = host != null ? host.ReceiverOf(track) : null;
            if (receiver == null)
                TlTargetTrackEditor.DrawProblem(director, track);
            else
                DrawObject(new GUIContent("Receiver", "The component that applies this clip to the object. Edit opens its code."), receiver, typeof(TlBinding), MonoScript.FromMonoBehaviour(receiver), 0);
            return host != null;
        }

        static void DrawObject(GUIContent label, UnityEngine.Object shown, Type type, MonoScript script, int line)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(true))
                    EditorGUILayout.ObjectField(label, shown, type, true);
                if (GUILayout.Button("Edit", GUILayout.Width(56)))
                    AssetDatabase.OpenAsset(script, line);
            }
        }
    }
}
