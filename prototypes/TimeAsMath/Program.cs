using System.Globalization;
using TimeAsMath;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
switch (args.FirstOrDefault())
{
    case "check": return Checks.Run();
    case "bench": return Bench.Run(args);
    default:
        Console.WriteLine("TimeAsMath check | bench [--rows N] [--active N] [--stretch N] ...");
        return 2;
}
