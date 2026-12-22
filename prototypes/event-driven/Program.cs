return args.Length != 0 && args[0] == "check" ? EventDriven.Check.Run(args) : EventDriven.Bench.Run(args);
