using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Media;
using Setup = CrossVoiceClipper.Tests.ExtractionTests.Setup;

namespace CrossVoiceClipper.Tests;

/// <summary>D254 (183 A, 184 A): a project's cover. The PNG a client sends read and written again with only its pixels, as Overlay's
/// import takes a cover; the cover kept in the project's folder, changed, removed and kept through a rename; and in the .cvo.</summary>
static class CoverTests
{
    static readonly byte[] Signature = [137, 80, 78, 71, 13, 10, 26, 10];

    static uint Crc(ReadOnlySpan<byte> bytes)
    {
        var crc = uint.MaxValue;
        foreach (var b in bytes)
        {
            crc ^= b;
            for (var bit = 0; bit < 8; bit++) crc = (crc >> 1) ^ (0xEDB88320u & (0u - (crc & 1)));
        }
        return ~crc;
    }

    static byte[] Chunk(string type, byte[] body)
    {
        var chunk = new byte[body.Length + 12];
        BinaryPrimitives.WriteUInt32BigEndian(chunk, (uint)body.Length);
        Encoding.ASCII.GetBytes(type).CopyTo(chunk, 4);
        body.CopyTo(chunk, 8);
        BinaryPrimitives.WriteUInt32BigEndian(chunk.AsSpan(8 + body.Length), Crc(chunk.AsSpan(4, body.Length + 4)));
        return chunk;
    }

    static byte[] Header(int width, int height, byte depth, byte color, byte interlace)
    {
        var body = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(body, width);
        BinaryPrimitives.WriteInt32BigEndian(body.AsSpan(4), height);
        (body[8], body[9], body[12]) = (depth, color, interlace);
        return Chunk("IHDR", body);
    }

    static byte[] Deflated(byte[] raw)
    {
        using var data = new MemoryStream();
        using (var zlib = new ZLibStream(data, CompressionLevel.Fastest, leaveOpen: true)) zlib.Write(raw);
        return data.ToArray();
    }

    /// <summary>The pixels of a small picture: every value differs from its neighbors, the lowest signed difference (−128) included.</summary>
    static byte Value(int x, int y, int channel) => (byte)(x * 37 + y * 91 + channel * 53 + (x % 5 == 0 ? 128 : 0));

    /// <summary>A PNG with one filter in every row (or each row its own, with −1), and what else goes before its pixels.</summary>
    internal static byte[] Png(int width, int height, int channels = 4, int filter = 0, params byte[][] extra)
    {
        var stride = width * channels;
        var raw = new byte[(stride + 1) * height];
        for (var y = 0; y < height; y++)
        {
            var kind = filter < 0 ? y % 5 : filter;
            raw[y * (stride + 1)] = (byte)kind;
            for (var i = 0; i < stride; i++)
            {
                int At(int column, int row) => column < 0 || row < 0 ? 0 : Value(column / channels, row, column % channels);
                var (left, up, corner) = (At(i - channels, y), At(i, y - 1), i < channels ? 0 : At(i - channels, y - 1));
                var estimate = left + up - corner;
                var (a, b, c) = (Math.Abs(estimate - left), Math.Abs(estimate - up), Math.Abs(estimate - corner));
                var predicted = kind switch { 1 => left, 2 => up, 3 => (left + up) / 2, 4 => a <= b && a <= c ? left : b <= c ? up : corner, _ => 0 };
                raw[y * (stride + 1) + 1 + i] = (byte)(At(i, y) - predicted);
            }
        }
        return [.. Signature, .. Header(width, height, 8, (byte)(channels == 4 ? 6 : 2), 0), .. extra.SelectMany(e => e), .. Chunk("IDAT", Deflated(raw)), .. Chunk("IEND", [])];
    }

    static List<(string Type, byte[] Body)> Chunks(byte[] png)
    {
        Assert.True(png.AsSpan().StartsWith(Signature), "a PNG");
        var chunks = new List<(string, byte[])>();
        for (var at = 8; at < png.Length;)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(at));
            Assert.Equal(Crc(png.AsSpan(at + 4, length + 4)), BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(at + 8 + length)), "the chunk's CRC");
            chunks.Add((Encoding.ASCII.GetString(png, at + 4, 4), png[(at + 8)..(at + 8 + length)]));
            at += length + 12;
        }
        return chunks;
    }

    /// <summary>What Overlay's import accepts as a managed cover: 8-bit RGBA, not interlaced, no chunk that carries more than pixels.</summary>
    static void AssertManaged(byte[] png, int width, int height, int channels)
    {
        var chunks = Chunks(png);
        Assert.True(chunks[0].Type == "IHDR" && chunks[^1].Type == "IEND" && chunks.All(c => c.Type is "IHDR" or "sRGB" or "IDAT" or "IEND"), string.Join(" ", chunks.Select(c => c.Type)));
        var header = chunks[0].Body;
        Assert.True(BinaryPrimitives.ReadInt32BigEndian(header) == width && BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(4)) == height
            && header[8] == 8 && header[9] == 6 && header[10] == 0 && header[11] == 0 && header[12] == 0, "8-bit RGBA, not interlaced");
        // Its pixels, with the filters undone here on their own.
        using var zlib = new ZLibStream(new MemoryStream(chunks.Where(c => c.Type == "IDAT").SelectMany(c => c.Body).ToArray()), CompressionMode.Decompress);
        using var raw = new MemoryStream();
        zlib.CopyTo(raw);
        var bytes = raw.ToArray();
        var stride = width * 4;
        Assert.Equal((stride + 1) * height, bytes.Length, "every row");
        var above = new byte[stride];
        for (var y = 0; y < height; y++)
        {
            var kind = bytes[y * (stride + 1)];
            var row = bytes.AsSpan(y * (stride + 1) + 1, stride);
            for (var i = 0; i < stride; i++)
            {
                int left = i < 4 ? 0 : row[i - 4], up = above[i], corner = i < 4 ? 0 : above[i - 4], estimate = left + up - corner;
                var (a, b, c) = (Math.Abs(estimate - left), Math.Abs(estimate - up), Math.Abs(estimate - corner));
                row[i] += (byte)(kind switch { 1 => left, 2 => up, 3 => (left + up) / 2, 4 => a <= b && a <= c ? left : b <= c ? up : corner, _ => 0 });
                var expected = i % 4 == 3 && channels == 3 ? (byte)255 : Value(i / 4, y, i % 4);
                if (row[i] != expected) throw new Exception($"pixel {i / 4},{y} channel {i % 4} is {row[i]}, not {expected}");
            }
            row.CopyTo(above);
        }
    }

    static Task<ProjectDto> Set(ClipperEngine engine, Guid project, byte[] png) => engine.SetProjectCoverAsync(project, new MemoryStream(png));

    public static void Register(TestRunner t)
    {
        t.Add("cover: a PNG of the clients is written again with the same pixels and nothing else, as Overlay takes a cover", () =>
        {
            foreach (var channels in new[] { 3, 4 })
                foreach (var filter in new[] { 0, 1, 2, 3, 4, -1 })
                {
                    var read = CoverPng.Read(Png(23, 11, channels, filter));
                    Assert.True(read is { Width: 23, Height: 11 }, $"{channels} channels, filter {filter}");
                    AssertManaged(read!.Bytes, 23, 11, channels);
                }
            // What an image can carry beside its pixels: a text, its place, its color profile, its density.
            var told = CoverPng.Read(Png(9, 7, 4, 1, Chunk("tEXt", "Author\0Someone"u8.ToArray()), Chunk("eXIf", new byte[40]), Chunk("iCCP", new byte[12]), Chunk("pHYs", new byte[9])));
            AssertManaged(told!.Bytes, 9, 7, 4);
            Assert.True(!Encoding.Latin1.GetString(told.Bytes).Contains("Someone", StringComparison.Ordinal), "no text left");
            var largest = CoverPng.Read(Png(CoverPng.MaxSide, CoverPng.MaxSide));
            Assert.True(largest is { Width: 1024, Height: 1024 } && largest.Bytes.Length < CoverPng.MaxBytes, "the largest cover fits Overlay's 8 MiB");
            Assert.True(CoverPng.Read(told.Bytes)!.Bytes.SequenceEqual(told.Bytes), "written again, the same");
        });

        t.Add("cover: what is not such a PNG is refused", () =>
        {
            var good = Png(9, 7);
            var damaged = good.ToArray();
            damaged[60] ^= 1;
            var pixels = new byte[(9 * 4 + 1) * 7];
            byte[] With(byte[] header, byte[] raw) => [.. Signature, .. header, .. Chunk("IDAT", Deflated(raw)), .. Chunk("IEND", [])];
            (string What, byte[] Bytes)[] refused =
            [
                ("nothing", []), ("a JPEG", [0xFF, 0xD8, 0xFF, 0xE0, .. new byte[100]]), ("a cut one", good[..^20]), ("a changed byte", damaged),
                ("more than 1024 wide", Png(1025, 2)), ("16 bits", With(Header(9, 7, 16, 6, 0), pixels)), ("a palette", With(Header(9, 7, 8, 3, 0), pixels)),
                ("interlaced", With(Header(9, 7, 8, 6, 1), pixels)), ("too few pixels", With(Header(9, 7, 8, 6, 0), pixels[..^1])),
                ("too many pixels", With(Header(9, 7, 8, 6, 0), [.. pixels, 0])), ("no size", With(Header(0, 7, 8, 6, 0), pixels)),
                ("an unknown filter", With(Header(9, 7, 8, 6, 0), [9, .. pixels[1..]])),
                ("an unknown critical chunk", Png(9, 7, 4, 0, Chunk("CgBI", new byte[4]))), ("no header", [.. Signature, .. Chunk("IDAT", Deflated(pixels)), .. Chunk("IEND", [])]),
            ];
            foreach (var (what, bytes) in refused) Assert.True(CoverPng.Read(bytes) is null, what);
        });

        t.Add("cover: kept in the project's folder, changed, kept through a rename, and removed (183 A)", async () =>
        {
            using var s = new Setup();
            var engine = s.Engine;
            Assert.True(engine.GetProject(s.Project).Cover is null, "a new project shows its initials");
            Assert.Fails(ErrorCodes.ProjectCoverMissing, () => engine.GetProjectCover(s.Project));
            var first = await Set(engine, s.Project, Png(40, 30));
            Assert.True(first.Cover is not null && File.Exists(Path.Combine(first.FolderPath, "cover.png")), "in the project's folder");
            AssertManaged(engine.GetProjectCover(s.Project), 40, 30, 4);
            Assert.True(engine.ListProjects().Single(p => p.Id == s.Project).Cover == first.Cover, "Proyectos has the same key");

            // An image that is not one leaves the cover as it was, with nothing beside it.
            await Assert.FailsAsyncCore(ErrorCodes.ProjectCoverInvalid, () => Set(engine, s.Project, "not an image"u8.ToArray()));
            await Assert.FailsAsyncCore(ErrorCodes.ProjectCoverInvalid, () => Set(engine, s.Project, new byte[CoverPng.MaxBytes + 1]));
            Assert.True(engine.GetProject(s.Project).Cover == first.Cover && Directory.GetFiles(first.FolderPath, "cover*").Length == 1, "the first cover stays");

            var second = await Set(engine, s.Project, Png(20, 20, 3));
            Assert.True(second.Cover != first.Cover, "another image, another key");
            AssertManaged(engine.GetProjectCover(s.Project), 20, 20, 3);
            var renamed = engine.RenameProject(s.Project, "The Mandalorian");
            Assert.True(renamed.Cover == second.Cover && File.Exists(Path.Combine(renamed.FolderPath, "cover.png")), "it goes with its folder");

            var removed = engine.RemoveProjectCover(s.Project);
            Assert.True(removed.Cover is null && !File.Exists(Path.Combine(renamed.FolderPath, "cover.png")), "the initials again");
            Assert.True(engine.RemoveProjectCover(s.Project).Cover is null, "removing none changes nothing");
            var codes = engine.ReadDiagnostics().Select(e => e.Code).ToList();
            Assert.True(codes.Count(c => c == EventCodes.ProjectCoverSet) == 2 && codes.Count(c => c == EventCodes.ProjectCoverRemoved) == 1, "each change in the diagnostics, once");
        });

        t.Add("cover: a .cvo carries it as the Profile's, as Overlay's import reads it (184 A)", async () =>
        {
            using var s = new Setup();
            s.English();
            var (_, _, mando) = s.MandoFile("ep1", ExtractionTests.MandoLines());
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            Assert.Equal("Mando · Mandalorian", s.Engine.PreviewExport(s.Project, new ExportRequest("overlay", mando)).ProfileName, "the Profile's name, for how it will look");
            Assert.True(s.Engine.PreviewExport(s.Project, new ExportRequest("wav-48", mando)).ProfileName is null, "a folder has none");
            ExportRunDto Export()
            {
                s.Engine.StartExport(s.Project, new ExportRequest("overlay", mando));
                var until = DateTime.UtcNow.AddSeconds(15);
                while (true)
                {
                    var run = s.Engine.GetExportState(s.Project).Run;
                    if (run is not null && run.Outcome != ExportOutcome.Running) return run;
                    if (DateTime.UtcNow > until) throw new Exception("timed out waiting for the export");
                    Thread.Sleep(20);
                }
            }

            await Set(s.Engine, s.Project, Png(64, 36));
            var run = Export();
            Assert.True(run is { Outcome: ExportOutcome.Done, Variants: 2 }, $"done, the cover is not a variant: {run.Error}");
            var entries = ExportTests.ReadCvo(run.Path);
            var image = entries.Single(e => e.Key.StartsWith("images/", StringComparison.Ordinal));
            AssertManaged(image.Value, 64, 36, 4);
            using var manifest = JsonDocument.Parse(entries["manifest.json"]);
            var declared = manifest.RootElement.GetProperty("files").EnumerateArray().Single(f => f.GetProperty("role").GetString() == "Cover");
            Assert.True(declared.GetProperty("path").GetString() == image.Key && !declared.GetProperty("required").GetBoolean() && declared.GetProperty("length").GetInt32() == image.Value.Length,
                "declared as an optional cover");
            using var profile = JsonDocument.Parse(entries["profile.json"]);
            var cover = profile.RootElement.GetProperty("cover");
            Assert.True(cover.EnumerateObject().Select(p => p.Name).SequenceEqual(["assetId", "path", "revision", "mediaType", "length", "sha256", "pixelWidth", "pixelHeight"]),
                "exactly Overlay's members, which refuses any other");
            var id = Guid.ParseExact(cover.GetProperty("assetId").GetString()!, "D");
            Assert.True(id != Guid.Empty && image.Key == $"images/{id:N}.png" && cover.GetProperty("path").GetString() == image.Key && cover.GetProperty("mediaType").GetString() == "image/png"
                && cover.GetProperty("revision").GetInt32() == 1 && cover.GetProperty("pixelWidth").GetInt32() == 64 && cover.GetProperty("pixelHeight").GetInt32() == 36
                && cover.GetProperty("sha256").GetString() == Convert.ToHexString(SHA256.HashData(image.Value))
                && cover.GetProperty("sha256").GetString() == declared.GetProperty("sha256").GetString(), "the same image in the Profile and the manifest");

            // A cover.png changed outside Clipper stays out of the .cvo, which is written all the same.
            File.WriteAllText(Path.Combine(s.W.ProjectFolder, "cover.png"), "not an image");
            run = Export();
            Assert.Equal(ExportOutcome.Done, run.Outcome, "exported without it");
            entries = ExportTests.ReadCvo(run.Path);
            using var bare = JsonDocument.Parse(entries["profile.json"]);
            Assert.True(entries.Keys.All(k => !k.StartsWith("images/", StringComparison.Ordinal)) && bare.RootElement.GetProperty("cover").ValueKind == JsonValueKind.Null, "no cover, as before D254");
        });

        t.Add("cover: over the Host, for both clients", async () =>
        {
            using var temp = new TempDir();
            await using var app = TestHost.Build(new EngineOptions { DataDirectory = temp.Sub("data"), RecycleBin = new FakeRecycleBin(temp.Sub("bin")) });
            await app.StartAsync();
            using var client = TestHost.Client(app);
            await client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, temp.Sub("Biblioteca")));
            var project = await client.CreateProjectAsync("Mandalorian");
            await Assert.FailsAsync(ErrorCodes.ProjectCoverMissing, () => client.ProjectCoverAsync(project.Id));
            await Assert.FailsAsync(ErrorCodes.ProjectCoverInvalid, () => client.SetProjectCoverAsync(project.Id, [1, 2, 3]));
            var set = await client.SetProjectCoverAsync(project.Id, Png(30, 30));
            Assert.True(set.Cover is not null && (await client.ProjectAsync(project.Id)).Cover == set.Cover, "set");
            AssertManaged(await client.ProjectCoverAsync(project.Id), 30, 30, 4);
            Assert.True((await client.RemoveProjectCoverAsync(project.Id)).Cover is null, "removed");
            await app.StopAsync();
        });
    }
}
