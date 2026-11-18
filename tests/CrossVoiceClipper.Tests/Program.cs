using CrossVoiceClipper.Tests;

var runner = new TestRunner();
EngineTests.Register(runner);
HostApiTests.Register(runner);
SourceTests.Register(runner);
return await runner.RunAsync(args);
