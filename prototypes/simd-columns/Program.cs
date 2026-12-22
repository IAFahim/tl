using System.Globalization;
using SimdColumns;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var mode = args.Length > 0 ? args[0] : "check";
string Arg(string name, string fallback)
{
    var at = Array.IndexOf(args, name);
    return at >= 0 && at + 1 < args.Length ? args[at + 1] : fallback;
}
int Number(string name, int fallback) => int.Parse(Arg(name, fallback.ToString()));

if (args.Contains("--avx2")) Kernels.Wide = false;
return mode switch
{
    "check" => Check.Run(Number("--first", 1), Number("--seeds", 4), Number("--steps", 300)),
    "plain" => Plain.Run(Arg("--rows", "10000,50000,1000000").Split(',').Select(int.Parse).ToArray()),
    "bench" => Bench.Run(new Plan(Number("--rows", 10000), Number("--active", 40), Arg("--starts", "shape"), Arg("--layout", "spread"), float.Parse(Arg("--scale", "1")),
        args.Contains("--pack"), args.Contains("--floats"), args.Contains("--user"), Number("--workers", 1), Number("--rounds", 3), args.Contains("--skip"), Number("--sets", 500), Number("--ahead", 16), Number("--churn", 0))),
    _ => 1,
};
