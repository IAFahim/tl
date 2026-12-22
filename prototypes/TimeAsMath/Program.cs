using System.Globalization;
using TimeAsMath;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
switch (args.FirstOrDefault())
{
    case "check": return Checks.Run(args.ElementAtOrDefault(1) ?? "all");
    case "bench": return Bench.Run(args);
    case "rewind": return Rewind.Run();
    default:
        Console.WriteLine("TimeAsMath check [steady|commands|time] | rewind | bench [--rows N] [--active N] [--stretch N] ...");
        return 2;
}
