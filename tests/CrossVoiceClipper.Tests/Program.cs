using CrossVoiceClipper.Tests;

// Started by a test as a fake inference process (S3): speak the protocol, then exit.
if (FakeInference.Matches(args)) return FakeInference.Run();

// Live qualification of S1's real chain (network, GPU), never part of the normal run.
if (args.Length >= 3 && args[0] == "--live-provision") return await LiveProvision.RunAsync(args[1], args[2]);
// Live qualification of S3's real chain (network, GPU, the S1 store), never part of the normal run.
if (args.Length >= 5 && args[0] == "--live-sources")
    return await LiveSources.RunAsync(args[1], args[2], args[3], args[4], args.Length > 5 ? args[5] : "https://www.youtube.com/watch?v=jNQXAC9IVRw");

var runner = new TestRunner();
EngineTests.Register(runner);
HostApiTests.Register(runner);
ModelTests.Register(runner);
CategoryTests.Register(runner);
AcquisitionTests.Register(runner);
SourceTests.Register(runner);
return await runner.RunAsync(args);
