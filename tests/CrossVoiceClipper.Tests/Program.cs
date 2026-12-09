using CrossVoiceClipper.Tests;

// Started by a test as a fake inference process (S3): speak the protocol, then exit.
if (FakeInference.Matches(args)) return FakeInference.Run();
// L1 (Linux): started by a test as a parent whose child must die with it.
if (args.Length >= 2 && args[0] == PlatformTests.ParentDeathHelperArgument) return PlatformTests.ParentDeathHelper(args[1]);

// L2: «--generate-web» writes the web client's generated contracts and catalogs.
if (args.Length >= 1 && args[0] == "--generate-web") return WebGeneration.Run();
// L2: «--web-fixture scenario data web-root [es|en]» serves the web client to its Playwright checks with the tests' fakes.
if (args.Length >= 4 && args[0] == "--web-fixture") return await WebFixture.RunAsync(args[1], args[2], args[3], args.Length > 4 ? args[4] : "es");
// Live qualification of S1's real chain (network, GPU), never part of the normal run.
if (args.Length >= 3 && args[0] == "--live-provision") return await LiveProvision.RunAsync(args[1], args[2]);
// Live qualification of S3's real chain (network, GPU, the S1 store), never part of the normal run.
if (args.Length >= 5 && args[0] == "--live-sources")
    return await LiveSources.RunAsync(args[1], args[2], args[3], args[4], args.Length > 5 ? args[5] : "https://www.youtube.com/watch?v=jNQXAC9IVRw");

// Live qualification of S4's real chain (GPU, the S1 store, the S4 measurement's synthetic files), never part of the normal run.
if (args.Length >= 6 && args[0] == "--live-voices") return await LiveVoices.RunAsync(args[1], args[2], args[3], args[4], args[5]);
if (args.Length >= 5 && args[0] == "--live-audio") return await LiveAudio.RunAsync(args[1], args[2], args[3], args[4..]);
// S5: --live-extraction <store> <work> <evidence> <file> [<file>...]
// S7: «--live-editing store data evidence» measures the Library on a copy of a real project.
// s7.1: «--live-reextract store data evidence project» extracts a copied project again, without and with D114.
if (args.Length >= 5 && args[0] == "--live-reextract") return await LiveReextract.RunAsync(args[1], args[2], args[3], args[4]);
if (args.Length >= 4 && args[0] == "--live-editing") return await LiveEditing.RunAsync(args[1], args[2], args[3]);
// S8: «--live-export store data evidence project» exports a copied project with every profile and the real FFmpeg.
if (args.Length >= 5 && args[0] == "--live-export") return await LiveExport.RunAsync(args[1], args[2], args[3], args[4]);
// s8.1: «--live-split-import store data evidence part» imports a real split GGUF model, loads it and removes it.
if (args.Length >= 5 && args[0] == "--live-split-import") return await LiveSplitImport.RunAsync(args[1], args[2], args[3], args[4]);
// s8.1: «--live-llm-failure store data evidence project part» checks a model llama-server cannot load on a copied project.
if (args.Length >= 6 && args[0] == "--live-llm-failure") return await LiveLlmFailure.RunAsync(args[1], args[2], args[3], args[4], args[5]);
// s8.2: «--live-model-extract store data evidence project part» extracts a copied project again with an imported model.
if (args.Length >= 6 && args[0] == "--live-model-extract") return await LiveModelExtract.RunAsync(args[1], args[2], args[3], args[4], args[5]);
// s8.2: «--live-classify-models server card fixtures clip-transcripts excerpt-transcripts evidence model...» measures each
// language model with Clipper's classifier on S5's labeled fixtures.
if (args.Length >= 8 && args[0] == "--live-classify-models")
    return await LiveClassifyModels.RunAsync(args[1], args[2], args[3], args[4], args[5], args[6], args[7..]);
// S9: «--live-recycle evidence» checks the real Recycle Bin: a temporary folder recycled with no window, one on a share refused.
if (args.Length >= 2 && args[0] == "--live-recycle") return LiveRecycle.Run(args[1]);
if (args.Length >= 5 && args[0] == "--live-extraction") return await LiveExtraction.RunAsync(args[1], args[2], args[3], args[4..]);

var runner = new TestRunner();
EngineTests.Register(runner);
HostApiTests.Register(runner);
ModelTests.Register(runner);
CategoryTests.Register(runner);
AcquisitionTests.Register(runner);
SourceTests.Register(runner);
VoiceTests.Register(runner);
ExtractionTests.Register(runner);
EditingTests.Register(runner);
ExportTests.Register(runner);
LlmClassifierTests.Register(runner);
RobustnessTests.Register(runner);
ReportTests.Register(runner);
UpdateNoticeTests.Register(runner);
// L1: the Engine and the Host on Windows and Linux.
PlatformTests.Register(runner);
// L2: what the Host adds for the web client.
WebTests.Register(runner);
WebGeneration.Register(runner);
return await runner.RunAsync(args);
