using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;
using System.Formats.Tar;
using System.IO.Compression;
using System.Net;
using System.Text;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.FileSystem;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Media;
using CrossVoiceClipper.Engine.Infrastructure.Models;
using CrossVoiceClipper.Engine.Infrastructure.Platform;
using CrossVoiceClipper.Engine.Infrastructure.Reports;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.Tests;

/// <summary>Slice L1 (D140): the Engine and the Host on Windows and Linux. The platform adapters' logic that is not a system
/// call is checked here on any OS (Linux's mounts, documents folder and system name, driver versions, the Trash's layout,
/// the Linux archives, the CUDA library path, the parent-death wrapper), with the catalog per OS, the report redactor's Linux
/// paths and the loopback transport's protections. Running the system calls themselves needs Linux (the Kubuntu PC).</summary>
static class PlatformTests
{
    /// <summary>The fingerprints of the Windows packages at S10 (`caf9272`): a Windows installation must find them unchanged.</summary>
    static readonly Dictionary<string, string> WindowsFingerprintsAtS10 = new()
    {
        ["engine.python"] = "c3988880d36c617373b078ae0158456b85cdbe5055f6b907340f605e34b13dda",
        ["engine.packages"] = "4c1d28d66400d760e532c9f07d8758d5dfc176d1e439588f7ab6febff881a3e5",
        ["engine.llama"] = "a0d2c199d49ecc3ded8a6a6feef7a30f28ecaf2d3bbb88db46d2233466847852",
        ["tools.ffmpeg"] = "0b569101cf19570fd7a9e5cc540cf30fcddd7c62e0f503d9c92e3f358923a829",
        ["tools.deno"] = "fe69ead41f7b46f2c778342d008fa78220756e67a6b1232e982bddbb39125a96",
        ["tools.ytdlp"] = "90adcaae03f8381062ab67145e04df9f6d925d2fb7b9ad6e1dbf388593f2f466",
        ["audio.transcription"] = "b915bfa30431dbfea305735a7d4c581d81af5f31fb8549e8d16a35e8d1c2bc86",
        ["audio.voices"] = "d42da412efc73f9e5e0153cf6d2cb3743e072f56aba2e6d434017d8f0e98a83a",
        // S11.1: AST alone; the unused laughter ResNet left the package (S10's was 935e0d17…).
        ["audio.sounds"] = "dfe486dbd568a091561cfe01b0a81ee7f03da95f93b1656dace1573c79c5ff0d",
        ["audio.denoise"] = "e8d106f15254f5e4893b54d0aa2c62b88adbe2594016d540e67ab64565e58030",
    };

    /// <summary>The argument that makes the test program the parent-death check's helper.</summary>
    public const string ParentDeathHelperArgument = "--child-dies-with-parent";

    /// <summary>The helper of the parent-death check (Linux): it starts a long «sleep» as the Host starts its children, writes
    /// the child's process id, and waits until it is killed.</summary>
    public static int ParentDeathHelper(string pidFile)
    {
        using var child = ChildProcessJob.Start(new ProcessStartInfo("/bin/sleep") { UseShellExecute = false, ArgumentList = { "120" } })!;
        File.WriteAllText(pidFile + ".tmp", child.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
        File.Move(pidFile + ".tmp", pidFile);
        Thread.Sleep(Timeout.Infinite);
        return 0;
    }

    public static void Register(TestRunner t)
    {
        t.Add("platform: names follow Windows' rules on every OS (L1, D140)", () =>
        {
            foreach (var c in "<>:\"/\\|?*\0\u0001\u001f")
                Assert.True(ProjectName.IsInvalidNameChar(c), $"U+{(int)c:X4} is refused");
            foreach (var c in "aZ09 -_.,'()ñ«»")
                Assert.True(!ProjectName.IsInvalidNameChar(c), $"«{c}» is allowed");
            if (OperatingSystem.IsWindows())
                Assert.True(Path.GetInvalidFileNameChars().All(ProjectName.IsInvalidNameChar), "the same set Windows refuses");
            Assert.Equal("Opus OGG", ExportNames.FolderName("Opus: OGG"), "an export folder name without «:», on any OS");
            Assert.Equal("Mando S1", ExportNames.FolderName("Mando/S1"), "nor «/»");
        });

        t.Add("platform: a Linux folder's mount point, from mountinfo (L1)", () =>
        {
            const string mountinfo = """
                22 1 8:2 / / rw,relatime shared:1 - ext4 /dev/nvme0n1p2 rw
                25 22 8:3 / /home rw,relatime shared:2 - ext4 /dev/nvme0n1p3 rw
                31 22 8:17 / /media/ana/Disco\0402 rw,nosuid,nodev shared:20 - ntfs3 /dev/sdb1 rw
                32 25 8:3 /ana/Biblioteca /mnt/biblioteca rw,relatime shared:2 - ext4 /dev/nvme0n1p3 rw
                """;
            var points = LinuxSystem.ParseMountPoints(mountinfo);
            Assert.Equal("/,/home,/media/ana/Disco 2,/mnt/biblioteca", string.Join(",", points), "the mount points, escapes undone");
            Assert.Equal("/home", LinuxSystem.LongestMountPoint("/home/ana/Vídeos", points), "the longest mount that holds it");
            Assert.Equal("/media/ana/Disco 2", LinuxSystem.LongestMountPoint("/media/ana/Disco 2/Clipper", points), "a mount with a space");
            Assert.Equal("/", LinuxSystem.LongestMountPoint("/homework/x", points), "a name that only starts like a mount is not in it");
            Assert.Equal("/mnt/biblioteca", LinuxSystem.LongestMountPoint("/mnt/biblioteca", points), "the mount point itself");
            // A bind mount of /home's disk is a mount point of its own: Linux's rename does not cross it, so a move copies.
            Assert.True(LinuxSystem.LongestMountPoint("/mnt/biblioteca/a", points) != LinuxSystem.LongestMountPoint("/home/ana/a", points),
                "a bind mount of the same disk is another volume");
            if (OperatingSystem.IsWindows())
                Assert.Equal(Path.GetPathRoot(Path.GetTempPath())!.TrimEnd('\\'), Folders.VolumeLabel(Path.GetTempPath()), "Windows' «drive» in messages, as before");
        });

        t.Add("platform: the documents folder from user-dirs.dirs and the system's name from os-release (L1)", () =>
        {
            const string dirs = "# written by xdg-user-dirs-update\nXDG_DESKTOP_DIR=\"$HOME/Escritorio\"\nXDG_DOCUMENTS_DIR=\"$HOME/Documentos\"\n";
            Assert.Equal("/home/ana/Documentos", LinuxSystem.DocumentsFromUserDirs(dirs, "/home/ana"), "a Spanish desktop's documents folder");
            Assert.Equal("/srv/docs", LinuxSystem.DocumentsFromUserDirs("XDG_DOCUMENTS_DIR=\"/srv/docs/\"", "/home/ana"), "an absolute folder");
            Assert.Equal(null, LinuxSystem.DocumentsFromUserDirs("XDG_DOCUMENTS_DIR=\"$HOME/\"", "/home/ana"), "the home itself means none");
            Assert.Equal(null, LinuxSystem.DocumentsFromUserDirs("XDG_MUSIC_DIR=\"$HOME/Música\"", "/home/ana"), "no documents line");
            const string release = "NAME=\"Ubuntu\"\nVERSION=\"24.04.3 LTS (Noble Numbat)\"\nID=ubuntu\nPRETTY_NAME=\"Ubuntu 24.04.3 LTS\"\n";
            Assert.Equal("Ubuntu 24.04.3 LTS", LinuxSystem.PrettyName(release), "PRETTY_NAME");
            Assert.Equal("Kubuntu 26.04", LinuxSystem.PrettyName("NAME=Kubuntu\nVERSION=26.04\n"), "NAME and VERSION without PRETTY_NAME");
            Assert.Equal(null, LinuxSystem.PrettyName("# nothing\n"), "nothing known");
        });

        t.Add("platform: driver versions compare part by part, with each OS's floor (L1)", () =>
        {
            Assert.True(GpuRequirement.DriverAtLeast("572.61", GpuRequirement.MinWindowsDriver), "Windows' floor itself");
            Assert.True(GpuRequirement.DriverAtLeast("581.08", GpuRequirement.MinWindowsDriver), "a later Windows driver");
            Assert.True(!GpuRequirement.DriverAtLeast("572.16", GpuRequirement.MinWindowsDriver), "an earlier one of the same branch");
            Assert.True(!GpuRequirement.DriverAtLeast("560.94", GpuRequirement.MinWindowsDriver), "an older branch");
            Assert.True(GpuRequirement.DriverAtLeast("570.124.06", GpuRequirement.MinLinuxDriver), "Linux's floor itself, in three parts");
            Assert.True(GpuRequirement.DriverAtLeast("580.95.05", GpuRequirement.MinLinuxDriver), "a later Linux driver");
            Assert.True(!GpuRequirement.DriverAtLeast("570.86.16", GpuRequirement.MinLinuxDriver), "an earlier one of the same branch");
            Assert.True(!GpuRequirement.DriverAtLeast("575.x", GpuRequirement.MinLinuxDriver) && !GpuRequirement.DriverAtLeast(null, "1"), "not a version");
            const long gib8 = 8L * 1024 * 1024 * 1024;
            Assert.Equal(GpuStatus.Compatible, GpuRequirement.Evaluate("NVIDIA GeForce RTX 3080", gib8 + gib8 / 4, "580.95.05", "8.6", GpuRequirement.MinLinuxDriver),
                "my RTX 3080 on a current Kubuntu driver");
            Assert.Equal(GpuStatus.DriverTooOld, GpuRequirement.Evaluate("NVIDIA GeForce RTX 3080", gib8 + gib8 / 4, "550.120", "8.6", GpuRequirement.MinLinuxDriver),
                "an old Linux driver");
            Assert.Equal(OperatingSystem.IsWindows() ? "572.61" : "570.124.06", GpuRequirement.MinDriverVersion, "this OS's floor");
            Assert.Equal(GpuStatus.DriverTooOld, NvidiaSmiProbe.ParseLegacy("NVIDIA GeForce RTX 3070, 8192, 1.0").Status, "an old driver without compute_cap");
        });

        t.Add("platform: nvidia-smi's compute processes give a process's GPU memory (L1)", () =>
        {
            const string csv = "4120, 2930\n977, 512\n4120, 100\n";
            Assert.Equal(3030L * 1024 * 1024, ProcessGpuMemory.ParseComputeApps(csv, 4120), "summed over the cards it uses");
            Assert.Equal(null, ProcessGpuMemory.ParseComputeApps(csv, 5), "a process that is not listed");
            Assert.Equal(null, ProcessGpuMemory.ParseComputeApps("No running processes found\n", 4120), "nothing running");
        });

        t.Add("platform: the freedesktop.org Trash moves an item into its own mount's Trash, with its .trashinfo (L1)", () =>
        {
            using var temp = new TempDir();
            var home = temp.Sub("home");
            var other = temp.Sub("disco");
            Directory.CreateDirectory(home);
            Directory.CreateDirectory(other);
            var homeTrash = Path.Combine(home, ".local", "share", "Trash");
            string? MountOf(string path) => path.StartsWith(other, StringComparison.OrdinalIgnoreCase) ? other
                : path.StartsWith(temp.Path, StringComparison.OrdinalIgnoreCase) ? temp.Path : null;
            var time = new ManualTime(new DateTimeOffset(2026, 12, 8, 13, 45, 7, TimeSpan.Zero));
            var trash = new FreedesktopTrash(homeTrash, MountOf, 1000, time);

            var project = Path.Combine(home, "Biblioteca", "Mis cosas");
            Directory.CreateDirectory(project);
            File.WriteAllText(Path.Combine(project, "clipper-project.db"), "x");
            Assert.True(trash.Check(project, 1L << 40).Fits, "the home's mount has a Trash, with no size limit");
            trash.Recycle(project);
            Assert.True(!Directory.Exists(project) && File.Exists(Path.Combine(homeTrash, "files", "Mis cosas", "clipper-project.db")), "moved, whole");
            var info = File.ReadAllText(Path.Combine(homeTrash, "info", "Mis cosas.trashinfo"));
            Assert.True(info.StartsWith("[Trash Info]\nPath=", StringComparison.Ordinal) && info.Contains("Mis%20cosas\n", StringComparison.Ordinal), "the original path, percent-encoded: " + info);
            Assert.True(info.Contains("\nDeletionDate=" + time.GetLocalNow().ToString("yyyy-MM-dd'T'HH':'mm':'ss", System.Globalization.CultureInfo.InvariantCulture) + "\n", StringComparison.Ordinal), "the deletion date");

            Directory.CreateDirectory(project);
            trash.Recycle(project);
            Assert.True(Directory.Exists(Path.Combine(homeTrash, "files", "Mis cosas.2")) && File.Exists(Path.Combine(homeTrash, "info", "Mis cosas.2.trashinfo")),
                "a second item of the same name gets the next free name");

            var export = Path.Combine(other, "Exportaciones", "Mando_saludo1.wav");
            Directory.CreateDirectory(Path.GetDirectoryName(export)!);
            File.WriteAllText(export, "wav");
            trash.RecycleFiles([export]);
            var mountTrash = Path.Combine(other, ".Trash-1000");
            Assert.True(!File.Exists(export) && File.Exists(Path.Combine(mountTrash, "files", "Mando_saludo1.wav")), "another mount's item goes to that mount's .Trash-$uid");
            Assert.True(File.ReadAllText(Path.Combine(mountTrash, "info", "Mando_saludo1.wav.trashinfo")).Contains("Path=Exportaciones/Mando_saludo1.wav\n", StringComparison.Ordinal),
                "its path is written relative to the mount");

            var nowhere = Path.Combine(Path.GetTempPath(), "clipper-no-mount-" + Guid.NewGuid().ToString("N"));
            Assert.Equal(ErrorCodes.RecycleBinUnavailable, trash.Check(nowhere, 1).ReasonCode, "a mount that cannot be told has no Trash");
            Assert.Fails(ErrorCodes.RecycleBinUnavailable, () => trash.Recycle(nowhere));
        });

        t.Add("platform: the Linux engine's archives are read by their content (L1)", () =>
        {
            using var temp = new TempDir();
            // llama.cpp's Linux layout: one «llama-b<build>» folder with the server and its libraries.
            var llama = temp.Sub("llama.tar.gz");
            using (var file = File.Create(llama))
            using (var gzip = new GZipStream(file, CompressionLevel.Fastest))
            using (var writer = new TarWriter(gzip, TarEntryFormat.Pax))
            {
                foreach (var name in new[] { "llama-b13030/llama-server", "llama-b13030/libggml-vulkan.so", "llama-b13030/LICENSE" })
                    writer.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, name) { DataStream = new MemoryStream(Encoding.ASCII.GetBytes(name)) });
            }
            Assert.Equal(Archives.Kind.TarGz, Archives.Detect(llama), "gzip by its first bytes");
            var extracted = temp.Sub("llama");
            Archives.ExtractAll(llama, extracted);
            Assert.Equal(Path.Combine(extracted, "llama-b13030"), EngineInstaller.LlamaFolderIn(extracted, "llama-server"), "the folder that holds llama-server");
            Assert.True(File.Exists(Path.Combine(extracted, "llama-b13030", "libggml-vulkan.so")), "its libraries next to it");

            // BtbN's FFmpeg layout, compressed with xz: only the two programs and the license are taken.
            var xz = Path.Combine(AppContext.BaseDirectory, "Fixtures", "linux-archives", "ffmpeg-fixture.tar.xz");
            Assert.Equal(Archives.Kind.TarXz, Archives.Detect(xz), "xz by its first bytes");
            var ffmpeg = temp.Sub("ffmpeg");
            Directory.CreateDirectory(ffmpeg);
            EngineInstaller.ExtractFfmpeg(xz, ffmpeg, "ffmpeg", "ffprobe");
            Assert.Equal("LICENSE,ffmpeg,ffprobe", string.Join(",", Directory.GetFiles(ffmpeg).Select(Path.GetFileName).Order(StringComparer.Ordinal)),
                "no ffplay and no documents");
            Assert.Equal("fixture ffprobe\n", File.ReadAllText(Path.Combine(ffmpeg, "ffprobe")), "the program's bytes");

            // The same choice from a zip, as Windows' FFmpeg comes.
            var zip = temp.Sub("ffmpeg.zip");
            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
                foreach (var name in new[] { "ffmpeg-9.0.2/bin/ffmpeg.exe", "ffmpeg-9.0.2/bin/ffprobe.exe", "ffmpeg-9.0.2/bin/ffplay.exe", "ffmpeg-9.0.2/LICENSE" })
                    using (var stream = archive.CreateEntry(name).Open()) stream.Write(Encoding.ASCII.GetBytes(name));
            var windows = temp.Sub("ffmpeg-windows");
            Directory.CreateDirectory(windows);
            Assert.Equal(Archives.Kind.Zip, Archives.Detect(zip), "a zip by its first bytes");
            EngineInstaller.ExtractFfmpeg(zip, windows, "ffmpeg.exe", "ffprobe.exe");
            Assert.Equal("LICENSE,ffmpeg.exe,ffprobe.exe", string.Join(",", Directory.GetFiles(windows).Select(Path.GetFileName).Order(StringComparer.Ordinal)), "from a zip too");
            var missing = temp.Sub("missing");
            Directory.CreateDirectory(missing);
            Assert.Fails(ErrorCodes.ModelsInstallFailed, () => EngineInstaller.ExtractFfmpeg(xz, missing, "ffmpeg.exe", "ffprobe.exe"));
        });

        t.Add("platform: the engine's CUDA libraries go on LD_LIBRARY_PATH from its nvidia wheels (L1)", () =>
        {
            using var temp = new TempDir();
            var python = temp.Sub("python");
            var site = Path.Combine(python, "lib", "python3.13", "site-packages", "nvidia");
            foreach (var package in new[] { "cudnn", "cublas", "cuda_runtime" }) Directory.CreateDirectory(Path.Combine(site, package, "lib"));
            Directory.CreateDirectory(Path.Combine(site, "no_lib_here"));
            var folders = ChildEnvironment.CudaLibraryFolders(Path.Combine(python, "bin", "python3"));
            Assert.Equal("cublas,cuda_runtime,cudnn", string.Join(",", folders.Select(f => Path.GetFileName(Path.GetDirectoryName(f)))), "every nvidia wheel's lib folder, in order");
            var start = new ProcessStartInfo("python3");
            start.Environment["LD_LIBRARY_PATH"] = "/opt/other";
            ChildEnvironment.AddCudaLibraries(start, Path.Combine(python, "bin", "python3"));
            if (OperatingSystem.IsWindows())
                Assert.Equal("/opt/other", start.Environment["LD_LIBRARY_PATH"], "Windows' torch wheel carries its CUDA libraries: nothing added");
            else
                Assert.Equal(string.Join(':', folders) + ":/opt/other", start.Environment["LD_LIBRARY_PATH"], "first, before what was there");
            ChildEnvironment.IsolatePython(start);
            Assert.Equal(OperatingSystem.IsWindows() ? "NUL" : "/dev/null", start.Environment["PIP_CONFIG_FILE"], "the OS's null device for pip's settings");
        });

        t.Add("platform: on Windows the engine never sees a CUDA Toolkit on the PC, only its torch wheel's libraries", () =>
        {
            using var temp = new TempDir();
            var toolkit = temp.Sub("CUDA/v12.8/bin");
            var other = temp.Sub("tools");
            Directory.CreateDirectory(toolkit);
            Directory.CreateDirectory(other);
            File.WriteAllText(Path.Combine(toolkit, "cublas64_12.dll"), "");
            var start = new ProcessStartInfo("python.exe");
            start.Environment.Clear();
            start.Environment["Path"] = string.Join(Path.PathSeparator, other, toolkit, "", Path.Combine(temp.Path, "missing"));
            start.Environment["CUDA_PATH"] = toolkit;
            start.Environment["CUDA_PATH_V12_8"] = toolkit;
            start.Environment["CUDA_VISIBLE_DEVICES"] = "GPU-1";
            ChildEnvironment.AddCudaLibraries(start, Path.Combine(temp.Path, "python", "python.exe"));
            if (OperatingSystem.IsWindows())
            {
                Assert.Equal(string.Join(Path.PathSeparator, other, "", Path.Combine(temp.Path, "missing")), start.Environment["Path"],
                    "the folder with cuBLAS is gone, the rest kept in order");
                Assert.Equal("CUDA_VISIBLE_DEVICES,Path", string.Join(",", start.Environment.Keys.Order(StringComparer.Ordinal)), "no CUDA_PATH*; the chosen card stays");
            }
            else
                Assert.Equal(toolkit, start.Environment["CUDA_PATH"], "Linux keeps its environment");
        });

        t.AddWindows("platform: the Visual C++ runtime goes next to the engine's programs when missing or older", () =>
        {
            using var temp = new TempDir();
            var source = temp.Sub("vcruntime");
            var python = temp.Sub("python");
            Directory.CreateDirectory(source);
            Directory.CreateDirectory(python);
            File.WriteAllText(Path.Combine(source, "msvcp140.dll"), "ours");
            File.WriteAllText(Path.Combine(source, "vcruntime140.dll"), "ours too");
            File.WriteAllText(Path.Combine(python, "vcruntime140.dll"), "python's older one");
            File.WriteAllText(Path.Combine(source, "readme.txt"), "not a dll");
            var exe = Path.Combine(python, "python.exe");
            VcRuntime.PlaceNextTo(exe, Path.Combine(temp.Path, "nowhere"));
            Assert.True(!File.Exists(Path.Combine(python, "msvcp140.dll")), "no program copy (a development build): nothing placed");
            VcRuntime.PlaceNextTo(exe, source);
            Assert.Equal("ours", File.ReadAllText(Path.Combine(python, "msvcp140.dll")), "a missing DLL is copied");
            Assert.Equal("ours too", File.ReadAllText(Path.Combine(python, "vcruntime140.dll")), "a different one without a version is replaced");
            Assert.True(!File.Exists(Path.Combine(python, "readme.txt")), "only DLLs");
            Assert.True(!Directory.EnumerateFiles(python, "*.new").Any(), "no temporary file left");
            var placed = File.GetLastWriteTimeUtc(Path.Combine(python, "msvcp140.dll"));
            VcRuntime.PlaceNextTo(exe, source);
            Assert.Equal(placed, File.GetLastWriteTimeUtc(Path.Combine(python, "msvcp140.dll")), "the same file is left alone");
            var kernel = Path.Combine(Environment.SystemDirectory, "kernel32.dll");
            Assert.True(!VcRuntime.Older(kernel, kernel), "the same version is not older");
        });

        t.Add("platform: on Linux a child starts through setpriv with the parent-death signal (L1)", () =>
        {
            var start = new ProcessStartInfo("/home/ana/.local/share/CrossVoiceClipper/models/engine/llama/llama-server")
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                WorkingDirectory = "/home/ana/.local/share/CrossVoiceClipper/models/engine/llama",
            };
            foreach (var a in new[] { "-m", "/models/Qwen 3.5 4B.gguf", "--port", "41234" }) start.ArgumentList.Add(a);
            start.Environment.Clear();
            start.Environment["CUDA_VISIBLE_DEVICES"] = "GPU-1";
            var wrapped = ChildProcessJob.WithParentDeathSignal(start);
            Assert.Equal("/usr/bin/setpriv", wrapped.FileName, "setpriv");
            Assert.Equal("--pdeathsig|KILL|--|" + start.FileName + "|-m|/models/Qwen 3.5 4B.gguf|--port|41234", string.Join("|", wrapped.ArgumentList),
                "the signal, then the program and its arguments as they were");
            Assert.True(wrapped.RedirectStandardOutput && wrapped.RedirectStandardError && !wrapped.RedirectStandardInput && wrapped.WorkingDirectory == start.WorkingDirectory,
                "the same streams and folder");
            Assert.True(wrapped.Environment.Count == 1 && wrapped.Environment["CUDA_VISIBLE_DEVICES"] == "GPU-1", "the same environment, nothing more");
        });

        t.Add("platform: yt-dlp's release program for this OS, in the same signed checksums (L1)", () =>
        {
            var sums = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "yt-dlp-2026.10.26", "SHA2-256SUMS"));
            Assert.Equal("767ba9dce7052aa196f8b12652f433d76de128ba168966fa84b6394d5e6c6795", YtDlpUpdater.ExpectedHash(sums, "yt-dlp_linux"), "Linux's line");
            Assert.Equal(OperatingSystem.IsWindows() ? "yt-dlp.exe" : "yt-dlp_linux", YtDlpUpdater.Asset, "this OS's program");
            Assert.Equal(OperatingSystem.IsWindows() ? "ffmpeg.exe" : "ffmpeg", ModelStore.Program("ffmpeg"), "this OS's program names");
        });

        t.Add("models: the catalog per OS keeps Windows' packages as they were at S10 (L1)", () =>
        {
            var all = ModelCatalog.LoadEmbeddedAll();
            var windows = all.ForOs("windows");
            var needed10 = windows.Packages.Where(p => !p.Optional).ToList();
            Assert.Equal(string.Join(",", WindowsFingerprintsAtS10.Keys), string.Join(",", needed10.Select(p => p.Id)), "Windows' packages, in S10's order");
            Assert.Equal("audio.echo", string.Join(",", windows.Packages.Skip(needed10.Count).Select(p => p.Id)), "and after them the ones only an option uses (D318)");
            foreach (var package in needed10)
                Assert.Equal(WindowsFingerprintsAtS10[package.Id], package.Fingerprint, package.Id + " keeps S10's fingerprint");
            var linux = all.ForOs("linux");
            Assert.Equal(string.Join(",", windows.Packages.Select(p => p.Id)), string.Join(",", linux.Packages.Select(p => p.Id)), "Linux has the same packages");
            foreach (var package in linux.Packages)
            {
                var twin = windows.Package(package.Id);
                if (package.Group == ModelGroups.Audio)
                {
                    Assert.True(package.Os is null && ReferenceEquals(package, twin), package.Id + " is shared");
                    continue;
                }
                Assert.True(package.Os == "linux" && package.Fingerprint != twin.Fingerprint, package.Id + " is Linux's own");
                Assert.True(package.Files.All(f => f.Url.StartsWith("https://", StringComparison.Ordinal) && f.Size > 0 && f.Sha256.Length == 64
                    && f.Sha256.All(Uri.IsHexDigit)), package.Id + ": every file pinned by its size and SHA-256");
            }
            var wheels = linux.Package(ModelCatalog.WheelsPackage);
            string[] needed = ["torch-2.8.0%2Bcu128-cp313-cp313-manylinux", "ctranslate2-4.8.3-cp313-cp313-manylinux", "nvidia_cublas_cu12-", "nvidia_cudnn_cu12-9", "triton-"];
            foreach (var name in needed)
                Assert.True(wheels.Files.Any(f => Path.GetFileName(f.Path).StartsWith(name.Replace("%2B", "+"), StringComparison.Ordinal)
                    || f.Url.Contains(name, StringComparison.Ordinal)), "the Linux lock has " + name);
            Assert.True(wheels.Files.All(f => !f.Url.Contains("win_amd64", StringComparison.Ordinal)) && wheels.Lock!.Count == wheels.Files.Count,
                "no Windows wheel, and one lock line per wheel");
            Assert.True(!wheels.Lock!.Any(l => l.StartsWith("colorama==", StringComparison.Ordinal)), "markers evaluated for Linux: no Windows-only package");
            Assert.True(ModelCatalog.LoadEmbedded().Packages.All(p => p.Os is null || p.Os == ModelCatalog.CurrentOs), "this OS sees only its own packages");
        });

        t.Add("reports: Linux paths, the home and the user are replaced (L1)", () =>
        {
            var redactor = new ReportRedactor(ReportTests.Words,
                [("/media/ana/Disco/Clipper", "library"), ("/home/ana/.local/share/CrossVoiceClipper", "$CROSSVOICE_CLIPPER_DATA"), ("/home/ana", "$HOME")],
                [("Mandalorian", "project"), ("Temporada 2", "source")], "ana", "kubuntu-3080", unixPaths: true);
            var args = redactor.Args("source.origin_lost", new Dictionary<string, string> { ["path"] = "/home/ana/Vídeos/Temporada 2", ["name"] = "Temporada 2" });
            Assert.Equal("$HOME/Vídeos/‹fuente 1›", args["path"], "under the home, with «/»");
            var quoted = redactor.Text("System.IO.FileNotFoundException: Could not find file '/home/ana/Vídeos/The Child Returns.mkv'.");
            Assert.Equal("System.IO.FileNotFoundException: Could not find file '$HOME/Vídeos/‹archivo 1›'.", quoted, "a quoted path, whole");
            var unquoted = redactor.Text("IOException: /media/ana/Disco/Clipper/Mandalorian/clips/0f3c9a6e5b7d4c21.wav is used by another process");
            Assert.Equal("IOException: ‹biblioteca›/‹proyecto 1›/clips/0f3c9a6e5b7d4c21.wav is used by another process", unquoted, "the library and the project");
            var unknown = redactor.Path("/srv/grabaciones/Mis sesiones/sesion 1.flac");
            Assert.Equal("/srv/‹carpeta 1›/‹carpeta 2›/‹archivo 2›", unknown, "an unknown path keeps only Linux's own folders");
            var data = redactor.Text("SQLite Error 5 at /home/ana/.local/share/CrossVoiceClipper/clipper.db");
            Assert.Equal("SQLite Error 5 at $CROSSVOICE_CLIPPER_DATA/clipper.db", data, "Clipper's data folder");
            Assert.Equal("‹usuario› on ‹equipo›", redactor.Text("ana on kubuntu-3080"), "the Linux user and computer");
            foreach (var kept in new[] { "https://example.com/status/v1 answered 503", "either and/or both", "3 / 5 done", "ratio 1/2" })
                Assert.Equal(kept, redactor.Text(kept), "not a path: " + kept);
            // Review of L1: a path written from the home («~») or as a file address.
            Assert.Equal("Opened ~/Vídeos/‹carpeta 3›/‹archivo 3›", redactor.Text("Opened ~/Vídeos/Temporada 1/ep1.mkv"), "a path from «~»");
            Assert.Equal("Could not open 'file://$HOME/Vídeos/‹archivo 4›'", redactor.Text("Could not open 'file:///home/ana/Vídeos/Escena final.mkv'"),
                "a file address, quoted");
            Assert.Equal("see file://$HOME/‹carpeta 4›", redactor.Text("see file:///home/ana/Sesiones"), "a file address, unquoted");
            Assert.Equal("~/‹carpeta 5›", redactor.Args("source.origin_lost", new Dictionary<string, string> { ["path"] = "~/Proyectos" })["path"], "an argument from «~»");
            // A Windows report reads exactly as at S10: no Linux rule there.
            var windows = new ReportRedactor(ReportTests.Words, [], [], null, null, unixPaths: false);
            foreach (var text in new[] { "GET '/api/projects' failed", "at /_/src/CrossVoiceClipper.Engine/Domain/ExportNames.cs:line 12", "files/share" })
                Assert.Equal(text, windows.Text(text), "Windows leaves «/» texts as they were: " + text);
        });

        t.Add("host: the loopback transport needs its key, refuses other hosts and origins, and sends no CORS (L1)", async () =>
        {
            using var temp = new TempDir();
            var clock = new ManualTime(DateTimeOffset.UtcNow);
            await using var app = HostApp.Build(new ClipperHostOptions { Loopback = true, Engine = new EngineOptions { DataDirectory = temp.Sub("data"), Time = clock } });
            await app.StartAsync();
            var endpoint = LoopbackGate.Endpoint(app)!;
            var gate = app.Services.GetRequiredService<LoopbackGate>();
            Assert.Equal("127.0.0.1", endpoint.Address.Host, "127.0.0.1 only");
            Assert.True(endpoint.Address.Port > 0 && endpoint.Key.Length >= 43, "a port the system picked and a 32-byte key");
            var self = $"http://127.0.0.1:{endpoint.Address.Port}";
            using var http = new HttpClient(new SocketsHttpHandler { UseCookies = false, AllowAutoRedirect = false, UseProxy = false }) { BaseAddress = endpoint.Address };
            var cookie = ApiInfo.LoopbackCookie(endpoint.Address.Port) + "=" + endpoint.Key;
            async Task<HttpResponseMessage> Send(HttpMethod method, string path, string? withCookie = null, string? origin = null, string? host = null)
            {
                using var request = new HttpRequestMessage(method, path);
                if (withCookie is not null) request.Headers.Add("Cookie", withCookie);
                if (origin is not null) request.Headers.Add("Origin", origin);
                if (host is not null) request.Headers.Host = host;
                return await http.SendAsync(request);
            }

            Assert.Equal(HttpStatusCode.Unauthorized, (await Send(HttpMethod.Get, "api/status")).StatusCode, "no cookie, no API");
            Assert.Equal(HttpStatusCode.Unauthorized, (await Send(HttpMethod.Get, "api/status", ApiInfo.LoopbackCookie(endpoint.Address.Port) + "=wrong")).StatusCode, "a wrong key");
            Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Get, "launch?key=wrong")).StatusCode, "a wrong launch");
            // L2 (D148 point 3): the launch address carries a one-time code, never the key.
            Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Get, "launch?key=" + Uri.EscapeDataString(endpoint.Key))).StatusCode, "the key no longer launches");
            Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Get, "launch?code=" + Uri.EscapeDataString(endpoint.Key))).StatusCode, "the key is not a code");
            var first = gate.NewLaunch(endpoint.Address);
            Assert.True(!first.Query.Contains(endpoint.Key, StringComparison.Ordinal), "the key is not in the launch address");
            var launch = await Send(HttpMethod.Get, first.PathAndQuery);
            Assert.Equal(HttpStatusCode.SeeOther, launch.StatusCode, "the launch sends the browser on");
            Assert.Equal("/", launch.Headers.Location?.OriginalString, "to the start, without the code");
            Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Get, first.PathAndQuery)).StatusCode, "a code works once");
            var late = gate.NewLaunch(endpoint.Address);
            clock.Now += LoopbackGate.LaunchLife + TimeSpan.FromSeconds(1);
            Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Get, late.PathAndQuery)).StatusCode, "a code expires after 60 s");
            var inTime = gate.NewLaunch(endpoint.Address);
            clock.Now += LoopbackGate.LaunchLife - TimeSpan.FromSeconds(1);
            Assert.Equal(HttpStatusCode.SeeOther, (await Send(HttpMethod.Get, inTime.PathAndQuery)).StatusCode, "a code works within 60 s");
            var set = string.Join(";", launch.Headers.GetValues("Set-Cookie")).ToLowerInvariant();
            Assert.True(set.Contains(cookie.ToLowerInvariant(), StringComparison.Ordinal) && set.Contains("httponly", StringComparison.Ordinal)
                && set.Contains("samesite=strict", StringComparison.Ordinal) && set.Contains("path=/", StringComparison.Ordinal), "an HttpOnly, SameSite=Strict cookie: " + set);
            Assert.Equal("no-store", launch.Headers.CacheControl?.ToString(), "the launch is never cached");
            var ok = await Send(HttpMethod.Get, "api/status", cookie);
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode, "the cookie opens the API");
            Assert.True(ok.Headers.TryGetValues("X-Content-Type-Options", out var sniff) && sniff.Single() == "nosniff"
                && ok.Headers.TryGetValues("X-Frame-Options", out var frames) && frames.Single() == "DENY"
                && ok.Headers.TryGetValues("Referrer-Policy", out var referrer) && referrer.Single() == "no-referrer", "no sniffing, frames or referrers");
            Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Get, "api/status", cookie, host: $"localhost:{endpoint.Address.Port}")).StatusCode,
                "another Host header (DNS rebinding)");
            Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Get, "api/status", cookie, host: $"clipper.example:{endpoint.Address.Port}")).StatusCode,
                "a name that resolves to 127.0.0.1");
            var foreign = await Send(HttpMethod.Post, "api/projects", cookie, origin: "https://evil.example");
            Assert.Equal(HttpStatusCode.Forbidden, foreign.StatusCode, "a change from another origin");
            Assert.True(!foreign.Headers.Contains("Access-Control-Allow-Origin"), "no CORS header");
            var preflight = await Send(HttpMethod.Options, "api/projects", origin: "https://evil.example");
            Assert.True(preflight.StatusCode == HttpStatusCode.Forbidden && !preflight.Headers.Contains("Access-Control-Allow-Origin"), "a preflight finds nothing");
            Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Get, "api/events", cookie, origin: "null")).StatusCode, "an opaque origin on the event stream");
            Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Get, "api/settings", cookie, origin: self)).StatusCode, "its own origin");
            // Review of L1: a page on another port of 127.0.0.1 is «same-site»; its image or audio requests carry the cookie and no
            // Origin, and are refused by what the browser says in Sec-Fetch-Site.
            async Task<HttpStatusCode> Site(string site, string path)
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, path);
                request.Headers.Add("Cookie", cookie);
                request.Headers.Add("Sec-Fetch-Site", site);
                using var response = await http.SendAsync(request);
                return response.StatusCode;
            }
            Assert.Equal(HttpStatusCode.Forbidden, await Site("same-site", "api/status"), "same-site, without Origin");
            Assert.Equal(HttpStatusCode.Forbidden, await Site("cross-site", "api/status"), "cross-site");
            Assert.Equal(HttpStatusCode.OK, await Site("same-origin", "api/status"), "same-origin");
            Assert.Equal(HttpStatusCode.SeeOther, await Site("none", gate.NewLaunch(endpoint.Address).PathAndQuery), "the user's own navigation to the launch address");
            Assert.Equal(HttpStatusCode.Forbidden, await Site("same-site", gate.NewLaunch(endpoint.Address).PathAndQuery), "a launch from a page on another port");

            // S11.1 (113 B): a used address the user navigated to says why, in the browser's language, and is still refused.
            async Task<(HttpStatusCode Status, string Type, string Body, string? Cookie)> Page(string path, string language)
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, path);
                request.Headers.Add("Sec-Fetch-Mode", "navigate");
                request.Headers.Add("Accept", "text/html,application/xhtml+xml");
                request.Headers.Add("Accept-Language", language);
                using var response = await http.SendAsync(request);
                return (response.StatusCode, response.Content.Headers.ContentType?.MediaType ?? "", await response.Content.ReadAsStringAsync(),
                    response.Headers.TryGetValues("Set-Cookie", out var c) ? string.Join(";", c) : null);
            }
            var used = await Page(first.PathAndQuery, "es-ES,es;q=0.9,en;q=0.5");
            Assert.Equal(HttpStatusCode.Forbidden, used.Status, "a used address is still refused");
            Assert.Equal("text/html", used.Type, "with a page");
            Assert.True(used.Body.Contains("Abre Clipper desde su acceso directo", StringComparison.Ordinal) && used.Body.Contains("Linux:", StringComparison.Ordinal),
                "in Spanish, with how to open a new tab");
            Assert.True(used.Cookie is null && !used.Body.Contains(endpoint.Key, StringComparison.Ordinal), "and no cookie or key");
            var bare = await Page("/", "en-US,en;q=0.8");
            Assert.True(bare.Status == HttpStatusCode.Unauthorized && bare.Body.Contains("Open Clipper from its shortcut", StringComparison.Ordinal),
                "the start without the cookie gets the page in English, still 401");
            Assert.Equal(0, (await (await Send(HttpMethod.Get, "api/status")).Content.ReadAsByteArrayAsync()).Length, "an API call without the cookie stays a bare 401");
            Assert.Equal(0, (await (await Send(HttpMethod.Get, first.PathAndQuery)).Content.ReadAsByteArrayAsync()).Length, "a launcher's request stays bare");
            Assert.Equal("es", LaunchPage.LanguageOf("es-419,en;q=0.5"), "Latin American Spanish");
            // I1 (D290, sheet 231): the browser's languages in order, the first one Clipper speaks.
            Assert.Equal("es", LaunchPage.LanguageOf("et-EE,es;q=0.5"), "the first one Clipper speaks");
            Assert.Equal("fr", LaunchPage.LanguageOf("fr-FR,es;q=0.5"), "French too, since I2");
            Assert.Equal("de", LaunchPage.LanguageOf("de-CH,en;q=0.5"), "Swiss German is German");
            Assert.Equal("en", LaunchPage.LanguageOf("et-EE,lv;q=0.5"), "none spoken: English");
            Assert.True(LaunchPage.Html("de").Contains("lang=\"de\"", StringComparison.Ordinal) && !LaunchPage.Html("de").Contains("Launch.Used.Title", StringComparison.Ordinal),
                "the page in German, with every text");
            Assert.Equal("en", LaunchPage.LanguageOf(null), "no header");
        });

        t.Add("client: the saved language is read before any Host, read-only, and a missing or broken database gives none (S11.1)", () =>
        {
            using var temp = new TempDir();
            var data = temp.Sub("data");
            Assert.Equal(null, SavedLanguage.Read(data), "no database");
            Assert.True(!(File.Exists(Path.Combine(data, "clipper.db"))), "nothing created");
            var engine = new ClipperEngine(new EngineOptions { DataDirectory = data });
            engine.SetLanguage("es");
            engine.ShutdownAsync().Wait();
            Assert.Equal("es", SavedLanguage.Read(data), "the saved language");
            var broken = temp.Sub("broken");
            Directory.CreateDirectory(broken);
            File.WriteAllText(Path.Combine(broken, "clipper.db"), "not a database");
            Assert.Equal(null, SavedLanguage.Read(broken), "a broken database");
        });

        t.Add("host: «--saved-language» prints the saved language for the Linux scripts and starts nothing (S11.3, D185)", async () =>
        {
            using var temp = new TempDir();
            var data = temp.Sub("data");
            async Task<string> Ask(string folder)
            {
                var output = new StringWriter();
                Assert.Equal(0, await HostProgram.RunAsync(["--saved-language", "--data", folder], output, TextWriter.Null), "exit code");
                return output.ToString().Trim();
            }
            Assert.Equal("", await Ask(data), "none before a first start");
            Assert.True(!Directory.Exists(data) || Directory.GetFileSystemEntries(data).Length == 0, "nothing created, no lock taken");
            var engine = new ClipperEngine(new EngineOptions { DataDirectory = data });
            engine.SetLanguage("en");
            await engine.ShutdownAsync();
            Assert.Equal("en", await Ask(data), "the saved language");
            Assert.True(!File.Exists(Path.Combine(data, "host.json")), "no Host note written");
        });

        t.Add("host: a loopback Host serves the API and its event stream to the typed client (L1)", async () =>
        {
            using var temp = new TempDir();
            await using var app = HostApp.Build(new ClipperHostOptions
            {
                Loopback = true,
                Engine = new EngineOptions { DataDirectory = temp.Sub("data"), RecycleBin = new FakeRecycleBin(temp.Sub("bin")) },
            });
            await app.StartAsync();
            var endpoint = LoopbackGate.Endpoint(app)!;
            using var client = new HostClient(endpoint.Address, endpoint.Key);
            Assert.Equal(null, client.PipeName, "a loopback client has no pipe");
            Assert.Equal(ApiInfo.Version, (await client.StatusAsync()).ApiVersion, "the API");
            await client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, temp.Sub("Biblioteca")));
            using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var received = new TaskCompletionSource<HostEventDto>();
            var listening = Task.Run(async () =>
            {
                await foreach (var item in client.EventsAsync(cancel.Token))
                    if (item.Kind == HostEventKinds.ProjectsChanged) { received.TrySetResult(item); return; }
            });
            await Task.Delay(300);
            var project = await client.CreateProjectAsync("Mando: S1");
            Assert.True(await Task.WhenAny(received.Task, Task.Delay(TimeSpan.FromSeconds(8))) == received.Task, "the event stream over loopback");
            Assert.Equal("Mando_ S1", (await client.ProjectAsync(project.Id)).FolderName, "Windows' folder rules, through the loopback Host");
            await Assert.FailsAsync(ErrorCodes.ProjectNameTaken, () => client.CreateProjectAsync("mando: s1"));
            cancel.Cancel();
            try { await listening; } catch (OperationCanceledException) { }
            using var stranger = new HostClient(endpoint.Address, "not-the-key");
            var refused = false;
            try { await stranger.StatusAsync(); }
            catch (HostApiException) { refused = true; }
            Assert.True(refused, "a client without the key gets nothing");
        });

        // ------------------------------------------------------------------ Linux's system calls, run on Linux only (review of L1)

        t.AddLinux("platform (Linux): volumes, links, real paths and free space from the system (L1)", () =>
        {
            if (OperatingSystem.IsWindows()) return;
            Assert.True(Posix.UserId() != 0, "run as a normal user: the permission tests mean nothing to root");
            using var temp = new TempDir();
            var volume = Folders.VolumeOf(temp.Path);
            Assert.True(volume is { } v && v.StartsWith('/') && v.Contains('|'), "a mount point and a device: " + volume);
            Assert.True(Folders.SameVolume(temp.Path, Path.Combine(temp.Path, "not", "yet")), "a folder that does not exist yet is on its parent's volume");
            Assert.True(Folders.VolumeLabel(temp.Path).StartsWith('/'), "the mount point names the volume in messages");
            var (free, total) = Folders.Space(Path.Combine(temp.Path, "new"));
            Assert.True(free is > 0 && total is > 0, "free and total space of the volume that holds it");
            var file = temp.Sub("model.gguf");
            File.WriteAllText(file, "gguf");
            var link = temp.Sub("model-link.gguf");
            Assert.True(Posix.Link(file, link) && File.ReadAllText(link) == "gguf", "a hard link");
            Assert.True(Posix.LinkCount(file) == 2 && ModelStore.LinkCount(link) == 2, "two names, as the store counts them");
            Assert.True(!Posix.Link(file, link), "a name that exists is refused");
            Assert.True(Posix.DeviceOf(file) is not null && Posix.DeviceOf(file) == Posix.DeviceOf(temp.Path), "one device");
            var folder = Directory.CreateDirectory(temp.Sub("a")).FullName;
            Assert.Equal(Posix.RealPath(folder), Posix.RealPath(Path.Combine(temp.Path, "a", "..", "a")), "«..» resolved");
            Assert.Equal(null, Posix.RealPath(temp.Sub("missing")), "nothing for a missing path");
            var name = LinuxSystem.SystemName();
            Assert.True(name.Contains("(Linux ", StringComparison.Ordinal), "the distribution and the kernel: " + name);
        });

        t.AddLinux("platform (Linux): a child started through setpriv dies with the process that started it (L1)", () =>
        {
            if (OperatingSystem.IsWindows()) return;
            Assert.True(File.Exists(ChildProcessJob.SetPriv), "util-linux's setpriv is there");
            using var temp = new TempDir();
            var pidFile = temp.Sub("child.pid");
            using var helper = Process.Start(new ProcessStartInfo(TestHost.Exe) { UseShellExecute = false, ArgumentList = { ParentDeathHelperArgument, pidFile } })!;
            var child = 0;
            try
            {
                var watch = Stopwatch.StartNew();
                while (!File.Exists(pidFile) && watch.Elapsed < TimeSpan.FromSeconds(30)) Thread.Sleep(50);
                Assert.True(File.Exists(pidFile), "the helper started its child");
                child = int.Parse(File.ReadAllText(pidFile), System.Globalization.CultureInfo.InvariantCulture);
                Assert.True(Alive(child), "the child runs");
                helper.Kill();
                helper.WaitForExit();
                watch.Restart();
                while (Alive(child) && watch.Elapsed < TimeSpan.FromSeconds(10)) Thread.Sleep(50);
                Assert.True(!Alive(child), "killed with its parent, as Windows' job object does");
            }
            finally
            {
                if (!helper.HasExited) helper.Kill();
                if (child > 0 && Alive(child))
                    try { Process.GetProcessById(child).Kill(); } catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { }
            }

            // A program that is not there or cannot run fails as it does on Windows, before setpriv.
            var plain = temp.Sub("plain");
            File.WriteAllText(plain, "not a program");
            File.SetUnixFileMode(plain, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            foreach (var program in new[] { temp.Sub("missing"), plain })
            {
                var refused = false;
                try { ChildProcessJob.Start(new ProcessStartInfo(program) { UseShellExecute = false })?.Dispose(); }
                catch (System.ComponentModel.Win32Exception) { refused = true; }
                Assert.True(refused, "refused before it starts: " + Path.GetFileName(program));
            }

            static bool Alive(int pid)
            {
                try
                {
                    var stat = File.ReadAllText($"/proc/{pid}/stat");
                    var state = stat[stat.LastIndexOf(')') + 2];
                    return state is not ('Z' or 'X');
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
            }
        });

        t.AddLinux("platform (Linux): the Trash with the system's own mount points (L1)", () =>
        {
            if (OperatingSystem.IsWindows()) return;
            using var temp = new TempDir();
            // A Trash of the test's own on the temporary folder's mount, never the user's.
            var trash = new FreedesktopTrash(temp.Sub("Trash"), LinuxSystem.MountPointOf, Posix.UserId(), TimeProvider.System);
            var project = Directory.CreateDirectory(temp.Sub("Mis cosas")).FullName;
            File.WriteAllText(Path.Combine(project, "clipper-project.db"), "x");
            Assert.True(trash.Check(project, 1).Fits, "the same mount as the Trash");
            trash.Recycle(project);
            Assert.True(!Directory.Exists(project) && File.Exists(Path.Combine(temp.Sub("Trash"), "files", "Mis cosas", "clipper-project.db")), "moved into it");
            var info = File.ReadAllText(Path.Combine(temp.Sub("Trash"), "info", "Mis cosas.trashinfo"));
            Assert.True(info.Contains("Path=" + FreedesktopTrash.TrashPath(project, null) + "\n", StringComparison.Ordinal), "its original path: " + info);
        });

        t.AddWindows("installer: the saved language reaches the installed copy's key, only from its own folder (S11.2, D179)", () =>
        {
            if (!OperatingSystem.IsWindows()) return;
            // A key of its own under the test's name, never the real uninstall key.
            var keyPath = @"Software\CrossVoiceClipperTests\" + Guid.NewGuid().ToString("N") + "_is1";
            var installed = Path.Combine(Path.GetTempPath(), "clipper-installed-" + Guid.NewGuid().ToString("N"));
            try
            {
                Assert.True(!InstalledCopy.SyncLanguage("es", installed, keyPath), "no installed copy: nothing written");
                using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(keyPath))
                {
                    key.SetValue("Inno Setup: App Path", installed);
                    key.SetValue("Inno Setup: Language", "en");
                }
                Assert.True(!InstalledCopy.SyncLanguage("es", Path.Combine(Path.GetTempPath(), "candidate"), keyPath), "another folder never writes");
                Assert.True(!InstalledCopy.SyncLanguage("xx", installed, keyPath), "a language Clipper does not ship never writes");
                Assert.True(!InstalledCopy.SyncLanguage(null, installed, keyPath), "no saved language never writes");
                Assert.True(InstalledCopy.SyncLanguage("es", installed + Path.DirectorySeparatorChar, keyPath), "the installed folder writes, with or without its last separator");
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(keyPath)!)
                    Assert.Equal("es", key.GetValue("Inno Setup: Language") as string, "the installer's language");
                Assert.True(!InstalledCopy.SyncLanguage("es", installed.ToUpperInvariant(), keyPath), "unchanged: written once");
                // I2: any language Clipper ships, by the installer's name for it.
                Assert.True(InstalledCopy.SyncLanguage("de", installed, keyPath), "German");
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(keyPath)!)
                    Assert.Equal("de", key.GetValue("Inno Setup: Language") as string, "German's name");
                Assert.True(InstalledCopy.InnoName("pt-BR") == "ptBR" && InstalledCopy.InnoName("zh-Hant") == "zhHant" && InstalledCopy.InnoName("nb-NO") == "nbNO", "without hyphens");
                Assert.Equal(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\{6821DCAD-1E58-4B86-A0DE-D49FF912B425}_is1", InstalledCopy.UninstallKey, "the installer's AppId (tools/release/clipper.iss)");
            }
            finally
            {
                Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(keyPath, throwOnMissingSubKey: false);
                using (var parent = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\CrossVoiceClipperTests"))
                    if (parent is { SubKeyCount: 0, ValueCount: 0 }) Microsoft.Win32.Registry.CurrentUser.DeleteSubKey(@"Software\CrossVoiceClipperTests", throwOnMissingSubKey: false);
            }
        });

        t.Add("host: a Host takes exactly one transport (L1)", () =>
        {
            using var temp = new TempDir();
            var engine = new EngineOptions { DataDirectory = temp.Sub("data") };
            var none = false;
            try { HostApp.Build(new ClipperHostOptions { Engine = engine }); }
            catch (ArgumentException) { none = true; }
            var both = false;
            try { HostApp.Build(new ClipperHostOptions { PipeName = "CrossVoiceClipper.Tests.both", Loopback = true, Engine = engine }); }
            catch (ArgumentException) { both = true; }
            Assert.True(none && both, "neither or both is refused");
            if (!OperatingSystem.IsWindows())
            {
                var refused = false;
                try { HostApp.Build(new ClipperHostOptions { PipeName = "CrossVoiceClipper.Tests.pipe", Engine = engine }); }
                catch (PlatformNotSupportedException) { refused = true; }
                Assert.True(refused, "no named pipe off Windows");
            }
        });
    }
}
