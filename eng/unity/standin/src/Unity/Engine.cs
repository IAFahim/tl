using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace UnityEngine
{
    public enum LogType { Error = 0, Assert = 1, Warning = 2, Log = 3, Exception = 4 }
    public enum LogOption { None, NoStacktrace }

    public static class Debug
    {
        static readonly bool Quiet = Environment.GetEnvironmentVariable("STANDIN_LOG") != "1";
        internal static void Send(LogType type, string text)
        {
            if (StandIn.Logs.Offer(type, text)) return;
            if (type != LogType.Log && type != LogType.Warning || !Quiet || StandIn.Logs.Loud) Console.WriteLine((type == LogType.Log ? "" : "[" + type + "] ") + text);
        }
        public static void Log(object message) => Send(LogType.Log, message?.ToString());
        public static void Log(object message, Object context) => Log(message);
        public static void LogFormat(string format, params object[] args) => Log(string.Format(format, args));
        public static void LogFormat(LogType type, LogOption option, Object context, string format, params object[] args) => Send(type, string.Format(format, args));
        public static void LogWarning(object message) => Send(LogType.Warning, message?.ToString());
        public static void LogWarning(object message, Object context) => LogWarning(message);
        public static void LogError(object message) => Send(LogType.Error, message?.ToString());
        public static void LogError(object message, Object context) => LogError(message);
        public static void LogException(Exception exception) => Send(LogType.Exception, exception.GetType().Name + ": " + exception.Message + "\n" + exception.StackTrace);
        public static void LogException(Exception exception, Object context) => LogException(exception);
        public static void Assert(bool condition) { if (!condition) Send(LogType.Assert, "Assertion failed"); }
        public static void Assert(bool condition, string message) { if (!condition) Send(LogType.Assert, message); }
    }

    public class Object
    {
        public string name { get; set; } = "";
        public HideFlags hideFlags { get; set; }
        internal bool Gone;
        public int GetInstanceID() => GetHashCode();
        public static void DestroyImmediate(Object target) { if (target is object) target.Gone = true; }
        public static void DestroyImmediate(Object target, bool allowDestroyingAssets) => DestroyImmediate(target);
        public static void Destroy(Object target) => DestroyImmediate(target);
        public static void DontDestroyOnLoad(Object target) { }
        public static bool operator ==(Object a, Object b) => ReferenceEquals(a, b) || (a is null || a.Gone) && (b is null || b.Gone);
        public static bool operator !=(Object a, Object b) => !(a == b);
        public static implicit operator bool(Object value) => value != null;
        public override bool Equals(object obj) => ReferenceEquals(this, obj);
        public override int GetHashCode() => base.GetHashCode();
    }

    [Flags] public enum HideFlags { None = 0, HideInHierarchy = 1, HideInInspector = 2, DontSaveInEditor = 4, NotEditable = 8, DontSaveInBuild = 16, DontUnloadUnusedAsset = 32, DontSave = 52, HideAndDontSave = 61 }

    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject => (T)Activator.CreateInstance(typeof(T));
        public static ScriptableObject CreateInstance(Type type) => (ScriptableObject)Activator.CreateInstance(type);
    }
    public class Component : Object { public GameObject gameObject; }
    public class Behaviour : Component { public bool enabled { get; set; } = true; }
    public class MonoBehaviour : Behaviour { }
    public class GameObject : Object
    {
        readonly List<Component> _components = new List<Component>();
        public GameObject() { }
        public GameObject(string name) => this.name = name;
        public T AddComponent<T>() where T : Component, new() { var made = new T { gameObject = this }; _components.Add(made); return made; }
        public T GetComponent<T>() where T : class => _components.OfType<T>().FirstOrDefault();
    }

    public class TextAsset : Object
    {
        readonly byte[] _bytes;
        public TextAsset() : this(Array.Empty<byte>()) { }
        public TextAsset(string text) : this(System.Text.Encoding.UTF8.GetBytes(text)) { }
        public TextAsset(byte[] bytes) => _bytes = bytes;
        public byte[] bytes => (byte[])_bytes.Clone();
        public string text => System.Text.Encoding.UTF8.GetString(_bytes);
        public Unity.Collections.NativeArray<T> GetData<T>() where T : struct => new Unity.Collections.NativeArray<byte>(_bytes, Unity.Collections.Allocator.Persistent).Reinterpret<T>(1);
    }

    public static class Application
    {
        public static string unityVersion => "7000.0.0-standin";
        public static string dataPath => StandIn.Paths.Assets;
        public static string persistentDataPath => Path.GetTempPath();
        public static string temporaryCachePath => Path.GetTempPath();
        public static bool isPlaying => false;
        public static bool isEditor => true;
        public static bool isBatchMode => true;
        public delegate void LogCallback(string condition, string stackTrace, LogType type);
        public static event LogCallback logMessageReceived;
        public static event LogCallback logMessageReceivedThreaded;
        internal static void Raise(LogType type, string text) { logMessageReceived?.Invoke(text, "", type); logMessageReceivedThreaded?.Invoke(text, "", type); }
    }

    public struct Hash128
    {
        ulong _a, _b;
        public Hash128(ulong a, ulong b) { _a = a; _b = b; }
        public static Hash128 Parse(string text) => new Hash128(Convert.ToUInt64(text.Substring(0, 16), 16), Convert.ToUInt64(text.Substring(16, 16), 16));
        public static Hash128 Compute(string text) => new Hash128((ulong)text.GetHashCode(), (ulong)text.Length);
        public override string ToString() => _a.ToString("x16") + _b.ToString("x16");
    }

    public struct Vector2 { public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; } }
    public struct Vector3 { public float x, y, z; public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; } }
    public struct Color { public float r, g, b, a; public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; } }

    [Serializable]
    public struct Keyframe
    {
        public float time, value, inTangent, outTangent;
        public Keyframe(float time, float value) { this.time = time; this.value = value; inTangent = 0; outTangent = 0; }
        public Keyframe(float time, float value, float inTangent, float outTangent) { this.time = time; this.value = value; this.inTangent = inTangent; this.outTangent = outTangent; }
    }

    [Serializable]
    public class AnimationCurve
    {
        public Keyframe[] keys { get; set; }
        public int length => keys.Length;
        public AnimationCurve(params Keyframe[] keys) => this.keys = keys;
        public static AnimationCurve Linear(float a, float b, float c, float d) { var slope = (d - b) / (c - a); return new AnimationCurve(new Keyframe(a, b, 0, slope), new Keyframe(c, d, slope, 0)); }
        public static AnimationCurve EaseInOut(float a, float b, float c, float d) => new AnimationCurve(new Keyframe(a, b), new Keyframe(c, d));
        public float Evaluate(float time)
        {
            if (keys.Length == 0) return 0;
            if (time <= keys[0].time) return keys[0].value;
            if (time >= keys[keys.Length - 1].time) return keys[keys.Length - 1].value;
            var i = 0;
            while (time > keys[i + 1].time) i++;
            var a = keys[i];
            var b = keys[i + 1];
            var dt = b.time - a.time;
            var t = (time - a.time) / dt;
            var t2 = t * t;
            var t3 = t2 * t;
            return (2 * t3 - 3 * t2 + 1) * a.value + (t3 - 2 * t2 + t) * a.outTangent * dt + (-2 * t3 + 3 * t2) * b.value + (t3 - t2) * b.inTangent * dt;
        }
    }

    public static class Mathf
    {
        public static float Abs(float v) => Math.Abs(v);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static float Min(float a, float b) => Math.Min(a, b);
        public static float Clamp01(float v) => Math.Clamp(v, 0f, 1f);
        public static int RoundToInt(float v) => (int)Math.Round(v);
        public static bool Approximately(float a, float b) => Math.Abs(b - a) < Math.Max(1E-06f * Math.Max(Math.Abs(a), Math.Abs(b)), float.Epsilon * 8);
    }

    [AttributeUsage(AttributeTargets.All)] public class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.All)] public class SerializeReference : Attribute { }
    [AttributeUsage(AttributeTargets.All)] public class HideInInspector : Attribute { }
    [AttributeUsage(AttributeTargets.All)] public class TooltipAttribute : Attribute { public TooltipAttribute(string text) { } }
    [AttributeUsage(AttributeTargets.All)] public class TextAreaAttribute : Attribute { public TextAreaAttribute() { } public TextAreaAttribute(int min, int max) { } }
    [AttributeUsage(AttributeTargets.All)] public class HeaderAttribute : Attribute { public HeaderAttribute(string text) { } }
    [AttributeUsage(AttributeTargets.All)] public class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } }
    [AttributeUsage(AttributeTargets.All)] public class MinAttribute : Attribute { public MinAttribute(float a) { } }
    [AttributeUsage(AttributeTargets.All)] public class AddComponentMenu : Attribute { public AddComponentMenu(string text) { } }
    [AttributeUsage(AttributeTargets.All)] public class ExecuteAlwaysAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.All)] public class DisallowMultipleComponent : Attribute { }
    [AttributeUsage(AttributeTargets.All)] public class CreateAssetMenuAttribute : Attribute { public string fileName, menuName; public int order; }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad, AfterAssembliesLoaded, BeforeSplashScreen, SubsystemRegistration }
    [AttributeUsage(AttributeTargets.Method)] public class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute() { } public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType type) { } }

    public static class Assemblies { public static class CurrentAssemblies { public static IEnumerable<System.Reflection.Assembly> GetLoadedAssemblies() => AppDomain.CurrentDomain.GetAssemblies(); } }
}

namespace UnityEngine.Assertions
{
    public static class Assert
    {
        public static void IsTrue(bool value, string message = null) { if (!value) throw new InvalidOperationException(message ?? "Assert.IsTrue failed"); }
        public static void IsFalse(bool value, string message = null) => IsTrue(!value, message);
        public static void AreEqual<T>(T a, T b, string message = null) => IsTrue(EqualityComparer<T>.Default.Equals(a, b), message);
    }
}

namespace UnityEngine.Scripting
{
    [AttributeUsage(AttributeTargets.All)] public class PreserveAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Assembly)] public class AlwaysLinkAssemblyAttribute : Attribute { }
}

namespace UnityEngine.Internal
{
    public static class TypeManagerV2
    {
        public struct Scope : IDisposable { public void Dispose() { } }
        public static Scope BeginRegistration(RuntimeTypeHandle type) => default;
        public static void RegisterComponentType(RuntimeTypeHandle type) => Unity.Entities.TypeManager.GetTypeIndex(Type.GetTypeFromHandle(type));
    }
}

namespace UnityEditor
{
    public static class AssetDatabase
    {
        public static T LoadAssetAtPath<T>(string path) where T : UnityEngine.Object
        {
            var file = StandIn.Paths.Resolve(path);
            if (file == null) return null;
            if (typeof(T) == typeof(UnityEngine.TextAsset)) return (T)(object)new UnityEngine.TextAsset(File.ReadAllBytes(file)) { name = Path.GetFileNameWithoutExtension(file) };
            throw new NotSupportedException("AssetDatabase.LoadAssetAtPath<" + typeof(T).Name + "> is not in the stand-in");
        }
        public static void Refresh() { }
        public static void ImportAsset(string path) { }
        public static string AssetPathToGUID(string path) => "";
    }
    public static class EditorApplication { public static void Exit(int code) => Environment.Exit(code); public static string applicationContentsPath => ""; }
    [AttributeUsage(AttributeTargets.Method)] public class MenuItem : Attribute { public MenuItem(string path) { } public MenuItem(string path, bool validate) { } public MenuItem(string path, bool validate, int priority) { } }
    [AttributeUsage(AttributeTargets.All)] public class InitializeOnLoadAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.All)] public class InitializeOnLoadMethodAttribute : Attribute { }
}

namespace UnityEngine.TestTools
{
    [AttributeUsage(AttributeTargets.Method)] public class UnityTestAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public class UnitySetUpAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public class UnityTearDownAttribute : Attribute { }
    public static class LogAssert
    {
        public static bool ignoreFailingMessages { get; set; }
        public static void Expect(LogType type, string message) => StandIn.Logs.Expected.Add((type, text => text == message, message));
        public static void Expect(LogType type, System.Text.RegularExpressions.Regex message) => StandIn.Logs.Expected.Add((type, text => message.IsMatch(text), message.ToString()));
        public static void NoUnexpectedReceived() { if (StandIn.Logs.Unexpected.Count != 0) throw new NUnit.Framework.AssertionException("Unhandled log message: " + StandIn.Logs.Unexpected[0]); }
    }
}

namespace StandIn
{
    public static class Logs
    {
        public static bool Loud;
        public static readonly List<(UnityEngine.LogType Type, Func<string, bool> Match, string Text)> Expected = new List<(UnityEngine.LogType, Func<string, bool>, string)>();
        public static readonly List<string> Unexpected = new List<string>();
        public static bool Offer(UnityEngine.LogType type, string text)
        {
            UnityEngine.Application.Raise(type, text);
            var at = Expected.FindIndex(e => e.Type == type && e.Match(text ?? ""));
            if (at >= 0) { Expected.RemoveAt(at); return true; }
            if (type != UnityEngine.LogType.Log && type != UnityEngine.LogType.Warning && !UnityEngine.TestTools.LogAssert.ignoreFailingMessages) Unexpected.Add("[" + type + "] " + text);
            return false;
        }
        public static void Reset() { Expected.Clear(); Unexpected.Clear(); UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false; }
    }

    public static class Paths
    {
        public static string Root = Environment.GetEnvironmentVariable("STANDIN_ROOT") ?? Directory.GetCurrentDirectory();
        public static string Assets => Environment.GetEnvironmentVariable("STANDIN_ASSETS") ?? Path.Combine(Path.GetTempPath(), "standin-assets");
        public static string Resolve(string path)
        {
            foreach (var candidate in new[] { path, Path.Combine(Root, path), path.StartsWith("Packages/", StringComparison.Ordinal) ? Path.Combine(Root, path.Substring(9)) : path })
                if (File.Exists(candidate)) return candidate;
            return null;
        }
    }
}
