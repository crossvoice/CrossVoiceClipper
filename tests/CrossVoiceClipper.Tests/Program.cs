using CrossVoiceClipper.Tests;

// Started by a test as a fake inference process (S3): speak the protocol, then exit.
if (FakeInference.Matches(args)) return FakeInference.Run();
// L1 (Linux): started by a test as a parent whose child must die with it.
if (args.Length >= 2 && args[0] == PlatformTests.ParentDeathHelperArgument) return PlatformTests.ParentDeathHelper(args[1]);
// D305: started by a test as a Clipper killed halfway through a project's update.
if (args.Length >= 3 && args[0] == EngineTests.StopsHalfwayArgument) return EngineTests.StopsHalfway(args[1], args[2]);

// L2: «--generate-web» writes the web client's generated contracts and catalogs.
if (args.Length >= 1 && args[0] == "--generate-web") return WebGeneration.Run();
// M9.1 (D301): the installed version's own code and documents, for the assistant: Build-Release.ps1 calls it.
if (args.Length >= 3 && args[0] == "--pack-source") return SourcePackage.Run(args[1], args[2]);
// L2: «--web-fixture scenario data web-root [es|en]» serves the web client to its Playwright checks with the tests' fakes.
if (args.Length >= 4 && args[0] == "--web-fixture") return await WebFixture.RunAsync(args[1], args[2], args[3], args.Length > 4 ? args[4] : "es");
// D231: the Host's main calls timed on a copy of a large real project, and that copy served to the web's live check; never part of the normal run.
if (args.Length >= 5 && args[0] == "--live-perf") return await LivePerf.RunAsync(args[1], args[2], args[3], args[4]);
if (args.Length >= 4 && args[0] == "--live-perf-host") return await LivePerf.HostAsync(args[1], args[2], args[3]);
// M2: «--live-recognition data evidence project» writes recognition's answer for every phrase of a copied project, and
// «--live-recognition-compare before.tsv after.tsv out.txt» compares two of them.
if (args.Length >= 4 && args[0] == "--live-recognition") return LiveRecognition.Run(args[1], args[2], args[3]);
if (args.Length >= 4 && args[0] == "--live-recognition-compare") return LiveRecognition.Compare(args[1], args[2], args[3]);
if (args.Length >= 2 && args[0] == "--live-fix-copy-identities") return LiveRecognition.FixCopyIdentities(args[1]);
if (args.Length >= 1 && args[0] == "--live-kernel") return LiveRecognition.Kernel();
// D278: «--live-voice-pool pristine.db work evidence project [step]» replays a copied project's answers and reads Voces before each.
if (args.Length >= 5 && args[0] == "--live-voice-pool")
    return LiveVoicePool.Run(args[1], args[2], args[3], args[4], args.Length > 5 ? int.Parse(args[5], System.Globalization.CultureInfo.InvariantCulture) : 1);
// M7.4: «--live-repeats data evidence expected.json project…» measures the comparison of what is said in the files on a test copy (research/m74-repeats).
if (args.Length >= 5 && args[0] == "--live-repeats") return LiveRepeats.Run(args[1], args[2], args[3], args[4..]);
// M5: «--live-duplicate data evidence project [clips]» duplicates a copied project and compares the two.
if (args.Length >= 4 && args[0] == "--live-duplicate") return LiveDuplicate.Run(args[1], args[2], args[3], args.Contains("clips"));
// Live qualification of S1's real chain (network, GPU), never part of the normal run.
if (args.Length >= 3 && args[0] == "--live-provision") return await LiveProvision.RunAsync(args[1], args[2]);
// Live qualification of S3's real chain (network, GPU, the S1 store), never part of the normal run.
if (args.Length >= 5 && args[0] == "--live-sources")
    return await LiveSources.RunAsync(args[1], args[2], args[3], args[4], args.Length > 5 ? args[5] : "https://www.youtube.com/watch?v=jNQXAC9IVRw");

// Live qualification of S4's real chain (GPU, the S1 store, the S4 measurement's synthetic files), never part of the normal run.
if (args.Length >= 6 && args[0] == "--live-voices") return await LiveVoices.RunAsync(args[1], args[2], args[3], args[4], args[5]);
if (args.Length >= 5 && args[0] == "--live-audio") return await LiveAudio.RunAsync(args[1], args[2], args[3], args[4..]);
// D322: «--live-recut store data evidence project [files]» cuts a copied project's clips again and says what the second listening took off.
if (args.Length >= 5 && args[0] == "--live-recut") return await LiveRecut.RunAsync(args[1], args[2], args[3], args[4], args.Length > 5 ? int.Parse(args[5]) : int.MaxValue);
// S5: --live-extraction <store> <work> <evidence> <file> [<file>...]
// S7: «--live-editing store data evidence» measures the Library on a copy of a real project.
// s7.1: «--live-reextract store data evidence project» extracts a copied project again, without and with D114.
if (args.Length >= 5 && args[0] == "--live-reextract") return await LiveReextract.RunAsync(args[1], args[2], args[3], args[4]);
if (args.Length >= 4 && args[0] == "--live-editing") return await LiveEditing.RunAsync(args[1], args[2], args[3]);
// «--live-save store data evidence project» measures where a cleaned clip's save spends its time, on a copied project.
if (args.Length >= 5 && args[0] == "--live-save") return await LiveSave.RunAsync(args[1], args[2], args[3], args[4]);
// S8: «--live-export store data evidence project» exports a copied project with every profile and the real FFmpeg; with a PNG at the
// end, its .cvo alone with that cover (D254).
if (args.Length >= 5 && args[0] == "--live-export") return await LiveExport.RunAsync(args[1], args[2], args[3], args[4], args.Length > 5 ? args[5] : null);
// s8.1: «--live-split-import store data evidence part» imports a real split GGUF model, loads it and removes it.
if (args.Length >= 5 && args[0] == "--live-split-import") return await LiveSplitImport.RunAsync(args[1], args[2], args[3], args[4]);
// s8.1: «--live-llm-failure store data evidence project part» checks a model llama-server cannot load on a copied project.
if (args.Length >= 6 && args[0] == "--live-llm-failure") return await LiveLlmFailure.RunAsync(args[1], args[2], args[3], args[4], args[5]);
// s8.2: «--live-model-extract store data evidence project part» extracts a copied project again with an imported model.
if (args.Length >= 6 && args[0] == "--live-model-extract") return await LiveModelExtract.RunAsync(args[1], args[2], args[3], args[4], args[5]);
// s8.2: «--live-classify-models server card fixtures clip-transcripts excerpt-transcripts evidence model...» measures each
// language model with Clipper's classifier on S5's labeled fixtures. M6.1: «template=file.json» before a model reads another template.
if (args.Length >= 8 && args[0] == "--live-classify-models")
    return await LiveClassifyModels.RunAsync(args[1], args[2], args[3], args[4], args[5], args[6], args[7..]);
// M8: «--live-assistant server card model requests.json evidence [context=N] [fit=MiB] [extra=a,b] [prompts]» measures the assistant's requests.
if (args.Length >= 6 && args[0] == "--live-assistant") return await LiveAssistant.RunAsync(args[1], args[2], args[3], args[4], args[5], args[6..]);
// M7.1: «--live-talk server card model conversations.json evidence [options]» measures the conversation, and «--guide-search conversations.json» the search alone.
if (args.Length >= 6 && args[0] == "--live-talk") return await LiveTalk.RunAsync(args[1], args[2], args[3], args[4], args[5], args[6..]);
// I4: «--live-translate server card model lines.json evidence [languages=a,b] [context=N]» measures the clips' translation into each language.
if (args.Length >= 6 && args[0] == "--live-translate") return await LiveTranslate.RunAsync(args[1], args[2], args[3], args[4], args[5], args[6..]);
// I4: «--tongue requests.json…» reads each translated request with Clipper's language detector, without a model.
if (args.Length >= 2 && args[0] == "--tongue") return LiveTranslate.Tongue(args[1..]);
// M6.1: «--live-draft server card model folder evidence [lists=file] [changes=file] [requests=file] [context=N] [memory=MiB] [seed=N] [fit=MiB] [freely=0]» measures a template from a pasted list.
if (args.Length >= 6 && args[0] == "--live-draft") return await LiveDraft.RunAsync(args[1], args[2], args[3], args[4], args[5], args[6..]);
// «--live-draft-engine data models project list evidence» makes a template from a real list on a test copy, uses it and classifies its clips again.
if (args.Length >= 6 && args[0] == "--live-draft-engine") return await LiveDraft.RunEngineAsync(args[1], args[2], args[3], args[4], args[5]);
if (args.Length >= 2 && args[0] == "--guide-search") return LiveTalk.Search(args[1], args.Length > 2 ? args[2] : null);
// M6.2: «--live-web data store requests.json evidence» asks for a template of each game of research/m62-wikis in «Revisión automática», with the real model and the real wikis.
if (args.Length >= 5 && args[0] == "--live-web") return await LiveWeb.RunAsync(args[1], args[2], args[3], args[4]);
// «--live-assistant-engine store data project evidence» asks the whole assistant, in the real Engine on a test copy.
if (args.Length >= 5 && args[0] == "--live-assistant-engine") return await LiveAssistant.EngineAsync(args[1], args[2], args[3], args[4]);
// S9: «--live-recycle evidence» checks the real Recycle Bin: a temporary folder recycled with no window, one on a share refused.
if (args.Length >= 2 && args[0] == "--live-recycle") return LiveRecycle.Run(args[1]);
// N2: «--live-compose server key evidence [runs.txt]» asks a running llama-server with the composer's grammar.
// N2: «--live-compose-project store data evidence project [voice] [recompose]» runs the pass on a copied project with the real store.
// N2 (D220): «--live-compose-request store data evidence project voice rounds request…» asks the Compositor on a copied project.
if (args.Length >= 8 && args[0] == "--live-compose-request")
    return await LiveComposeRequest.RunAsync(args[1], args[2], args[3], args[4], args[5], int.Parse(args[6], System.Globalization.CultureInfo.InvariantCulture), args[7..]);
// D317: «--live-scenes store data evidence project judge|no» lists each character's possible lines on a copied project.
if (args.Length >= 6 && args[0] == "--live-scenes") return await LiveScenes.RunAsync(args[1], args[2], args[3], args[4], args[5] == "judge");
// D320: «--live-scene-chains store data evidence project parts» lists, reads and makes a copied project's lines of up to that many parts.
if (args.Length >= 6 && args[0] == "--live-scene-chains") return await LiveSceneChains.RunAsync(args[1], args[2], args[3], args[4], int.Parse(args[5], System.Globalization.CultureInfo.InvariantCulture));
if (args.Length >= 5 && args[0] == "--live-compose-project") return await LiveComposeProject.RunAsync(args[1], args[2], args[3], args[4], args.Length > 5 && args[5] != "recompose" ? args[5] : null, args.Contains("recompose"));
// D242: «--live-word-kinds store data evidence project voice…» tags each voice's loose words on a copied project.
if (args.Length >= 6 && args[0] == "--live-word-kinds") return await LiveWordKinds.RunAsync(args[1], args[2], args[3], args[4], args[5..]);
// N2: «--live-import-llm store data gguf» imports and activates a language model in an isolated data folder.
if (args.Length >= 4 && args[0] == "--live-import-llm") return await LiveImportLlm.RunAsync(args[1], args[2], args[3]);
// N2: «--live-piece-edges store data project» compares stored composed pieces with the current cut rule.
// The cut rule under music (experiment, 2026-12-12): «--live-cut-rule store data evidence project voice…» measures the alternatives.
if (args.Length >= 6 && args[0] == "--live-cut-rule") return await LiveCutRule.RunAsync(args[1], args[2], args[3], args[4], args[5..]);
if (args.Length >= 4 && args[0] == "--live-piece-edges") return await LivePieceEdges.RunAsync(args[1], args[2], args[3]);
if (args.Length >= 4 && args[0] == "--live-compose") return await LiveCompose.RunAsync(args[1], args[2], args[3], args.Length > 4 ? args[4] : null);
// N2 (163 A): «--live-moment store work evidence [original [start-ms end-ms]]» cuts «Vídeo del momento» with the real FFmpeg on copies.
if (args.Length >= 4 && args[0] == "--live-moment")
    return await LiveMoment.RunAsync(args[1], args[2], args[3], args.Length > 4 ? args[4] : null,
        args.Length > 6 ? long.Parse(args[5], System.Globalization.CultureInfo.InvariantCulture) : 10_000,
        args.Length > 6 ? long.Parse(args[6], System.Globalization.CultureInfo.InvariantCulture) : 12_000);
// D234: «--live-voice-style store work evidence source-db project» works out every phrase's style on a copied project and compares
// recognition before and after.
if (args.Length >= 2 && args[0] == "--live-voice-style-synthetic") return LiveVoiceStyle.RunSynthetic(args[1]);
if (args.Length >= 6 && args[0] == "--live-voice-style") return await LiveVoiceStyle.RunAsync(args[1], args[2], args[3], args[4], args[5]);
// «Why doubts grew on n2.24» (2026-12-12): «--live-voice-replay work project evidence [store]» replays a copied project's answers.
if (args.Length >= 5 && args[0] == "--live-voice-d237") return await LiveVoiceReplay.RunD237Check(args[1], args[2], args[3], args[4]);
if (args.Length >= 4 && args[0] == "--live-voice-a2")return LiveVoiceReplay.RunA2(args[1], args[2], args[3]);
if (args.Length >= 4 && args[0] == "--live-voice-replay-export-ab")return LiveVoiceReplay.ExportAb(args[1], args[2], args[3]);
if (args.Length >= 4 && args[0] == "--live-voice-replay-export")return LiveVoiceReplay.Export(args[1], args[2], args[3]);
if (args.Length >= 4 && args[0] == "--live-voice-replay")return await LiveVoiceReplay.RunAsync(args[1], args[2], args[3], args.Length > 4 ? args[4] : null);
// M7.3 (D276): «--live-look data store questions.json evidence [only=id,id]» asks each question through the Engine with the real model (research/m73-lookups).
if (args.Length >= 5 && args[0] == "--live-look") return await LiveLook.RunAsync(args[1], args[2], args[3], args[4], args[5..]);
// D297: «--live-memory data store conversations.json evidence [only=id,id]» has whole conversations with the real model (research/d297-memory).
if (args.Length >= 5 && args[0] == "--live-memory") return await LiveMemory.RunAsync(args[1], args[2], args[3], args[4], args[5..]);
// D298: «--live-orders data store requests.json evidence [only=id,id] [dry]» asks orders about files through the Engine and compares their cards with the files they mean.
if (args.Length >= 5 && args[0] == "--live-orders") return await LiveOrders.RunAsync(args[1], args[2], args[3], args[4], args[5..]);
if (args.Length >= 5 && args[0] == "--live-transcribe") return await LiveLook.TranscribeAsync(args[1], args[2], args[3], args[4..]);
// «--live-extract-copy store data evidence project [context=N] [resume=N]» extracts what a copied project has left, timed, with its clips to compare.
if (args.Length >= 5 && args[0] == "--live-extract-copy") return await LiveExtractCopy.RunAsync(args[1], args[2], args[3], args[4], args[5..]);
// Live check of D312 on a copy: a file prepared before the second pass is extracted again; store, data copy, evidence folder, project, file.
if (args.Length >= 6 && args[0] == "--live-second-pass") return await LiveSecondPass.RunAsync(args[1], args[2], args[3], args[4], args[5]);
// D318: one file of a copied project extracted again with and without «Quitar el eco de la sala en los clips».
if (args.Length >= 6 && args[0] == "--live-echo") return await LiveEcho.RunAsync(args[1], args[2], args[3], args[4], args[5]);
if (args.Length >= 5 && args[0] == "--live-extraction") return await LiveExtraction.RunAsync(args[1], args[2], args[3], args[4..]);

var runner = new TestRunner();
EngineTests.Register(runner);
HostApiTests.Register(runner);
ModelTests.Register(runner);
CategoryTests.Register(runner);
AcquisitionTests.Register(runner);
SourceTests.Register(runner);
LanguageTests.Register(runner);
AssistantLanguageTests.Register(runner);
VoiceTests.Register(runner);
// D278: what my answers already say, in «Muestras por asignar» and in the suggestions.
VoiceTests.RegisterAnswers(runner);
VoiceTests.RegisterNamed(runner);
// D234: the phrases' style and the per-project classifier.
VoiceStyleTests.Register(runner);
// N2 (163 A): «Vídeo del momento».
MomentTests.Register(runner);
ExtractionTests.Register(runner);
// D312: the second pass over what was left without words.
SecondPassTests.Register(runner);
EditingTests.Register(runner);
ExportTests.Register(runner);
// D251 (180 A): one loudness for the clips.
LevelTests.Register(runner);
ToneTests.Register(runner);
// D254 (183 A, 184 A): a project's cover.
CoverTests.Register(runner);
// N2: the phrase composer.
ComposerTests.Register(runner);
// D232: the grounded Compositor's pieces that need no model.
GroundedComposerTests.Register(runner);
SceneJoinsTests.Register(runner);
// D318: the room's echo taken out of the clips.
EchoTests.Register(runner);
ClipCutTests.Register(runner);
LlmClassifierTests.Register(runner);
RobustnessTests.Register(runner);
ReportTests.Register(runner);
UpdateNoticeTests.Register(runner);
// M2: large projects.
LargeProjectTests.Register(runner);
// 227 A: the Library ordered by a header.
LibraryOrderTests.Register(runner);
// M8: the assistant.
AssistantTests.Register(runner);
AssistantTests.RegisterTalk(runner);
AssistantTests.RegisterDraft(runner);
// M6.2: wiki pages and searches for a template, against a fake wiki.
WikiTests.Register(runner);
AssistantTests.RegisterWeb(runner);
// D283: beyond Clipper's wikis.
BeyondTests.Register(runner);
AssistantTests.RegisterBeyond(runner);
// D297: the whole conversation, also when it searches.
AssistantTests.RegisterMemory(runner);
// D298: files taken out of a project, or excluded, by name or by a rule.
AssistantFilesTests.Register(runner);
AssistantFileWordsTests.Register(runner);
AssistantLookTests.Register(runner);
AssistantItselfTests.Register(runner);
SourcePackage.Register(runner);
// D292: images with a question.
AssistantImageTests.Register(runner);
// M5: a project duplicated by parts.
DuplicateTests.Register(runner);
RepeatsTests.Register(runner);
// L1: the Engine and the Host on Windows and Linux.
PlatformTests.Register(runner);
// L2: what the Host adds for the web client.
WebTests.Register(runner);
WebGeneration.Register(runner);
return await runner.RunAsync(args);
