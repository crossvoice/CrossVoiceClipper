using CrossVoiceClipper.Tests;

// Live qualification of S1's real chain (network, GPU), never part of the normal run.
if (args.Length >= 3 && args[0] == "--live-provision") return await LiveProvision.RunAsync(args[1], args[2]);

var runner = new TestRunner();
EngineTests.Register(runner);
HostApiTests.Register(runner);
ModelTests.Register(runner);
CategoryTests.Register(runner);
SourceTests.Register(runner);
return await runner.RunAsync(args);
