using System.Collections;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace StandIn.Run;

sealed class Case
{
    public Type Fixture;
    public object[] FixtureArguments;
    public MethodInfo Method;
    public object[] Arguments;
    public string Name;
    public bool HasExpected;
    public object Expected;
    public string Ignored;
    public string Group => Fixture.FullName;
}

static class Program
{
    static int Main(string[] args)
    {
        var folder = Path.GetFullPath(args[1]);
        AssemblyLoadContext.Default.Resolving += (context, name) =>
        {
            var file = Path.Combine(folder, name.Name + ".dll");
            return File.Exists(file) ? context.LoadFromAssemblyPath(file) : null;
        };
        var loaded = Directory.GetFiles(folder, "*.dll").OrderBy(static f => f, StringComparer.Ordinal).Select(static f => AssemblyLoadContext.Default.LoadFromAssemblyPath(f)).ToArray();
        foreach (var assembly in loaded) RuntimeHelpers.RunModuleConstructor(assembly.ManifestModule.ModuleHandle);
        return args[0] switch
        {
            "work" => Work(loaded, args[2].Split(',')),
            "call" => Call(loaded, args[2], args.Skip(3).ToArray()),
            _ => Lead(folder, loaded, args),
        };
    }

    static int Call(Assembly[] loaded, string target, string[] rest)
    {
        StandIn.Logs.Loud = true;
        var dot = target.LastIndexOf('.');
        var type = loaded.Select(a => a.GetType(target.Substring(0, dot))).First(static t => t != null);
        var method = type.GetMethod(target.Substring(dot + 1), BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        try { method.Invoke(null, method.GetParameters().Length == 0 ? null : new object[] { rest }); return 0; }
        catch (TargetInvocationException e) { Console.WriteLine(e.InnerException); return 1; }
    }

    static List<Case> Cases(Assembly[] loaded, string[] names)
    {
        var cases = new List<Case>();
        foreach (var assembly in loaded.Where(a => names.Contains(a.GetName().Name)))
            foreach (var type in assembly.GetTypes().OrderBy(static t => t.FullName, StringComparer.Ordinal))
            {
                if (type.IsAbstract || type.ContainsGenericParameters) continue;
                var fixtures = type.GetCustomAttributes<TestFixtureAttribute>().Where(static f => f.Arguments.Length != 0).Select(static f => f.Arguments).ToList();
                if (fixtures.Count == 0) fixtures.Add(Array.Empty<object>());
                foreach (var fixture in fixtures)
                    foreach (var method in type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public).OrderBy(static m => m.MetadataToken))
                        cases.AddRange(Of(type, fixture, method));
            }
        return cases;
    }

    static IEnumerable<Case> Of(Type type, object[] fixture, MethodInfo method)
    {
        var tests = method.GetCustomAttributes<TestCaseAttribute>().ToArray();
        var sources = method.GetCustomAttributes<TestCaseSourceAttribute>().ToArray();
        var plain = method.IsDefined(typeof(TestAttribute)) || method.IsDefined(typeof(UnityEngine.TestTools.UnityTestAttribute));
        if (tests.Length == 0 && sources.Length == 0 && !plain) yield break;
        var ignored = method.GetCustomAttribute<IgnoreAttribute>()?.Reason ?? type.GetCustomAttribute<IgnoreAttribute>()?.Reason ?? (method.IsDefined(typeof(ExplicitAttribute)) || type.IsDefined(typeof(ExplicitAttribute)) ? "explicit" : null);
        var prefix = type.FullName + (fixture.Length == 0 ? "" : "(" + string.Join(",", fixture.Select(Show)) + ")") + "." + method.Name;
        Case Make(object[] arguments, string name = null) => new Case { Fixture = type, FixtureArguments = fixture, Method = method, Arguments = arguments, Ignored = ignored, Name = name != null ? type.FullName + "." + name : prefix + (arguments.Length == 0 ? "" : "(" + string.Join(",", arguments.Select(Show)) + ")") };
        foreach (var test in tests)
        {
            var made = Make(Fit(method, test.Arguments), test.TestName);
            made.HasExpected = test.HasExpected;
            made.Expected = test.ExpectedResult;
            if (test.Ignore != null || test.Explicit) made.Ignored = test.Ignore ?? "explicit";
            yield return made;
        }
        foreach (var source in sources)
            foreach (var item in Source(source.SourceType ?? type, source.SourceName))
            {
                var data = item as TestCaseData ?? new TestCaseData(item as object[] ?? new[] { item });
                var made = Make(Fit(method, data.Arguments), data.Name);
                made.HasExpected = data.HasExpected;
                made.Expected = data.Expected;
                yield return made;
            }
        if (tests.Length != 0 || sources.Length != 0) yield break;
        var parameters = method.GetParameters();
        var rows = new List<object[]> { Array.Empty<object>() };
        foreach (var parameter in parameters)
        {
            var values = Values(type, parameter);
            rows = rows.SelectMany(row => values.Select(value => row.Append(value).ToArray())).ToList();
        }
        foreach (var row in rows) yield return Make(row);
    }

    static object[] Values(Type owner, ParameterInfo parameter)
    {
        var type = parameter.ParameterType;
        var values = parameter.GetCustomAttribute<ValuesAttribute>();
        var source = parameter.GetCustomAttribute<ValueSourceAttribute>();
        var items = values != null ? values.Values : source != null ? Source(source.SourceType ?? owner, source.SourceName).Cast<object>().ToArray() : throw new InvalidOperationException(parameter.Member + ": no values for " + parameter.Name);
        if (items.Length == 0 && type == typeof(bool)) items = new object[] { true, false };
        if (items.Length == 0 && type.IsEnum) items = Enum.GetValues(type).Cast<object>().ToArray();
        return items.Select(v => Convert(v, type)).ToArray();
    }

    static IEnumerable Source(Type type, string name)
    {
        const BindingFlags all = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;
        if (name == null) return (IEnumerable)Activator.CreateInstance(type);
        var method = type.GetMethod(name, all);
        if (method != null) return (IEnumerable)method.Invoke(method.IsStatic ? null : Activator.CreateInstance(type), null);
        var property = type.GetProperty(name, all);
        if (property != null) return (IEnumerable)property.GetValue(property.GetMethod.IsStatic ? null : Activator.CreateInstance(type));
        var field = type.GetField(name, all);
        return (IEnumerable)field.GetValue(field.IsStatic ? null : Activator.CreateInstance(type));
    }

    static object[] Fit(MethodInfo method, object[] arguments)
    {
        var parameters = method.GetParameters();
        if (parameters.Length == 1 && parameters[0].ParameterType.IsArray && (arguments.Length != 1 || arguments[0] is not Array)) return new object[] { Converted(arguments, parameters[0].ParameterType.GetElementType()) };
        var result = new object[parameters.Length];
        for (var i = 0; i < result.Length; i++) result[i] = i < arguments.Length ? Convert(arguments[i], parameters[i].ParameterType) : parameters[i].DefaultValue;
        return result;
    }

    static Array Converted(object[] values, Type element)
    {
        var array = Array.CreateInstance(element, values.Length);
        for (var i = 0; i < values.Length; i++) array.SetValue(Convert(values[i], element), i);
        return array;
    }

    static object Convert(object value, Type type)
    {
        if (value == null || type.IsInstanceOfType(value)) return value;
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type.IsEnum) return Enum.ToObject(type, value);
        return value is IConvertible && typeof(IConvertible).IsAssignableFrom(type) ? System.Convert.ChangeType(value, type, System.Globalization.CultureInfo.InvariantCulture) : value;
    }

    static string Show(object value) => value switch
    {
        null => "null",
        string s => "\"" + s + "\"",
        char c => "'" + c + "'",
        Array a => "[" + string.Join(",", a.Cast<object>().Select(Show)) + "]",
        ulong u => u + "UL",
        long l => l + "L",
        float f => f.ToString("R") + "f",
        double d => d.ToString("R") + "d",
        _ => value.ToString(),
    };

    static MethodInfo[] Marked<T>(Type type) where T : Attribute
    {
        var chain = new List<Type>();
        for (var at = type; at != null && at != typeof(object); at = at.BaseType) chain.Insert(0, at);
        return chain.SelectMany(static t => t.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Where(static m => m.IsDefined(typeof(T), false))).ToArray();
    }

    static object Invoke(MethodInfo method, object target, object[] arguments)
    {
        var result = method.Invoke(target, BindingFlags.DoNotWrapExceptions, null, arguments, null);
        if (result is IEnumerator steps) while (steps.MoveNext()) { }
        if (result is Task task) task.GetAwaiter().GetResult();
        return result;
    }

    static int Work(Assembly[] loaded, string[] names)
    {
        var cases = Cases(loaded, names);
        var real = Console.Out;
        object fixture = null;
        string group = null;
        Exception broken = null;
        Case last = null;
        void Leave()
        {
            if (fixture != null)
                foreach (var method in Marked<OneTimeTearDownAttribute>(last.Fixture))
                    try { Invoke(method, fixture, null); } catch (Exception e) { real.WriteLine("note OneTimeTearDown: " + e.Message.Replace('\n', ' ')); }
            fixture = null;
        }
        while (Console.In.ReadLine() is { } line)
        {
            var test = cases[int.Parse(line)];
            var text = new StringWriter();
            Console.SetOut(text);
            var watch = Stopwatch.StartNew();
            var state = "pass";
            string message = null;
            StandIn.Logs.Reset();
            try
            {
                if (group != test.Group)
                {
                    Leave();
                    group = test.Group;
                    broken = null;
                    try
                    {
                        fixture = Activator.CreateInstance(test.Fixture, test.FixtureArguments);
                        foreach (var method in Marked<OneTimeSetUpAttribute>(test.Fixture)) Invoke(method, fixture, null);
                    }
                    catch (Exception e) { broken = e; }
                    watch.Restart();
                }
                last = test;
                TestContext.CurrentContext.Test.Name = test.Name;
                TestContext.CurrentContext.Test.FullName = test.Name;
                TestContext.CurrentContext.Test.MethodName = test.Method.Name;
                if (broken != null) throw new InvalidOperationException("OneTimeSetUp failed: " + broken, broken);
                Exception failure = null;
                try
                {
                    foreach (var method in Marked<SetUpAttribute>(test.Fixture)) Invoke(method, fixture, null);
                    var result = Invoke(test.Method, fixture, test.Arguments);
                    if (test.HasExpected) Assert.AreEqual(test.Expected, result);
                }
                catch (Exception e) { failure = e; }
                foreach (var method in Marked<TearDownAttribute>(test.Fixture).Reverse())
                    try { Invoke(method, fixture, null); } catch (Exception e) { failure ??= e; }
                if (failure != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(failure);
                if (StandIn.Logs.Unexpected.Count != 0) throw new AssertionException("Unhandled log message: " + Clean(StandIn.Logs.Unexpected[0]));
                if (StandIn.Logs.Expected.Count != 0) throw new AssertionException("Expected log did not appear: [" + StandIn.Logs.Expected[0].Type + "] " + StandIn.Logs.Expected[0].Text);
            }
            catch (SuccessException) { }
            catch (IgnoreException e) { state = "skip"; message = e.Message; }
            catch (InconclusiveException e) { state = "skip"; message = "inconclusive: " + e.Message; }
            catch (AssertionException e) { state = "fail"; message = e.Message + "\n" + Trace(e); }
            catch (Exception e) { state = "fail"; message = e.GetType().Name + ": " + e.Message + "\n" + Trace(e); }
            if (state == "fail" && StandIn.Logs.Unexpected.Count != 0 && !message.StartsWith("Unhandled log")) message = "logged before it failed: " + Clean(StandIn.Logs.Unexpected[0]) + "\n" + message;
            Console.SetOut(real);
            real.WriteLine("done " + line + " " + state + " " + watch.ElapsedMilliseconds + " " + B(message) + " " + B(text.ToString()));
            real.Flush();
        }
        Leave();
        if (Environment.GetEnvironmentVariable("STANDIN_LEAKS") == "1")
        {
            GC.Collect();
            foreach (var site in StandIn.Heap.Outstanding().GroupBy(static s => string.Join("\n", s.Split('\n').Where(static l => !l.Contains("StandIn.Heap") && l.Contains(" in ")).Take(6)))) real.WriteLine("leak " + B(site.Count() + " x " + site.First().Split('\n')[0] + "\n" + site.Key));
        }
        return 0;
    }

    static string Trace(Exception e) => Clean(e.StackTrace ?? "");
    static string Clean(string text) => string.Join("\n", text.Split('\n').Where(static l => !l.Contains("--- End of stack trace") && !l.Contains("System.RuntimeMethodHandle") && !l.Contains("StandIn.Unity") && !l.Contains("Unity.Entities.SystemRecord") && !l.Contains("Unity.Entities.IJobChunk.Execute(")).Where(static l => !l.Contains("NUnit.Framework.") && !l.Contains("StandIn.Run.") && !l.Contains("System.Reflection.") && !l.Contains("InvokeStub_")).Take(14).Select(static l => (l.StartsWith("   at ") ? "    " : "") + Regex.Replace(l.Trim(), @" in /\S*/(com\.tl\.unity|standin)/", " in ")));
    static string B(string text) => string.IsNullOrEmpty(text) ? "-" : System.Convert.ToBase64String(Encoding.UTF8.GetBytes(text));
    static string U(string text) => text == "-" ? "" : Encoding.UTF8.GetString(System.Convert.FromBase64String(text));

    sealed class Worker
    {
        public Process Process;
        public int Test = -1;
        public string Group;
        public DateTime Started;
        public readonly StringBuilder Errors = new();
    }

    static int Lead(string folder, Assembly[] loaded, string[] args)
    {
        var names = args[2].Split(',');
        var filter = args.Length > 3 && args[3] != "-v" && !args[3].StartsWith("--") ? args[3] : "";
        var verbose = args.Contains("-v") || args.Contains("--verbose");
        var jobs = Math.Max(1, int.TryParse(Environment.GetEnvironmentVariable("STANDIN_JOBS"), out var n) ? n : Environment.ProcessorCount);
        var limit = TimeSpan.FromSeconds(int.TryParse(Environment.GetEnvironmentVariable("STANDIN_TIMEOUT"), out var s) ? s : 180);
        var cases = Cases(loaded, names);
        Func<string, bool> matches = filter.Length == 0 ? static _ => true : filter.StartsWith('/') ? new Regex(filter.Trim('/'), RegexOptions.IgnoreCase).IsMatch : name => name.Contains(filter, StringComparison.OrdinalIgnoreCase);
        var chosen = Enumerable.Range(0, cases.Count).Where(i => matches(cases[i].Name)).ToList();
        if (args.Contains("--list"))
        {
            foreach (var i in chosen) Console.WriteLine(cases[i].Name);
            return 0;
        }
        var watch = Stopwatch.StartNew();
        var results = new Dictionary<int, (string State, long Ms, string Message)>();
        var burst = File.Exists(Path.Combine(AppContext.BaseDirectory, "needs-burst.txt")) && Environment.GetEnvironmentVariable("STANDIN_ALL") != "1" ? File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "needs-burst.txt")).Where(static l => l.Length != 0).ToArray() : Array.Empty<string>();
        foreach (var test in cases) if (test.Ignored == null && burst.Any(b => test.Name.StartsWith(b, StringComparison.Ordinal))) test.Ignored = "needs Burst itself";
        foreach (var i in chosen.Where(i => cases[i].Ignored != null)) results[i] = ("skip", 0, cases[i].Ignored);
        var waiting = new LinkedList<int>(chosen.Where(i => cases[i].Ignored == null));
        var total = waiting.Count;
        var gate = new object();
        var workers = new List<Worker>();
        var leaks = new List<string>();
        var finished = new ManualResetEventSlim(total == 0);
        void Give(Worker worker)
        {
            if (waiting.Count == 0)
            {
                worker.Test = -1;
                try { worker.Process.StandardInput.Close(); } catch (IOException) { }
                return;
            }
            var node = waiting.First;
            for (var at = waiting.First; at != null; at = at.Next)
                if (cases[at.Value].Group == worker.Group) { node = at; break; }
            if (cases[node.Value].Group != worker.Group)
            {
                var busy = workers.Where(static w => w.Test >= 0).Select(static w => w.Group).ToHashSet();
                for (var at = waiting.First; at != null; at = at.Next)
                    if (!busy.Contains(cases[at.Value].Group)) { node = at; break; }
            }
            waiting.Remove(node);
            worker.Test = node.Value;
            worker.Group = cases[node.Value].Group;
            worker.Started = DateTime.UtcNow;
            worker.Process.StandardInput.WriteLine(node.Value);
            worker.Process.StandardInput.Flush();
        }
        void Finish(int test, string state, long ms, string message, string output)
        {
            results[test] = (state, ms, message);
            var mark = state switch { "pass" => "pass", "skip" => "skip", _ => "FAIL" };
            if (state != "pass" || verbose || total <= 40) Console.WriteLine(mark + "  " + cases[test].Name + "  " + ms + " ms");
            if (state != "pass" && message.Length != 0) Console.WriteLine(Indent(message));
            if ((state != "pass" || verbose) && output.Length != 0) Console.WriteLine(Indent("output:\n" + (output.Length > 6000 ? output.Substring(0, 6000) + "..." : output.TrimEnd())));
            if (results.Count == chosen.Count) finished.Set();
        }
        void Start()
        {
            var info = new ProcessStartInfo(Environment.ProcessPath) { RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
            info.ArgumentList.Add(typeof(Program).Assembly.Location);
            info.ArgumentList.Add("work");
            info.ArgumentList.Add(folder);
            info.ArgumentList.Add(args[2]);
            var worker = new Worker { Process = Process.Start(info) };
            workers.Add(worker);
            worker.Process.ErrorDataReceived += (_, e) => { if (e.Data != null) lock (worker.Errors) if (worker.Errors.Length < 20000) worker.Errors.AppendLine(e.Data); };
            worker.Process.BeginErrorReadLine();
            new Thread(() =>
            {
                while (worker.Process.StandardOutput.ReadLine() is { } line)
                {
                    if (line.StartsWith("leak ")) { lock (gate) leaks.Add(U(line.Substring(5))); continue; }
                    if (!line.StartsWith("done ")) { if (line.Length != 0) Console.WriteLine(line); continue; }
                    var parts = line.Split(' ');
                    lock (gate)
                    {
                        Finish(int.Parse(parts[1]), parts[2], long.Parse(parts[3]), U(parts[4]), U(parts[5]));
                        Give(worker);
                    }
                }
                worker.Process.WaitForExit();
                lock (gate)
                {
                    if (worker.Test < 0) return;
                    var test = worker.Test;
                    worker.Test = -1;
                    Finish(test, "fail", (long)(DateTime.UtcNow - worker.Started).TotalMilliseconds, (worker.Group == null ? "timed out or killed" : "the process died (exit code " + worker.Process.ExitCode + ")") + "\n" + worker.Errors, "");
                    if (waiting.Count != 0) Start();
                }
            }) { IsBackground = true }.Start();
            Give(worker);
        }
        lock (gate) for (var i = 0; i < Math.Min(jobs, total); i++) Start();
        while (!finished.Wait(1000))
            lock (gate)
                foreach (var worker in workers)
                    if (worker.Test >= 0 && DateTime.UtcNow - worker.Started > limit)
                    {
                        worker.Group = null;
                        try { worker.Process.Kill(); } catch (InvalidOperationException) { }
                    }
        foreach (var worker in workers) if (!worker.Process.WaitForExit(20000)) worker.Process.Kill();
        Thread.Sleep(leaks.Count == 0 && Environment.GetEnvironmentVariable("STANDIN_LEAKS") == "1" ? 500 : 0);
        foreach (var site in leaks.GroupBy(static l => string.Join("\n", l.Split('\n').Skip(1).Take(3).Select(static f => f.Trim()))).OrderByDescending(static g => g.Count()).Take(25))
            Console.WriteLine("leak: " + site.Sum(static l => int.Parse(l.Split(' ')[0])) + " blocks, first: " + Regex.Replace(site.First(), @" in /\S*/(com\.tl\.unity|standin)/", " in "));
        if (Environment.GetEnvironmentVariable("STANDIN_LEAKS") == "1" && leaks.Count == 0) Console.WriteLine("no leaks: every Persistent and TempJob block was freed");
        var failed = results.Where(static r => r.Value.State == "fail").Select(r => cases[r.Key].Name).OrderBy(static x => x, StringComparer.Ordinal).ToArray();
        Console.WriteLine();
        foreach (var part in results.GroupBy(r => cases[r.Key].Group).OrderBy(static g => g.Key, StringComparer.Ordinal))
            Console.WriteLine("  " + part.Key + ": " + part.Count(static r => r.Value.State == "pass") + " passed, " + part.Count(static r => r.Value.State == "fail") + " failed" + (part.Any(static r => r.Value.State == "skip") ? ", " + part.Count(static r => r.Value.State == "skip") + " skipped" : "") + ", " + (part.Sum(static r => r.Value.Ms) / 1000.0).ToString("F1") + " s");
        if (verbose) foreach (var slow in results.OrderByDescending(static r => r.Value.Ms).Take(8)) Console.WriteLine("  slow: " + cases[slow.Key].Name + " " + slow.Value.Ms + " ms");
        foreach (var name in failed) Console.WriteLine("  failed: " + name);
        Console.WriteLine((failed.Length == 0 ? "PASS" : "FAIL") + ": " + results.Count(static r => r.Value.State == "pass") + " passed, " + failed.Length + " failed, " + results.Count(static r => r.Value.State == "skip") + " skipped of " + chosen.Count + " in " + watch.Elapsed.TotalSeconds.ToString("F1") + " s");
        return failed.Length == 0 && chosen.Count != 0 ? 0 : 1;
    }

    static string Indent(string text) => "      " + text.TrimEnd().Replace("\n", "\n      ");
}
