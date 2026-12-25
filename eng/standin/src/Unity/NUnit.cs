using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework.Constraints;

namespace NUnit.Framework
{
    public class ResultStateException : Exception { public ResultStateException(string message) : base(message) { } }
    public class AssertionException : ResultStateException { public AssertionException(string message) : base(message) { } }
    public class InconclusiveException : ResultStateException { public InconclusiveException(string message) : base(message) { } }
    public class IgnoreException : ResultStateException { public IgnoreException(string message) : base(message) { } }
    public class SuccessException : ResultStateException { public SuccessException(string message) : base(message) { } }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)] public class TestFixtureAttribute : Attribute { public object[] Arguments; public string Category { get; set; } public TestFixtureAttribute(params object[] arguments) => Arguments = arguments; }
    [AttributeUsage(AttributeTargets.Class)] public class SetUpFixtureAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public class TestAttribute : Attribute { public string Description { get; set; } public object ExpectedResult { get; set; } }
    [AttributeUsage(AttributeTargets.Method)] public class TheoryAttribute : TestAttribute { }
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public class TestCaseAttribute : Attribute
    {
        public object[] Arguments;
        public TestCaseAttribute(params object[] arguments) => Arguments = arguments ?? new object[] { null };
        public TestCaseAttribute(object a) => Arguments = new[] { a };
        public TestCaseAttribute(object a, object b) => Arguments = new[] { a, b };
        public TestCaseAttribute(object a, object b, object c) => Arguments = new[] { a, b, c };
        object _expected;
        public object ExpectedResult { get => _expected; set { _expected = value; HasExpected = true; } }
        public bool HasExpected;
        public string TestName { get; set; }
        public string Ignore { get; set; }
        public string Reason { get; set; }
        public bool Explicit { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
    }
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public class TestCaseSourceAttribute : Attribute
    {
        public string SourceName;
        public Type SourceType;
        public TestCaseSourceAttribute(string name) => SourceName = name;
        public TestCaseSourceAttribute(Type type, string name) { SourceType = type; SourceName = name; }
        public TestCaseSourceAttribute(Type type) => SourceType = type;
    }
    public class TestCaseData
    {
        public object[] Arguments;
        public string Name;
        public object Expected;
        public bool HasExpected;
        public TestCaseData(params object[] arguments) => Arguments = arguments;
        public TestCaseData SetName(string name) { Name = name; return this; }
        public TestCaseData Returns(object value) { Expected = value; HasExpected = true; return this; }
        public TestCaseData SetDescription(string text) => this;
        public TestCaseData SetCategory(string text) => this;
    }
    [AttributeUsage(AttributeTargets.Parameter)] public class ValuesAttribute : Attribute { public object[] Values; public ValuesAttribute(params object[] values) => Values = values; }
    [AttributeUsage(AttributeTargets.Parameter)] public class ValueSourceAttribute : Attribute { public string SourceName; public Type SourceType; public ValueSourceAttribute(string name) => SourceName = name; public ValueSourceAttribute(Type type, string name) { SourceType = type; SourceName = name; } }
    [AttributeUsage(AttributeTargets.Parameter)]
    public class RangeAttribute : ValuesAttribute
    {
        public RangeAttribute(int from, int to) : this(from, to, 1) { }
        public RangeAttribute(int from, int to, int step) => Values = Enumerable.Range(0, (to - from) / step + 1).Select(i => (object)(from + i * step)).ToArray();
    }
    [AttributeUsage(AttributeTargets.Method)] public class SetUpAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public class TearDownAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public class OneTimeSetUpAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public class OneTimeTearDownAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.All)] public class IgnoreAttribute : Attribute { public string Reason; public IgnoreAttribute(string reason) => Reason = reason; }
    [AttributeUsage(AttributeTargets.All)] public class ExplicitAttribute : Attribute { public ExplicitAttribute() { } public ExplicitAttribute(string reason) { } }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class CategoryAttribute : Attribute { public string Name; public CategoryAttribute(string name) => Name = name; }
    [AttributeUsage(AttributeTargets.All)] public class DescriptionAttribute : Attribute { public DescriptionAttribute(string text) { } }
    [AttributeUsage(AttributeTargets.Method)] public class TimeoutAttribute : Attribute { public TimeoutAttribute(int ms) { } }
    [AttributeUsage(AttributeTargets.Method)] public class MaxTimeAttribute : Attribute { public MaxTimeAttribute(int ms) { } }
    [AttributeUsage(AttributeTargets.Method)] public class OrderAttribute : Attribute { public int Order; public OrderAttribute(int order) => Order = order; }
    [AttributeUsage(AttributeTargets.Method)] public class RepeatAttribute : Attribute { public int Count; public RepeatAttribute(int count) => Count = count; }
    [AttributeUsage(AttributeTargets.All)] public class NonParallelizableAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.All)] public class ParallelizableAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public class CombinatorialAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public class SequentialAttribute : Attribute { }

    public delegate void TestDelegate();

    public class TestContext
    {
        public static TestContext CurrentContext { get; } = new TestContext();
        public static TextWriter Out => Console.Out;
        public static TextWriter Error => Console.Error;
        public static TextWriter Progress => Console.Out;
        public TestInfo Test { get; } = new TestInfo();
        public string WorkDirectory => Directory.GetCurrentDirectory();
        public string TestDirectory => AppContext.BaseDirectory;
        public sealed class TestInfo { public string Name { get; set; } public string FullName { get; set; } public string MethodName { get; set; } }
        public static void WriteLine(string text) => Console.WriteLine(text);
        public static void WriteLine(object value) => Console.WriteLine(value);
        public static void WriteLine(string format, params object[] args) => Console.WriteLine(format, args);
        public static void Write(string text) => Console.Write(text);
    }

    public static class Same
    {
        static bool Number(object o) => o is sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal;
        static bool Real(object o) => o is float or double;
        public static bool Of(object a, object b, double tolerance = 0)
        {
            if (a == null || b == null) return a == null && b == null;
            if (ReferenceEquals(a, b)) return true;
            if (Number(a) && Number(b))
            {
                if (Real(a) || Real(b))
                {
                    if (a is float x && b is float y && tolerance == 0) return x.Equals(y) || x == y;
                    var p = Convert.ToDouble(a);
                    var q = Convert.ToDouble(b);
                    return p.Equals(q) || p == q || Math.Abs(p - q) <= tolerance;
                }
                var c = Convert.ToDecimal(a);
                var d = Convert.ToDecimal(b);
                return c == d || tolerance != 0 && Math.Abs((double)(c - d)) <= tolerance;
            }
            if (a is string s && b is string t) return s == t;
            if (a is Array l && b is Array r && (l.Rank != r.Rank || l.Length != r.Length)) return false;
            if (a is IEnumerable e && b is IEnumerable f && !(a is string) && !(b is string)) return First(e, f, tolerance) < 0;
            return a.Equals(b) || b.Equals(a);
        }
        public static int First(IEnumerable a, IEnumerable b, double tolerance = 0)
        {
            var i = a.GetEnumerator();
            var j = b.GetEnumerator();
            for (var at = 0; ; at++)
            {
                var x = i.MoveNext();
                var y = j.MoveNext();
                if (!x && !y) return -1;
                if (x != y || !Of(i.Current, j.Current, tolerance)) return at;
            }
        }
        public static int Compare(object a, object b)
        {
            if (Number(a) && Number(b)) return Real(a) || Real(b) ? Convert.ToDouble(a).CompareTo(Convert.ToDouble(b)) : Convert.ToDecimal(a).CompareTo(Convert.ToDecimal(b));
            return ((IComparable)a).CompareTo(b);
        }
        public static string Show(object value)
        {
            switch (value)
            {
                case null: return "null";
                case string s: return "\"" + s + "\"";
                case float f: return f.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "f";
                case double d: return d.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "d";
                case IEnumerable e:
                    var items = e.Cast<object>().Take(11).Select(Show).ToList();
                    return "< " + string.Join(", ", items.Take(10)) + (items.Count > 10 ? "..." : "") + " >";
                default: return value.ToString();
            }
        }
    }

    public static class Assert
    {
        static string Tell(string message, object[] args) => string.IsNullOrEmpty(message) ? "" : "  " + (args != null && args.Length != 0 ? string.Format(message, args) : message) + "\n";
        static void Fault(string expected, string actual, string message, object[] args) => throw new AssertionException(Tell(message, args) + "  Expected: " + expected + "\n  But was:  " + actual);
        public static void AreEqual(object expected, object actual, string message = null, params object[] args)
        {
            if (Same.Of(expected, actual)) return;
            if (expected is IEnumerable a && actual is IEnumerable b && !(expected is string)) Fault(Same.Show(expected), Same.Show(actual) + " (first difference at index " + Same.First(a, b) + ")", message, args);
            Fault(Same.Show(expected), Same.Show(actual), message, args);
        }
        public static void AreEqual(int expected, int actual, string message = null, params object[] args) { if (expected != actual) Fault(expected.ToString(), actual.ToString(), message, args); }
        public static void AreEqual(double expected, double actual, double delta, string message = null, params object[] args) { if (!Same.Of(expected, actual, delta)) Fault(expected + " +/- " + delta, actual.ToString("R"), message, args); }
        public static void AreEqual(float expected, float actual, float delta, string message = null, params object[] args) { if (!Same.Of((double)expected, (double)actual, delta)) Fault(expected + " +/- " + delta, actual.ToString("R"), message, args); }
        public static void AreNotEqual(object expected, object actual, string message = null, params object[] args) { if (Same.Of(expected, actual)) Fault("not equal to " + Same.Show(expected), Same.Show(actual), message, args); }
        public static void AreSame(object expected, object actual, string message = null, params object[] args) { if (!ReferenceEquals(expected, actual)) Fault("same as " + Same.Show(expected), Same.Show(actual), message, args); }
        public static void AreNotSame(object expected, object actual, string message = null, params object[] args) { if (ReferenceEquals(expected, actual)) Fault("not same as " + Same.Show(expected), Same.Show(actual), message, args); }
        public static void IsTrue(bool condition, string message = null, params object[] args) { if (!condition) Fault("True", "False", message, args); }
        public static void True(bool condition, string message = null, params object[] args) => IsTrue(condition, message, args);
        public static void IsFalse(bool condition, string message = null, params object[] args) { if (condition) Fault("False", "True", message, args); }
        public static void False(bool condition, string message = null, params object[] args) => IsFalse(condition, message, args);
        public static void IsNull(object value, string message = null, params object[] args) { if (value is UnityEngine.Object o ? o != null : value != null) Fault("null", Same.Show(value), message, args); }
        public static void Null(object value, string message = null, params object[] args) => IsNull(value, message, args);
        public static void IsNotNull(object value, string message = null, params object[] args) { if (value is UnityEngine.Object o ? o == null : value == null) Fault("not null", "null", message, args); }
        public static void NotNull(object value, string message = null, params object[] args) => IsNotNull(value, message, args);
        public static void IsEmpty(IEnumerable value, string message = null, params object[] args) { if (value.GetEnumerator().MoveNext()) Fault("<empty>", Same.Show(value), message, args); }
        public static void IsNotEmpty(IEnumerable value, string message = null, params object[] args) { if (!value.GetEnumerator().MoveNext()) Fault("not <empty>", "<empty>", message, args); }
        public static void IsInstanceOf<T>(object value, string message = null, params object[] args) { if (!(value is T)) Fault("instance of " + typeof(T), value?.GetType().ToString() ?? "null", message, args); }
        public static void IsInstanceOf(Type type, object value, string message = null, params object[] args) { if (!type.IsInstanceOfType(value)) Fault("instance of " + type, value?.GetType().ToString() ?? "null", message, args); }
        public static void Greater(IComparable a, IComparable b, string message = null, params object[] args) { if (Same.Compare(a, b) <= 0) Fault("greater than " + Same.Show(b), Same.Show(a), message, args); }
        public static void GreaterOrEqual(IComparable a, IComparable b, string message = null, params object[] args) { if (Same.Compare(a, b) < 0) Fault("greater than or equal to " + Same.Show(b), Same.Show(a), message, args); }
        public static void Less(IComparable a, IComparable b, string message = null, params object[] args) { if (Same.Compare(a, b) >= 0) Fault("less than " + Same.Show(b), Same.Show(a), message, args); }
        public static void LessOrEqual(IComparable a, IComparable b, string message = null, params object[] args) { if (Same.Compare(a, b) > 0) Fault("less than or equal to " + Same.Show(b), Same.Show(a), message, args); }
        public static void Zero(object value, string message = null, params object[] args) => AreEqual(0, value, message, args);
        public static void NotZero(object value, string message = null, params object[] args) => AreNotEqual(0, value, message, args);
        public static void Contains(object expected, ICollection actual, string message = null, params object[] args) { foreach (var item in actual) if (Same.Of(expected, item)) return; Fault("collection containing " + Same.Show(expected), Same.Show(actual), message, args); }
        public static void Fail(string message = null, params object[] args) => throw new AssertionException(Tell(message, args));
        public static void Pass(string message = null, params object[] args) => throw new SuccessException(message);
        public static void Ignore(string message = null, params object[] args) => throw new IgnoreException(message);
        public static void Inconclusive(string message = null, params object[] args) => throw new InconclusiveException(message);
        public static T Throws<T>(TestDelegate code, string message = null, params object[] args) where T : Exception => (T)Throws(typeof(T), code, message, args);
        public static Exception Throws(Type type, TestDelegate code, string message = null, params object[] args)
        {
            var caught = Catch(code);
            if (caught == null || caught.GetType() != type) Fault(type.ToString(), caught == null ? "no exception" : caught.ToString(), message, args);
            return caught;
        }
        public static Exception Throws(IResolveConstraint constraint, TestDelegate code, string message = null, params object[] args) { var caught = Catch(code); That(caught, constraint, message, args); return caught; }
        public static T Catch<T>(TestDelegate code, string message = null, params object[] args) where T : Exception { var caught = Catch(code); if (!(caught is T typed)) { Fault("instance of " + typeof(T), caught?.ToString() ?? "no exception", message, args); return null; } return typed; }
        static Exception Catch(TestDelegate code) { try { code(); return null; } catch (Exception e) { return e; } }
        public static void DoesNotThrow(TestDelegate code, string message = null, params object[] args) { var caught = Catch(code); if (caught != null) Fault("no exception", caught.ToString(), message, args); }
        public static void That(bool condition, string message = null, params object[] args) => IsTrue(condition, message, args);
        public static void That<T>(T actual, IResolveConstraint constraint, string message = null, params object[] args) { var c = constraint.Resolve(); if (!c.Matches(actual)) Fault(c.Text, Same.Show(actual), message, args); }
        public static void That(TestDelegate code, IResolveConstraint constraint, string message = null, params object[] args) { var c = constraint.Resolve(); if (!c.Matches(code)) Fault(c.Text, "other", message, args); }
        public static void Multiple(TestDelegate code) => code();
        public static void ByVal(object actual, IResolveConstraint constraint) => That(actual, constraint);
    }

    public static class Assume
    {
        public static void That<T>(T actual, IResolveConstraint constraint, string message = null, params object[] args)
        {
            var c = constraint.Resolve();
            if (!c.Matches(actual)) Assert.Inconclusive(message ?? c.Text, args);
        }
    }

    public static class CollectionAssert
    {
        public static void AreEqual(IEnumerable expected, IEnumerable actual, string message = null, params object[] args) => Assert.AreEqual((object)expected, actual, message, args);
        public static void AreNotEqual(IEnumerable expected, IEnumerable actual, string message = null, params object[] args) => Assert.AreNotEqual(expected, actual, message, args);
        public static void AreEquivalent(IEnumerable expected, IEnumerable actual, string message = null, params object[] args)
        {
            var left = expected.Cast<object>().ToList();
            var extra = new List<object>();
            foreach (var item in actual)
            {
                var at = left.FindIndex(x => Same.Of(x, item));
                if (at < 0) extra.Add(item);
                else left.RemoveAt(at);
            }
            if (left.Count != 0 || extra.Count != 0) Assert.Fail((message ?? "") + "\n  Expected: equivalent to " + Same.Show(expected) + "\n  But was:  " + Same.Show(actual) + "\n  Missing: " + Same.Show(left) + "\n  Extra: " + Same.Show(extra));
        }
        public static void Contains(IEnumerable collection, object item, string message = null, params object[] args) { foreach (var x in collection) if (Same.Of(item, x)) return; Assert.Fail((message ?? "") + "\n  Expected: collection containing " + Same.Show(item) + "\n  But was:  " + Same.Show(collection)); }
        public static void DoesNotContain(IEnumerable collection, object item, string message = null, params object[] args) { foreach (var x in collection) if (Same.Of(item, x)) Assert.Fail((message ?? "") + "\n  Expected: collection without " + Same.Show(item)); }
        public static void IsEmpty(IEnumerable collection, string message = null, params object[] args) => Assert.IsEmpty(collection, message, args);
        public static void IsNotEmpty(IEnumerable collection, string message = null, params object[] args) => Assert.IsNotEmpty(collection, message, args);
        public static void AllItemsAreUnique(IEnumerable collection, string message = null, params object[] args) { var all = collection.Cast<object>().ToList(); if (all.Distinct().Count() != all.Count) Assert.Fail((message ?? "") + "\n  Expected: all items unique\n  But was:  " + Same.Show(collection)); }
        public static void IsSubsetOf(IEnumerable subset, IEnumerable superset, string message = null, params object[] args) { foreach (var x in subset) Contains(superset, x, message); }
    }

    public static class StringAssert
    {
        public static void Contains(string expected, string actual, string message = null, params object[] args) { if (actual == null || !actual.Contains(expected)) Assert.Fail((message ?? "") + "\n  Expected: String containing " + Same.Show(expected) + "\n  But was:  " + Same.Show(actual)); }
        public static void DoesNotContain(string expected, string actual, string message = null, params object[] args) { if (actual != null && actual.Contains(expected)) Assert.Fail((message ?? "") + "\n  Expected: String without " + Same.Show(expected) + "\n  But was:  " + Same.Show(actual)); }
        public static void StartsWith(string expected, string actual, string message = null, params object[] args) { if (actual == null || !actual.StartsWith(expected, StringComparison.Ordinal)) Assert.Fail((message ?? "") + "\n  Expected: String starting with " + Same.Show(expected) + "\n  But was:  " + Same.Show(actual)); }
        public static void EndsWith(string expected, string actual, string message = null, params object[] args) { if (actual == null || !actual.EndsWith(expected, StringComparison.Ordinal)) Assert.Fail((message ?? "") + "\n  Expected: String ending with " + Same.Show(expected) + "\n  But was:  " + Same.Show(actual)); }
    }

    public static class Is
    {
        public static Constraint True => new Constraint("True", static v => v is true);
        public static Constraint False => new Constraint("False", static v => v is false);
        public static Constraint Null => new Constraint("null", static v => v is UnityEngine.Object o ? o == null : v == null);
        public static Constraint Empty => new Constraint("<empty>", static v => v is string s ? s.Length == 0 : !((IEnumerable)v).GetEnumerator().MoveNext());
        public static Constraint Zero => EqualTo(0);
        public static Constraint Positive => GreaterThan(0);
        public static Constraint Negative => LessThan(0);
        public static Constraint NaN => new Constraint("NaN", static v => v is float f ? float.IsNaN(f) : v is double d && double.IsNaN(d));
        public static Constraint Unique => new Constraint("all items unique", static v => ((IEnumerable)v).Cast<object>().Distinct().Count() == ((IEnumerable)v).Cast<object>().Count());
        public static Constraint EqualTo(object expected) => new EqualConstraint(expected);
        public static Constraint SameAs(object expected) => new Constraint("same as " + NUnit.Framework.Same.Show(expected), v => ReferenceEquals(v, expected));
        public static Constraint GreaterThan(object b) => new Constraint("greater than " + b, v => NUnit.Framework.Same.Compare(v, b) > 0);
        public static Constraint GreaterThanOrEqualTo(object b) => new Constraint("greater than or equal to " + b, v => NUnit.Framework.Same.Compare(v, b) >= 0);
        public static Constraint AtLeast(object b) => GreaterThanOrEqualTo(b);
        public static Constraint LessThan(object b) => new Constraint("less than " + b, v => NUnit.Framework.Same.Compare(v, b) < 0);
        public static Constraint LessThanOrEqualTo(object b) => new Constraint("less than or equal to " + b, v => NUnit.Framework.Same.Compare(v, b) <= 0);
        public static Constraint AtMost(object b) => LessThanOrEqualTo(b);
        public static Constraint InRange(object a, object b) => new Constraint("in range (" + a + "," + b + ")", v => NUnit.Framework.Same.Compare(v, a) >= 0 && NUnit.Framework.Same.Compare(v, b) <= 0);
        public static Constraint EquivalentTo(IEnumerable b) => new Constraint("equivalent to " + NUnit.Framework.Same.Show(b), v => { try { CollectionAssert.AreEquivalent(b, (IEnumerable)v); return true; } catch (AssertionException) { return false; } });
        public static Constraint InstanceOf<T>() => new Constraint("instance of " + typeof(T), static v => v is T);
        public static Constraint TypeOf<T>() => new Constraint("type of " + typeof(T), static v => v != null && v.GetType() == typeof(T));
        public static class Not
        {
            public static Constraint Null => new Constraint("not null", static v => v is UnityEngine.Object o ? o != null : v != null);
            public static Constraint Empty => new Constraint("not <empty>", static v => v is string s ? s.Length != 0 : ((IEnumerable)v).GetEnumerator().MoveNext());
            public static Constraint Zero => EqualTo(0);
            public static Constraint EqualTo(object expected) => new Constraint("not equal to " + NUnit.Framework.Same.Show(expected), v => !NUnit.Framework.Same.Of(expected, v));
            public static Constraint SameAs(object expected) => new Constraint("not same", v => !ReferenceEquals(v, expected));
        }
    }

    public static class Has
    {
        public static Constraint Member(object item) => new Constraint("collection containing " + NUnit.Framework.Same.Show(item), v => ((IEnumerable)v).Cast<object>().Any(x => NUnit.Framework.Same.Of(item, x)));
        public static class No { public static Constraint Member(object item) => new Constraint("collection without " + NUnit.Framework.Same.Show(item), v => !((IEnumerable)v).Cast<object>().Any(x => NUnit.Framework.Same.Of(item, x))); }
        public static CountOf Count => new CountOf();
        public static CountOf Length => new CountOf();
        public sealed class CountOf
        {
            static int Of(object v) => v is ICollection c ? c.Count : v is string s ? s.Length : ((IEnumerable)v).Cast<object>().Count();
            public Constraint EqualTo(int n) => new Constraint("count " + n, v => Of(v) == n);
            public Constraint GreaterThan(int n) => new Constraint("count > " + n, v => Of(v) > n);
        }
    }

    public static class Does
    {
        public static Constraint Contain(string text) => new Constraint("String containing " + NUnit.Framework.Same.Show(text), v => v is string s && s.Contains(text));
        public static Constraint StartWith(string text) => new Constraint("String starting with " + NUnit.Framework.Same.Show(text), v => v is string s && s.StartsWith(text, StringComparison.Ordinal));
        public static Constraint EndWith(string text) => new Constraint("String ending with " + NUnit.Framework.Same.Show(text), v => v is string s && s.EndsWith(text, StringComparison.Ordinal));
        public static Constraint Match(string pattern) => new Constraint("String matching " + pattern, v => v is string s && System.Text.RegularExpressions.Regex.IsMatch(s, pattern));
        public static class Not { public static Constraint Contain(string text) => new Constraint("String without " + NUnit.Framework.Same.Show(text), v => v is string s && !s.Contains(text)); }
    }

    public static class Throws
    {
        static Constraint Of(Type type, bool exact) => new Constraint("exception " + type, v => { try { ((TestDelegate)v)(); return false; } catch (Exception e) { return exact ? e.GetType() == type : type.IsInstanceOfType(e); } });
        public static Constraint TypeOf<T>() => Of(typeof(T), true);
        public static Constraint InstanceOf<T>() => Of(typeof(T), false);
        public static Constraint ArgumentException => TypeOf<ArgumentException>();
        public static Constraint InvalidOperationException => TypeOf<InvalidOperationException>();
        public static Constraint Exception => InstanceOf<Exception>();
        public static Constraint Nothing => new Constraint("no exception", static v => { try { ((TestDelegate)v)(); return true; } catch { return false; } });
    }
}

namespace NUnit.Framework.Constraints
{
    public interface IResolveConstraint { Constraint Resolve(); }

    public class Constraint : IResolveConstraint
    {
        public string Text;
        protected Func<object, bool> Test;
        protected Constraint() { }
        public Constraint(string text, Func<object, bool> test) { Text = text; Test = test; }
        public virtual bool Matches(object value) => Test(value);
        public Constraint Resolve() => this;
        public virtual Constraint Within(object tolerance) => this;
        public Constraint And => new Joined(this, true);
        public Constraint Or => new Joined(this, false);
        public Constraint With => this;
        public virtual Constraint EqualTo(object b) => Then(NUnit.Framework.Is.EqualTo(b));
        public Constraint GreaterThan(object b) => Then(NUnit.Framework.Is.GreaterThan(b));
        public Constraint GreaterThanOrEqualTo(object b) => Then(NUnit.Framework.Is.GreaterThanOrEqualTo(b));
        public Constraint LessThan(object b) => Then(NUnit.Framework.Is.LessThan(b));
        public Constraint LessThanOrEqualTo(object b) => Then(NUnit.Framework.Is.LessThanOrEqualTo(b));
        protected virtual Constraint Then(Constraint next) => next;
        sealed class Joined : Constraint
        {
            readonly Constraint _first;
            readonly bool _both;
            public Joined(Constraint first, bool both) { _first = first; _both = both; Text = first.Text; Test = first.Matches; }
            protected override Constraint Then(Constraint next) => new Constraint(_first.Text + (_both ? " and " : " or ") + next.Text, v => _both ? _first.Matches(v) && next.Matches(v) : _first.Matches(v) || next.Matches(v));
        }
    }

    public sealed class EqualConstraint : Constraint
    {
        readonly object _expected;
        double _tolerance;
        public EqualConstraint(object expected) { _expected = expected; Text = NUnit.Framework.Same.Show(expected); }
        public override bool Matches(object value) => NUnit.Framework.Same.Of(_expected, value, _tolerance);
        public override Constraint Within(object tolerance) { _tolerance = Convert.ToDouble(tolerance); Text += " +/- " + _tolerance; return this; }
    }
}
