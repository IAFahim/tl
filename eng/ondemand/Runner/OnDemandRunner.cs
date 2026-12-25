using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs.LowLevel.Unsafe;
using UnityEngine;

namespace OnDemandHost
{
    public sealed unsafe class OnDemandRunner : MonoBehaviour
    {
        int _failures;
        int* _managed;

        static void Say(string text) => Debug.Log("ONDEMAND " + text);

        IEnumerator Start()
        {
            Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
            Application.runInBackground = true;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            _managed = (int*)UnsafeUtility.Malloc(sizeof(int), 4, Allocator.Persistent);
            *_managed = 0;
            Say("HOST unity=" + Application.unityVersion + " backend=" + Backend + " workers=" + JobsUtility.JobWorkerCount + " machine=" + SystemInfo.processorType + " device=" + SystemInfo.deviceModel + " build=" + Resources.Load<TextAsset>("build").text.Trim());
            yield return null;
            var hosts = new (string Name, Host Host)[] { ("burst", new JobHost(false, _managed)), ("burst-workers", new JobHost(true, _managed)), ("managed", new TableHost()) };
            foreach (var (name, host) in hosts)
            {
                Guarded(name, () => Check(name, host));
                yield return null;
            }
            if (*_managed != 0) Fail("Burst did not compile the jobs: " + *_managed + " ran as C#");
            var shapes = Argument("shapes", Application.isMobilePlatform ? "10000x40,100000x4" : Speed.Shapes);
            var library = Resources.Load<TextAsset>("speed").bytes;
            foreach (var shape in shapes.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                Guarded(shape, () => Speed.Measure(library, shape, hosts, Say));
                yield return null;
            }
            Say("RESULT " + (_failures == 0 ? "PASS" : "FAIL " + _failures));
            Application.Quit(_failures == 0 ? 0 : 3);
        }

        static string Argument(string name, string otherwise)
        {
            var arguments = Environment.GetCommandLineArgs();
            var at = Array.IndexOf(arguments, "-" + name);
            return at >= 0 && at + 1 < arguments.Length ? arguments[at + 1] : otherwise;
        }

        void Guarded(string name, Action work)
        {
            try
            {
                work();
            }
            catch (Exception exception)
            {
                Fail(name + ": " + exception);
            }
        }

        void Fail(string text)
        {
            _failures++;
            Say("FAILED " + text);
        }

        void Check(string name, Host host)
        {
            var expected = Resources.Load<TextAsset>("expected").text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            var lines = new List<string>();
            foreach (var game in Resources.Load<TextAsset>("games").text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = game.Split(' ');
                lines.AddRange(Game.Run(parts[0], Resources.Load<TextAsset>("game-" + parts[0]).bytes, int.Parse(parts[1]), int.Parse(parts[2]), int.Parse(parts[3]), host));
            }
            var same = lines.Where((line, i) => i < expected.Length && line == expected[i]).Count();
            Say("CHECK " + name + " " + same + " of " + expected.Length + " states same as .NET");
            if (same == expected.Length && lines.Count == expected.Length) return;
            for (var i = 0; i < lines.Count; i++)
                if (i >= expected.Length || lines[i] != expected[i])
                {
                    Fail(name + " got " + lines[i] + " instead of " + (i < expected.Length ? expected[i] : "nothing"));
                    break;
                }
        }

#if ENABLE_IL2CPP
        const string Backend = "IL2CPP";
#else
        const string Backend = "managed";
#endif
    }
}
