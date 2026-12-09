# S8 · CrossVoice Overlay `.cvo` import contract (2026-11-20)

Slice S8 of the [roadmap](../ROADMAP.md) checks, before exports are designed, which `.cvo` the current
CrossVoice Overlay accepts (D46, D51). Overlay's repository was only read; nothing there was built, run or
changed.

## Summary for Clipper

| Fact | Evidence |
| --- | --- |
| Overlay's own export of my Squire Boy Profile is a 7z with `manifest.json` (`formatVersion` 7, `profileFormatVersion` 8), `profile.json` (format 8) and its audio as `audio/<asset id>.opus` | VERIFIED ARTIFACT: `Documents\Test - Squire Boy.cvo`, opened read-only with 7-Zip |
| That Profile has three pages of 9, 9 and 8 slots, an independent slot «Battlecry», keys 1–9 as position bindings, slots in `Random` selection and up to 92 variants per slot | VERIFIED ARTIFACT: same file |
| A new producer should write manifest 7 + Profile 8 for Opus audio (manifest 3 for WAV only); import reads both natively | VERIFIED ARTIFACT (source): `Profile7Import.cs:51-56`, `CvoProfile7Package.cs:58-70, 262-265`, matches the Squire Boy file |
| There is no fixed grid: pages, slots per page and variants per slot have no limit; only the Tactical style refuses a page with more than 12 slots | VERIFIED ARTIFACT (source): `CrossVoice.Core\Domain\Profile6.cs:165-176`; no other limit found by the research below |
| A clip longer than 10 s (480,000 frames at 48 kHz) does not stop the import, but leaves the Profile waiting in «Review imported Profiles» until it is trimmed | VERIFIED ARTIFACT (source): `CrossVoice.Core\Contracts\EffectiveAudio.cs:7-11`; the review path is from the research below |
| Overlay's WAV-to-Opus conversion (D45): Concentus, 48 kHz, source channels, `OPUS_APPLICATION_AUDIO`, 96 kbps, VBR, complexity 10, 20 ms (960-sample) frames | VERIFIED ARTIFACT (source): `CrossVoice.Audio\OggAudioCodec.cs:20-21, 139-142` |
| Shortcuts, cover, description and tactical keys are not required; `cover` must be present as `null`, and `appearance` and `behavior` must be complete and valid | Research below (source reading) |
| An import with no blocking item registers the Profile at once (new ids for the Profile and assets, revision 1, a name clash becomes «<name> - Copia N») and opens it in the Workspace without activating it | Research below (source reading) |
| A Profile with a `description` needs manifest 8, and the Desktop import appears to send manifest 8 to the old manifest-1 reader, which refuses it. Clipper never writes a description. For Overlay this looks like a defect of its own exports with a description; it is not reproduced and belongs to a separate task in the CrossVoice repository (D51) | INFERENCE from source: `Profile7Import.cs:52` routes only versions 2–7; `CvoPackage.cs:46-47` |

What this means for S8:

- D27's «one page» is valid in Overlay, but a page of more than 12 commands cannot use the Tactical style, and
  my own Profile uses pages of 9 with keys 1–9. How categories are laid out in pages is asked when
  S8 opens.
- Clips longer than 10 s (Clipper's limit goes up to 30 s, D19) would leave the imported Profile in review;
  the `.cvo` export has to leave them out or say so.
- The pinned FFmpeg (gyan 9.0.2) encodes `libopus`, `flac`, `pcm_s16le`, `libmp3lame`, `libvorbis` and `aac`
  (checked with `ffmpeg -encoders` on my store), so the export profiles need no new tool. Whether
  FFmpeg's libopus can be set to match Concentus's output closely enough (D45) is checked when S8 is built.
- The 7z must be written exactly as Overlay's reader expects (non-solid, uncompressed header, one LZMA2 coder
  per file, dictionary at most 8 MiB). SharpCompress with Overlay's settings is the only writer known to
  satisfy it; Clipper may use the same library (D51 forbids Overlay's code, not its libraries).
- Nothing was decoded by Overlay itself: the first generated `.cvo` has to be imported into Overlay to close
  the contract (S8's acceptance).

---

## Research notes

The notes below come from a read-only reading of Overlay's source at HEAD
`3ab1da93942fe4ac8e036315ee1fd668c3ecc95f`. The summary above lists the points re-checked by hand; the rest
is source reading with its own labels.

Source: `%USERPROFILE%\CrossVoice`, branch `community/c06`, HEAD `3ab1da93942fe4ac8e036315ee1fd668c3ecc95f` (2026-11-19). Read-only static reading; nothing was built or run. Paths below are relative to `src\` unless stated. "file:line" refers to the working-tree files (identical to HEAD for every file cited; only `CrossVoice.Community.Inspection/packages.lock.json` differs under `src`).

Evidence labels: everything here is **VERIFIED ARTIFACT (source reading)** unless marked **INFERENCE**. Nothing was executed against the real codec, so the example package is not machine-validated by Overlay.

---

### 0. Executive answer

| Question | Answer |
| --- | --- |
| Target for Opus audio | **manifest `formatVersion` 7 + `profileFormatVersion` 8**, profile.json `formatVersion` 8, audio entries `audio/<assetId:N lowercase>.opus` with role `Audio`. |
| Target for WAV-only | manifest 3 + Profile8 (plain native8). |
| Do NOT use | A Profile `description` (forces manifest 8). **Manifest 8 is identified but then rejected by the current Desktop Import** (defect, section 1.3). |
| Bindings / cover / tactical / hide | Not required. `cover: null` is required as an explicit member; `appearance` and `behavior` are required and fully validated. |
| What the user sees | If no blocking diagnostic: the Profile is registered automatically (new ProfileId, revision 1, name de-duplicated with ` - Copia N`) and opened in the Workspace; no activation. Otherwise it stays as a repair candidate in "Review imported Profiles". |

---

### 1. Import code path and accepted versions

#### 1.1 Call chain (Desktop "Import .cvo")

1. `CrossVoice.Desktop\Studio\StudioOperationDialog.cs:261-265` `ChooseImportAsync` opens an `OpenFileDialog` (filter `PortabilityText.ProfileFilter`) and calls `model.ImportAsync(path)`.
   - Community download uses the same method: `CrossVoice.Desktop\Studio\StudioShellViewModel.Community.cs:109`.
2. `CrossVoice.Desktop\Studio\StudioShellViewModel.Portability.cs:235-241` `ImportAsync` → `session.ImportProfileAsync(path, progress, token)`; lines 243-271 auto-clear Profile bindings that conflict with the user's global shortcuts (C6-VMLAB01 D106); lines 273-278 build the status text ("registered. No activation requested." / "Content needs correction; choose Review imported Profiles in your library." / "Package rejected.").
3. `CrossVoice.Core\Application\ProfilePortability.cs:156-163` `ApplicationSession.ImportProfileAsync` → `ImportProfile8Async` when `ApplicationStore8` is present (current product composition).
4. `CrossVoice.Core\Application\Profile8Consumers.cs:44-97` `ImportProfile8Async` → `Profile8PortabilityService.ImportAsync`; approval callback (lines 61-72) refuses if the target Id is already registered, a structural/config error exists, or the name is reserved.
5. `CrossVoice.Core\Application\Profile8PortabilityService.cs:31-45` `ImportAsync` → `store.StageProfile8ImportAsync(...)`; if the staged candidate has blocking issues it stops (line 40-42, "RepairRequired"); otherwise `PromoteAsync` (47-92) re-validates and promotes.
6. `CrossVoice.Persistence\Profile8Import.cs:9-15` `StageProfile8ImportAsync` → `StageCompleteImportAsync(..., targetVersion: 8)`.
7. `CrossVoice.Persistence\Profile7Import.cs:32-142` `StageCompleteImportAsync`:
   - line 41: requires Profile8 portability enabled, an absolute path and a `.cvo` extension (case-insensitive).
   - line 46: `CvoArchive.Open` (7z grammar pre-inspection, section 2.1).
   - line 51: `CvoProfile7Package.IdentifyManifestVersion(archive, allowProfile8: true)`.
   - lines 52-56: manifest **2..7** → `CvoProfile7Package.InspectRequired(archive, expectedProfileFormat: version is 4..7 ? 8 : version + 5)` (so 2→Profile7, 3..7→Profile8).
   - lines 57-70: **anything else** → historical manifest1 reader `CvoPackage.Inspect(archive, allowProfile6: true)`.
   - line 71: a Profile7 source is converted to Profile8 (`Profile8Portability.ConvertImport`, revision+1, default Behavior).
   - lines 77-91: allocates a new candidate id, **a new owner ProfileId** and **new AssetIds**; the package's own profile `id` and asset ids are NOT kept; nested Page/Slot/Variant ids are kept (`ProfileCopy.cs:361-370` `CopyDocument`).
   - lines 97-102: copies audio bytes into candidate storage; 107: required validation (configuration + audio); 109-110: optional cover evaluation; 129-133: candidate becomes `Pending`.
8. Product composition: `CrossVoice.Desktop\Studio\StudioNativeProduct.cs:56-57` (`CompressManagedAudio = true`), `CrossVoice.Persistence\Profile8ApplicationStore.cs:17` (`Profile8PortabilityEnabled = true`).

#### 1.2 Accepted versions today (Desktop, Profile8 composition)

`IdentifyManifestVersion` (`CvoProfile7Package.cs:58-70`) accepts manifest `formatVersion` 1..8 (`Representation.VersionStatus(bytes, 6,5,4)` or `(7,8)` or `(3,2,1)`, lines 65-66). What happens next:

| manifest `formatVersion` | `profileFormatVersion` required | Reader | Notes |
| --- | --- | --- | --- |
| 1 | 5 or 6 | `CvoPackage.Inspect` (`CvoPackage.cs:41-85`, line 50) | historical; WAV only (`CvoPackage.cs:28-30,59`); converted 5/6→7→8 (migration). |
| 2 | 7 | `InspectRequired` (`CvoProfile7Package.cs:89-97`) | converted 7→8 (`Profile7Import.cs:71`). WAV only. |
| 3 | 8 | `InspectRequired` | plain native8, WAV only. |
| 4 | 8 | `InspectRequired` | trims allowed (`CvoProfile7Package.cs:134-135`). WAV only. |
| 5 | 8 | `InspectRequired` | + `tacticalKeys` allowed (136-137). WAV only. |
| 6 | 8 | `InspectRequired` | + `hideOverlayBinding` allowed; **manifest6 requires a non-null hideOverlayBinding** (139-142). WAV only. |
| 7 | 8 | `InspectRequired` | **compressed audio (`.ogg`/`.opus`) allowed, and at least one compressed audio file is required** (110, 143-145); inherits trims/tactical/hide; WAV may be mixed in. |
| 8 | 8 | **routed to the manifest1 reader → rejected** | see 1.3. |

Feature-version rules in `InspectRequired` (`CvoProfile7Package.cs:134-150`): a `description` requires manifest 8 and manifest 8 requires a `description` (147-150). The writer chooses: description→8, compressed→7, hide→6, tactical→5, trims→4, else profileFormat-5=3 (`CvoProfile7Package.cs:262-265`).

**Recommended target for a new external producer:** manifest **7** / Profile **8** when any variant is Opus (or Vorbis); manifest **3** / Profile **8** for WAV-only. Both are read natively (no Profile conversion). Do not emit `description`, `hideOverlayBinding`, `tacticalKeys` or `variantTrims` unless you deliberately want those features (with manifest 7 they are all accepted; `description` is not).

#### 1.3 Defect: manifest 8 is rejected by the current Desktop Import (INFERENCE from source, not executed)

`Profile7Import.cs:52` dispatches only `version is 2 or 3 or 4 or 5 or 6 or 7` to `InspectRequired`; manifest 8 falls to `CvoPackage.Inspect` (`Profile7Import.cs:59`), whose first check is `Representation.VersionStatus(manifestBytes, 1)` (`CvoPackage.cs:46-47`) → `PackageException(UnsupportedVersion, "Unsupported .cvo manifest format version.")`. `Representation.VersionStatus` only compares `formatVersion` to the listed values (`Representation.cs:88-95`). The C6-VOICE01 tests only call `InspectRequired` directly (`tests\CrossVoice.C6Voice01.Core.Tests\Program.cs:95-137`), not the Desktop staging path, and no test imports a described package through `StageProfile8ImportAsync`. Consequence: an Overlay-exported Profile that has a description (manifest 8) — and Community downloads of such Profiles — would be refused by Overlay's own Import. Clipper must not emit `description`. Worth reporting in Overlay as a bug.

---

### 2. Package (7z) and `manifest.json` grammar

#### 2.1 7z container (pre-inspected before SharpCompress opens it)

Writer used by Overlay: SharpCompress **0.50.5** (`CrossVoice.Persistence.csproj:27`), `SevenZipWriter(..., new SevenZipWriterOptions(CompressionType.LZMA2) { CompressHeader = false, LeaveStreamOpen = true, LzmaProperties = new LzmaEncoderProperties(false, 1 << 20, 32) })`, one `WriteAsync(path, stream)` per entry (`CvoArchive.cs:34-65`). Entry order written: `manifest.json`, `profile.json`, then assets (`CvoProfile7Package.cs:271-272`); order is not checked on read.

Reader constraints (`CvoMetadata.cs`):
- Limits (`CvoMetadata.cs:9-17`): archive ≤ 4 GiB; raw header ≤ 8 MiB; ≤ 65,536 entries; each entry ≤ 64 MiB unpacked; total unpacked ≤ 8 GiB; LZMA2 dictionary ≤ 8 MiB. `manifest.json` and `profile.json` ≤ 16 MiB each (`CvoPackage.cs:16,34`).
- Signature `37 7A BC AF 27 1C`, major 0, minor ≤ 4, start-header CRC, next-header CRC, no trailing bytes after the next header (lines 41-54).
- Header must be raw (`kHeader`=1); an encoded/compressed header (0x17) is rejected (56-58) → header compression OFF.
- PackInfo must start at pack position 0; packed extents must exactly cover the payload (84-93).
- One folder per packed stream (non-solid), exactly one coder per folder: bytes `01 21 21 01 <dictProp>` = 1 coder, flag 0x21, method id 0x21 (LZMA2), 1 property byte; no filters (BCJ/Delta), no encryption; `dictProp` ≤ 22 (8 MiB) (98-108). Overlay uses 1 MiB (prop 16).
- `kSubStreamsInfo` (8) is mandatory; `kNumUnpackStream`, if present, must be 1 per folder (116-137).
- FilesInfo must be inline; allowed file properties only 14 (EmptyStream), 15 (EmptyFile), 16 (Anti, all false), 17 (Names, inline), 18/19/20 (times), 21 (attributes), 25 (zero padding); anything else rejected (141-191).
- No directory entries (attribute 0x10 or reparse rejected; empty-stream entries must all be empty *files*) (170-176, 193).
- Names: UTF-16LE, ≤ 86 bytes (43 chars) (322-332), case-insensitively unique (195-199), and each must be one of (207-217): `manifest.json`, `profile.json`, `audio/<32 lowercase hex>.wav|.ogg|.opus`, `images/<32 lowercase hex>.png`. Forward slash; `audio/<N>.opus` is exactly 43 chars.
- LZMA2 chunk framing scanned (227-275); first chunk must reset dictionary/state/properties, stream must end with control 0 exactly at the packed end.
- **INFERENCE (Clipper-side):** with the 7-Zip CLI you would need non-solid (`-ms=off`), header compression off (`-mhc=off`), `-m0=LZMA2:d=1m` (≤ 8m), no auto filters (`-mf=off`), and files added without a directory entry for `audio/`. The safest re-implementation is SharpCompress 0.50.5 with the exact settings above, then reopen/verify.

#### 2.2 `manifest.json` (manifest2 DTO, used for formatVersion 2..8)

DTO: `CvoProfile7Package.cs:31-34` `CvoPayload2(string Path, long Length, string Sha256, bool Required, CvoPayloadRole Role)`, `CvoManifest2(string PackageType, int FormatVersion, int ProfileFormatVersion, Guid PackageId, string Container, string Compression, CvoPayload2[] Files)`.

Serializer options `CvoPackage.Json` (`CvoPackage.cs:17-23`): camelCase property names (exact case; no case-insensitive matching), `RespectRequiredConstructorParameters = true` (every property required), `RespectNullableAnnotations = true` (no nulls), `UnmappedMemberHandling.Disallow` (no extra members). Strict UTF-8 required (`CvoProfile7Package.cs:61-62, 87-88`); duplicate property names rejected (`Representation.cs:96-110`). **INFERENCE:** write without a UTF-8 BOM.

| Property | Type | Allowed value / rule | Source |
| --- | --- | --- | --- |
| `packageType` | string | exactly `"CrossVoice.Profile"` | `CvoProfile7Package.cs:95` |
| `formatVersion` | int | 7 (Opus) or 3 (WAV-only) recommended | 58-70, 89-92 |
| `profileFormatVersion` | int | must equal 8 for manifests 3..8 | 95 |
| `packageId` | Guid string | non-empty; new random per package; hyphenated `D` form (writer emits lowercase D) | 95, 265 |
| `container` | string | exactly `"7z"` | 96 |
| `compression` | string | exactly `"LZMA2"` | 96 |
| `files` | array | non-empty, no null items, `< 65536` items | 98 |
| `files[].path` | string | role-dependent, see below; unique (case-insensitive) | 105-113 |
| `files[].length` | long | 0..64 MiB; equals the 7z entry size | 105-106, 118-119 |
| `files[].sha256` | string | exactly 64 **uppercase** hex chars (`ValidHash` accepts only `0-9A-F`); SHA-256 of the exact entry bytes | `CvoPackage.cs:24-25`; 129, 167 |
| `files[].required` | bool | `true` for Profile and Audio; `false` for Cover | 109-111 |
| `files[].role` | string | exactly `"Profile"`, `"Audio"` or `"Cover"` (custom converter) | 14-30 |

Role/path rules (`CvoProfile7Package.cs:107-113`):
- `Profile`: path `profile.json`, required true; exactly one Profile entry (123).
- `Audio`: `audio/<AssetId:N>.wav` (any manifest) or `audio/<AssetId:N>.ogg|.opus` (manifest 7/8 only); required true. `<AssetId:N>` = 32 lowercase hex digits, non-empty GUID; the path must equal `ManagedAudioPath.For(id, format)` exactly (`CrossVoice.Core\Domain\ManagedAudioFormat.cs:10-42`; `CvoPackage.cs:27-30`). Extensions: `.wav` = WAV, `.ogg` = Ogg **Vorbis**, `.opus` = Ogg **Opus** (`ManagedAudioFormat.cs:10-16`). Opus in a `.ogg` file is a format mismatch (section 5).
- `Cover`: `images/<id:N>.png`, required **false**, length 1..8 MiB, must match the profile `cover` descriptor exactly (111, 155-158). Omit for a minimal Profile (`cover: null` ⇒ no Cover entry allowed).

Membership rules:
- `manifest.json` must NOT be listed in `files` (no role accepts it) and is excluded from the membership check (124).
- Every archive entry other than `manifest.json` must be declared (123-125) → no extra/unreferenced files in the archive.
- The set of `Audio` paths must equal **exactly** the set of asset paths referenced by Variants (151-154) → unreferenced audio is rejected; every referenced asset must be declared. Several Variants may share one asset path.
- `profile.json` length and SHA-256 must match (127-130); audio present in the archive must match its declared SHA-256 (162-169). A declared audio file *missing from the archive* is tolerated at this stage and becomes a blocking "AssetMissing" repair diagnostic (165, `ImportCandidates.cs:477-507`) — do not rely on it.
- manifest 7 requires ≥ 1 `.ogg`/`.opus` Audio entry (143-145).

Minimal manifest example (Opus, two slots × two variants):

```json
{
  "packageType": "CrossVoice.Profile",
  "formatVersion": 7,
  "profileFormatVersion": 8,
  "packageId": "1b6f0d0a-6a8e-4c63-9a52-3f0b8e2d9c11",
  "container": "7z",
  "compression": "LZMA2",
  "files": [
    { "path": "profile.json", "length": 4321, "sha256": "<64 UPPERCASE HEX of profile.json bytes>", "required": true, "role": "Profile" },
    { "path": "audio/d28493b5b6c741d8b249035a4b52cd78.opus", "length": 12345, "sha256": "<UPPER HEX>", "required": true, "role": "Audio" },
    { "path": "audio/e395a4c6c7d842e9835a146b5c63de89.opus", "length": 12345, "sha256": "<UPPER HEX>", "required": true, "role": "Audio" },
    { "path": "audio/f4a6b5d7d8e943fa946b257c6d74ef9a.opus", "length": 12345, "sha256": "<UPPER HEX>", "required": true, "role": "Audio" },
    { "path": "audio/05b7c6e8e9fa440ba57c368d7e85f0ab.opus", "length": 12345, "sha256": "<UPPER HEX>", "required": true, "role": "Audio" }
  ]
}
```

---

### 3. `profile.json` grammar (Profile format 8)

#### 3.1 Readers and strictness

- `Profile8Codec.DecodeForImport` (`CrossVoice.Persistence\Profile8Codec.cs:49-96`, via `Profile8RepresentationPortability.cs:43-48`, called from `CvoProfile7Package.cs:133`).
- Ingress (`ProfileCodecs.cs:44-63, 87-110`): strict UTF-8, object root, positive integer `formatVersion` which must be **8**; duplicate property names, malformed Unicode/lone surrogates, comments, trailing commas, depth > 64 rejected.
- Body DTO `Profile6Codec.ProfileFile8` deserialized with `Profile6Codec.Options` (`ProfileCodecs.cs:132-160`): camelCase exact, **all positional constructor parameters required** (even nullable ones must be present, e.g. `nextPageBinding`, `directBinding`, `settings.gain`), nulls only where the type is nullable, **unknown members rejected at every level**, enums only as exact canonical strings (`EnumText`, 268-280), numbers parsed as JSON numbers (`CanonicalDouble/Single`, 281-290). Integer fields (`formatVersion`, `revision`, ints, longs) must be JSON integers. Property order is not significant for decoding; the writer order is listed below.
- Root extension members read separately: `cover` (required, may be `null`), `behavior` (required object with exactly 3 members), optional `variantTrims`, `tacticalKeys`, `hideOverlayBinding`, `description` (`Profile8Codec.cs:60-91`).
- Import ("repairable") validation (`Profile8RepresentationPortability.cs:11-22` → `Profile7RepresentationPortability.cs:11-23` → `Profile6Portability.cs:16-35` → `CvoPackage.cs:86-101`): rejects outright on empty/duplicate ids, negative revision, non-finite numbers, invalid appearance, unknown enums, malformed UTF-16 text, non-canonical asset references, asset revision ≤ 0, bad modifiers, bad cover/behavior/tactical/trim. Semantic issues that are safely addressable (empty names, invalid gains, binding conflicts, audio problems, timeout range) become **blocking repair diagnostics** instead (`CrossVoice.Core\Application\ImportCandidateValidation.cs:9-68`, `87-104`).

#### 3.2 Root (writer order: `Profile8Codec.cs:32-44`, `ProfileCodecs.cs:202-215`)

| Member | Type | Required | Minimal value / rule |
| --- | --- | --- | --- |
| `formatVersion` | int | yes | `8` |
| `id` | Guid (D) | yes | non-empty, unique among all ids in the document (replaced by a new id on import) (`CvoPackage.cs:88-91`) |
| `revision` | long | yes | ≥ 0; use `1` (import resets to 1: `ProfileCopy.cs:367`, `ProfileImport.cs:283`) |
| `name` | string | yes, non-null | non-whitespace (else blocking diagnostic, `ImportCandidateValidation.cs:15`); well-formed UTF-16 (`Profile6.cs:109-110`); no length limit in Overlay |
| `processing` | object | yes | `{ "pitchSemitones": 0, "speed": 1 }` (float; pitch finite, speed finite > 0: `Configuration.cs:211-217`) |
| `pages` | array | yes | Page objects (may be empty) |
| `independentSlots` | array | yes | `[]` for minimal |
| `positionBindings` | array | yes | `[]` (items `{ "positionIndex": int ≥ 1, "binding": Key }`, unique index) |
| `nextPageBinding` | Key or null | yes (present) | `null` |
| `playbackPolicy` | enum string | yes | `"IgnoreWhilePlaying"` (default) \| `"Replace"` \| `"AllowConcurrent"` (`Configuration.cs:7,58`) |
| `appearance` | object | yes | complete, strictly valid (3.5) |
| `cover` | object or null | yes (explicit) | `null` (`Profile8Codec.cs:74`; `Profile7Codec.cs:63-68`) |
| `variantTrims` | object | optional | omit (`Profile8TrimRepresentation.cs:22-43`) |
| `tacticalKeys` | object | optional | omit (`Profile8TacticalKeys.cs:20-34`) |
| `hideOverlayBinding` | object | optional | omit (`Profile8HideOverlayBinding.cs:19-30`) |
| `description` | string | optional | **omit** (forces manifest 8, rejected by Desktop import, 1.3) (`Profile8Description.cs:18-29`, rule `CrossVoice.Core\Domain\ProfileDescription.cs:31-48`) |
| `behavior` | object | yes | `{ "visibility": "AlwaysVisible", "onDemandTimeoutMilliseconds": 3000, "tacticalMouseEnabled": false }` — exactly these 3 members; visibility `AlwaysVisible`\|`OnDemand`; timeout integer in [1, 922337203685477] (`Profile8Codec.cs:60-73`; `CrossVoice.Core\Domain\Profile8.cs:8-15, 85-89`) |

#### 3.3 Page, Slot, Variant, Asset (`ProfileCodecs.cs:161-170`)

- Page `{ "id": Guid, "name": string, "slots": [Slot] }`.
- IndependentSlot `{ "slot": Slot, "directBinding": Key|null }`.
- Slot `{ "id": Guid, "label": string, "selectionMode": "Random"|"Sequential", "defaults": { "gain": float }, "variants": [Variant] }`. Overlay's own new Slots use `Random`, gain 1 (`CrossVoice.Core\Application\ApplicationSession.cs:917`; `Configuration.cs:40`).
- Variant `{ "id": Guid, "label": string, "asset": Asset, "settings": { "gain": float|null } }` — `gain: null` = inherit the Slot gain; must be present.
- Asset `{ "assetId": Guid, "path": "audio/<assetId:N>.<ext>", "revision": long > 0 }` — path must be the exact canonical form for that same `assetId` (`Configuration.cs:32-36`; `Profile6Portability.cs:30`).
- Key `{ "scanCode": int 1..0xFFFF, "modifiers": "None" | flag names e.g. "Shift, Control" }` (`Configuration.cs:205-206`; `EnumText` canonical `ToString()`).
- Slots may have zero Variants and Pages zero Slots (valid; tech-arch §11.8 "Profile Export").

#### 3.4 Identity rules

One id set covers profile id + every page/slot/variant id: all non-empty and unique (`Configuration.cs:243-260`; `CvoPackage.cs:90-94`). Asset ids are separate (an asset may be shared by Variants) but must not equal the cover id (`Profile7.cs:51-53`). Guid strings: use the hyphenated lowercase `D` form (the writer's form; **INFERENCE:** System.Text.Json only parses the hyphenated form).

#### 3.5 Appearance (strict even on import: `Profile6Portability.cs:20-21`; rules `CrossVoice.Core\Domain\Profile6.cs:121-160`)

`appearance` = `{ selectedStyle: "Classic"|"Modern"|"Glass"|"Tactical", scale: double in [0.85,1.75], orientation: "Vertical"|"Horizontal", position: { x, y } in [0,1], classic, modern, glass, tactical }` (`ProfileCodecs.cs:171-176`). Each style object has exactly: `presetVersion` (=1), `fontFamily` (1..128 chars, trimmed, no control chars), `fontSizeDip` [12,22], `fontWeight` `Normal|SemiBold|Bold`, `textRgb`, `secondaryTextRgb`, `backgroundRgb`, `accentRgb`, `borderRgb` (uppercase `#RRGGBB`), `backgroundOpacity`, `borderOpacity` [0,1], `borderWidthDip` [0,4], `cornerRadiusDip` [0,24]. `Tactical` style additionally limits Page-local Slots to ≤ 12 per Page (`Profile6.cs:171-173`).

Defaults: new Profiles in the app use `AppearancePresets.CreateDefault()` (`CrossVoice.Core\Application\ManagedAssets.cs:132-138`; `Profile6.cs:41-64`): Classic, scale 1, Vertical, position (0.5, 0.5), four Version1 styles with font "Noto Sans" (`Profile8Document.Create` uses the older "Segoe UI" Version1 values; both are valid).

#### 3.6 Minimal valid `profile.json` (one Page, two Slots, two Opus Variants each)

Built from the DTOs and codec above; JSON syntax and id/path consistency checked with a scratch script, **not** decoded by Overlay's codec. Confidence that every required member is present and no unknown member is used: **high** (the root DTO `ProfileFile8` has 11 required + 6 optional members; `cover` and `behavior` are the two extra mandatory ones; nested DTOs enumerated in `ProfileCodecs.cs:161-176`).

```json
{
  "formatVersion": 8,
  "id": "3f2a6c1e-8b4d-4e2a-9c71-0d5e6f7a8b90",
  "revision": 1,
  "name": "Squire Boy",
  "processing": { "pitchSemitones": 0, "speed": 1 },
  "pages": [
    {
      "id": "6b1d2c3e-4f50-4a61-8b72-9c83d4e5f601",
      "name": "Page 1",
      "slots": [
        {
          "id": "7c2e3d4f-5061-4b72-9c83-ad94e5f60712",
          "label": "Yes",
          "selectionMode": "Random",
          "defaults": { "gain": 1 },
          "variants": [
            {
              "id": "9e405f61-7283-4d94-be05-cf1607182934",
              "label": "Yes 1",
              "asset": { "assetId": "d28493b5-b6c7-41d8-b249-035a4b52cd78", "path": "audio/d28493b5b6c741d8b249035a4b52cd78.opus", "revision": 1 },
              "settings": { "gain": null }
            },
            {
              "id": "af516072-8394-4ea5-8f16-d02718293a45",
              "label": "Yes 2",
              "asset": { "assetId": "e395a4c6-c7d8-42e9-835a-146b5c63de89", "path": "audio/e395a4c6c7d842e9835a146b5c63de89.opus", "revision": 1 },
              "settings": { "gain": null }
            }
          ]
        },
        {
          "id": "8d3f4e50-6172-4c83-ad94-be05f6071823",
          "label": "No",
          "selectionMode": "Random",
          "defaults": { "gain": 1 },
          "variants": [
            {
              "id": "b0627183-94a5-4fb6-9027-e1382930ab56",
              "label": "No 1",
              "asset": { "assetId": "f4a6b5d7-d8e9-43fa-946b-257c6d74ef9a", "path": "audio/f4a6b5d7d8e943fa946b257c6d74ef9a.opus", "revision": 1 },
              "settings": { "gain": null }
            },
            {
              "id": "c17382a4-a5b6-40c7-a138-f2493a41bc67",
              "label": "No 2",
              "asset": { "assetId": "05b7c6e8-e9fa-440b-a57c-368d7e85f0ab", "path": "audio/05b7c6e8e9fa440ba57c368d7e85f0ab.opus", "revision": 1 },
              "settings": { "gain": null }
            }
          ]
        }
      ]
    }
  ],
  "independentSlots": [],
  "positionBindings": [],
  "nextPageBinding": null,
  "playbackPolicy": "IgnoreWhilePlaying",
  "appearance": {
    "selectedStyle": "Classic",
    "scale": 1,
    "orientation": "Vertical",
    "position": { "x": 0.5, "y": 0.5 },
    "classic":  { "presetVersion": 1, "fontFamily": "Noto Sans", "fontSizeDip": 14, "fontWeight": "Normal",   "textRgb": "#F4F6FA", "secondaryTextRgb": "#D3DBE5", "backgroundRgb": "#16191D", "backgroundOpacity": 0.76, "accentRgb": "#B6F55C", "borderRgb": "#8793A1", "borderOpacity": 0.35, "borderWidthDip": 1, "cornerRadiusDip": 2 },
    "modern":   { "presetVersion": 1, "fontFamily": "Noto Sans", "fontSizeDip": 14, "fontWeight": "Normal",   "textRgb": "#F4F6FA", "secondaryTextRgb": "#D3DBE5", "backgroundRgb": "#252A31", "backgroundOpacity": 0.94, "accentRgb": "#B6F55C", "borderRgb": "#677281", "borderOpacity": 0.65, "borderWidthDip": 1, "cornerRadiusDip": 12 },
    "glass":    { "presetVersion": 1, "fontFamily": "Noto Sans", "fontSizeDip": 14, "fontWeight": "Normal",   "textRgb": "#FFFFFF", "secondaryTextRgb": "#E2EFF8", "backgroundRgb": "#385368", "backgroundOpacity": 0.3,  "accentRgb": "#B6F55C", "borderRgb": "#B9D4EA", "borderOpacity": 0.6,  "borderWidthDip": 1, "cornerRadiusDip": 12 },
    "tactical": { "presetVersion": 1, "fontFamily": "Noto Sans", "fontSizeDip": 14, "fontWeight": "SemiBold", "textRgb": "#F7FAFC", "secondaryTextRgb": "#D3DBE5", "backgroundRgb": "#24292E", "backgroundOpacity": 0.82, "accentRgb": "#B6F55C", "borderRgb": "#6A7682", "borderOpacity": 1,    "borderWidthDip": 1, "cornerRadiusDip": 3 }
  },
  "cover": null,
  "behavior": { "visibility": "AlwaysVisible", "onDemandTimeoutMilliseconds": 3000, "tacticalMouseEnabled": false }
}
```

The same document, pretty-printed, was kept in a temporary folder (`example-profile.json`).

---

### 4. Validation limits

| Item | Limit in Overlay import | Source |
| --- | --- | --- |
| Pages / Slots per Page / Variants per Slot | **No fixed limit, no grid.** Only Tactical style: ≤ 12 Page-local Slots per Page. Zero Pages/Slots/Variants valid. Bounded indirectly by 65,536 archive entries and 16 MiB profile.json. | `Profile6.cs:171-173`; tech-arch `docs\source\technical\technical-architecture.md:9038` ("not commercial Page/Slot limits") |
| Name lengths (Profile/Page/Slot/Variant) | No maximum in Core. Must be non-whitespace (else blocking diagnostic) and well-formed UTF-16 (else rejected). Control characters are not checked for names. | `Configuration.cs:240-257`; `ImportCandidateValidation.cs:15-33`; `Profile6.cs:109-116,181-191` |
| Name uniqueness | Page/Slot/Variant names need not be unique. Profile name is de-duplicated case-insensitively against active registered Profiles and reserved names: first free `<name> - Copia N` (hard-coded Spanish). | `ProfileImport.cs:268-283` |
| Ids | All Guid; profile/page/slot/variant ids non-empty and unique across the document; asset id non-empty, path `audio/<id:N>.<ext>` lowercase. | 3.4 |
| Audio entry size | ≤ 64 MiB per file; total ≤ 8 GiB. | `CvoMetadata.cs:13-15` |
| Audio duration | Gameplay limit **10 s = 480,000 frames at 48 kHz (mono-prepared), inclusive**, on the selected range (whole clip when untrimmed); longer clips are decodable but produce a blocking `EffectiveAudioInvalid` diagnostic → candidate waits in Review for a trim. Decode budget 128 Mi float samples. | `CrossVoice.Core\Contracts\EffectiveAudio.cs:7-11`; `CrossVoice.Audio\AudioService.cs:190-197`; `EffectiveAudioValidation.cs:119-129`; `ImportCandidateValidation.cs:139-141`; `OggAudioCodec.cs:23` |
| Gains | Slot gain finite ≥ 0; Variant gain null or finite ≥ 0. | `Configuration.cs:207-208,254`; `ImportCandidateValidation.cs:30-34` |
| Description | 1–500 chars, ≤ 10 line breaks, NFC, no control/bidi chars (avoid entirely). | `ProfileDescription.cs:12-48` |
| Community publishing (server, only if the user later publishes) | ≤ 50 Pages, 1,000 Slots, 5,000 Variants, 5,000 audio files, names ≤ 100 chars, Profile name 1–100, package ≤ 100 MiB. | `docs\source\community\functional.md:63-69` |

---

### 5. Audio

#### 5.1 Formats a package may carry

- WAV (`.wav`): any manifest. Ogg Vorbis (`.ogg`) and Ogg Opus (`.opus`): manifest 7 (or 8) only (`CvoProfile7Package.cs:110`; `ManagedAudioFormat.cs:3-16`). A package audio file is stored byte-for-byte in its declared format (`Profile7Import.cs:80-88`).
- The decoder dispatches by content signature and requires the managed extension to agree: `OggS` content in a `.wav`, or Opus content named `.ogg` (or Vorbis named `.opus`), fails with "Managed audio content does not match its format." (`CrossVoice.Audio\AssetDecoder.cs:62-71, 117-124`) → blocking `AssetInvalid`.

#### 5.2 Required properties and import validation

- **WAV:** RIFF/WAVE readable by NAudio, `WAVE_FORMAT_PCM` 16-bit or `WAVE_FORMAT_IEEE_FLOAT` 32-bit (not EXTENSIBLE — encoding must be exactly Pcm/IeeeFloat), mono or stereo, any positive sample rate (resampled to 48 kHz with WDL), BlockAlign = channels × bytes, non-empty data that is a whole number of frames, all samples finite (`AssetDecoder.cs:72-106`).
- **Ogg Opus** (`OggAudioCodec.cs:87-130`, reader 222-295): exactly one logical stream (no chaining/multiplexing), valid page CRCs, consecutive page sequence numbers, BOS only on the first page, only flags 0x01/0x02/0x04, correct continuation flags, nothing after the EOS page; first packet `OpusHead` (version high nibble 0, channels 1 or 2, **channel mapping family 0**), second packet `OpusTags`; no empty packets; must end with EOS; final granule − pre-skip > 0 and ≤ decoded frames; output gain honoured; decoded at 48 kHz (OpusHead input rate ignored). Decoder: Concentus 2.2.2 in managed mode (`OggAudioCodec.cs:25`; `CrossVoice.Audio.csproj:24`).
- **Ogg Vorbis** (`OggAudioCodec.cs:53-85`): same strict container; NVorbis 0.10.5; mono/stereo; rate in (0, 768000]; length trimmed to the final granule.
- Validation sequence on import: manifest SHA-256/length (section 2), candidate copy re-hash (`ImportCandidates.cs:477-507`), Audio decode health per Variant and effective validation (`ImportCandidateValidation.cs:108-145`). With neutral processing (pitch 0, speed 1) the effective length is the prepared mono-48 kHz frame count (`EffectiveAudioValidation.cs:125-129`).

#### 5.3 Overlay's own WAV→Opus encoding parameters (C2-PERF01, D24)

Used by (a) automatic background conversion of managed WAV assets of a Profile opened for editing (`CrossVoice.Core\Application\ManagedAudioConversion.cs:7-17, 46-131, 171-204`), (b) adding non-Ogg audio in the product composition (`CrossVoice.Audio\AudioService.Import.cs:6-15`; `ExternalAudioImporter.cs:16-20, 61-62`). Product composition only (`StudioNativeProduct.cs:57`).

| Parameter | Value | Source |
| --- | --- | --- |
| Library | Concentus 2.2.2, managed (`OpusCodecFactory.AttemptToUseNativeLibrary = false`) | `OggAudioCodec.cs:25`; csproj:24 |
| Input accepted | PCM16 or float32 WAV, mono/stereo, any rate | `OpusAssetEncoder.cs:20-24` |
| Resampling | NAudio `WdlResamplingSampleProvider` to 48,000 Hz (only if rate ≠ 48 kHz) | `OpusAssetEncoder.cs:29` |
| Channels | source channels kept (1 or 2); no downmix | `OpusAssetEncoder.cs:45`; `OggAudioCodec.cs:139` |
| Application | `OPUS_APPLICATION_AUDIO` | `OggAudioCodec.cs:139` |
| Bitrate | 96,000 bit/s | `OggAudioCodec.cs:21,140` |
| VBR | `UseVBR = true` (constrained-VBR flag left at library default) | `OggAudioCodec.cs:141` |
| Complexity | 10 | `OggAudioCodec.cs:142` |
| Frame size | 960 samples = 20 ms at 48 kHz | `OggAudioCodec.cs:20,175` |
| Pre-skip | `encoder.Lookahead` | `OggAudioCodec.cs:143-144` |
| Tail | zero-padded last frame; final granule = pre-skip + source frames (exact length on decode) | `OggAudioCodec.cs:159-181` |
| OpusHead | version 1, channels, pre-skip, input rate 48000, output gain 0, mapping family 0 (19 bytes) | `OggAudioCodec.cs:148-152` |
| OpusTags | vendor `"CrossVoice"`, zero user comments | `OggAudioCodec.cs:153-157` |
| Ogg paging | header and tags on their own pages; audio packets grouped up to 255 lacing values per page; intermediate granule = packets×960; EOS on last page; serial = `TickCount64 ^ 0x43564F50` | `OggAudioCodec.cs:145-182, 188-216` |
| Container extension | `.opus` | `ManagedAudioFormat.cs:14` |

Passthrough: when a user adds an Ogg Vorbis/Opus file, Overlay stores it byte-for-byte if its in-process decoder decodes it fully and agrees with ffmpeg within 2048 frames; otherwise it re-encodes with the parameters above (`ExternalAudioImporter.cs:164-170, 241-256`). A package's `.opus` payload is never re-encoded on import; a package WAV is later converted to Opus automatically when the Profile is opened for editing.

---

### 6. What happens to a minimal Profile on import

- Required: `appearance` (complete, valid), `behavior`, explicit `cover: null`. Not required: any binding (positional, page navigation, independent, tactical, hide), cover image, description. "Unbound and valid empty/zero-Page structures are not blockers" (`docs\source\product\product-software-design.md:1126`; `ImportCandidateValidation.cs:40-65` only flags invalid/conflicting bindings).
- Flow: package → durable import candidate (`Staging` → `Pending`) → required validation → if no blocking diagnostic, **automatic promotion** (no Save/Finalize) → registered as a new Profile (new ProfileId, new AssetIds, revision 1, de-duplicated name) → selected in the Workspace editor if the user did not navigate meanwhile and no other Workspace edit is open; no activation (`Profile8PortabilityService.cs:40-45, 81-88`; `Profile8Consumers.cs:74-79, 31-42`; `ProfileImport.cs:268-283`; tech-arch `technical-architecture.md:9046-9058`).
- With blocking issues (empty names, invalid gains, missing/undecodable audio, clips > 10 s, binding conflicts that the Desktop auto-repair did not clear) the candidate stays in "Review imported Profiles" for manual correction; the final correction triggers automatic promotion (`StudioShellViewModel.Portability.cs:273-278`; `product-software-design.md:1126-1128`).
- Profile bindings that conflict with the user's global shortcuts are cleared automatically by Desktop, then the candidate is rechecked (`StudioShellViewModel.Portability.cs:243-271`).
- Name collision: `<name> - Copia 1`, `- Copia 2`, … (case-insensitive; `ProfileImport.cs:280-282`). Re-importing the same package creates another independent Profile (new ids) — no overwrite (Community download has its own overwrite planner, `docs\source\community\architecture.md:154`).
- WAV payloads are converted to Opus 96 kbps in the background once the user opens the Profile for editing (`ManagedAudioConversion.cs:7-17`).

---

### 7. Maintained documentation

No dedicated current `.cvo` specification exists under `docs\source`; the relevant material is spread over:

- `docs\source\technical\technical-architecture.md`
  - line 7963 `### C2-PERF01 — native Ogg Vorbis/Opus managed audio (D24)` (manifest7, decoder, encoder 96 kbps VBR, conversion).
  - line 7977 `### C2-PERF02 — owner UX/performance items (D25/D26)` (10 s rule on the selection).
  - line 8192 `### Profile Portability`.
  - line 9014 `## 11.8 Import and Export` with `### Profile Import` (9028, CVO1 7z/LZMA2 subset), `### Profile Portability` (9034, bounds), `### Audio Asset References` (9040), `### Import with Missing Audio Assets` (9044), `### Duplicate Profiles` (9050, ` - Copia N`), `### Validation During Import` (9054), `### Version Compatibility` (9060), `### Import and Application State` (9070).
  - line 9100 `## 11.9 Sole native Profile8 transition`.
  - Note: several summary lines still say "supported manifests3/4/5/6" (e.g. 688, 8262, 8951); line 7970 says manifests ≤ 7; neither mentions manifest 8 (stale vs source).
- `docs\source\product\product-software-design.md`: line 324 `### Portable Profiles`; 1120 `## 6.8 Importing Profiles`; 1130 `## 6.9 Exporting Profiles`; 1136 `## 6.10 Profile Portability`; 3169 `## 17.2 Import Process`.
- `docs\source\community\architecture.md`: lines 634-639 (C6-VOICE01: writer selects manifest 8 for a description; `InspectRequired` accepts 7 and 8; server inspector range 3–8); line 154 (Community download imports through the same Desktop import).
- `docs\source\community\functional.md`: line 65 server rules (limits; text says "Profile8 manifest 3–6", stale), line 69 package ≤ 100 MiB.
- `docs\source\v42-1\V42_1_Application_architecture.md`: `## 5. CVO1 envelope, candidate versions and promotion authority` (line 76); `V42_1_Application_functional.md`: `## 5. Import, Export, Duplicate and repairable candidates` (line 65).
- `docs\source\v42\V42_Application_architecture.md`: `## M. CVO1 container, Import, durable repair and promotion` (line 431); `V42_Application_functional.md`: `## 16. CVO Export, Import and durable manual repair` (line 420).
- `docs\source\f02\F02_Application_functional.md`: `## 6. Persistence and portability` (line 64).
- `docs\source\chapters\14-project-structure.md`: `### Profile Portability` (line 2178).
- Outside `docs\source` (historical manifest1 spec referenced by tech-arch line 9032): `docs\crossvoice\v42-completion\m5-port01\CVO_FORMAT_SPECIFICATION.md` (`# CVO package format 1`: Container, Exact logical membership, Manifest schema, Completeness and repair boundary, Resource ceilings), `MANIFEST_AND_INTEGRITY.md`, `IMPORT_SECURITY_MODEL.md`; C2-PERF01 study/plan under `docs\crossvoice\community-c06\C2-PERF01\`.

---

### 8. Not confirmed / open points

1. Manifest 8 rejection (1.3) is from source reading only; not reproduced.
2. The example package was not decoded by Overlay's codec (no build/run allowed). JSON syntax, id uniqueness and asset path/id consistency were checked with a scratch script.
3. Guid parsing strictness (hyphenated `D` only) and BOM handling are System.Text.Json behaviour, not verified in this repository.
4. 7-Zip CLI switches in 2.1 are an inference about 7-Zip, not tested; SharpCompress 0.50.5 with Overlay's settings is the only proven writer.
5. Concentus constrained-VBR default and exact `Lookahead` value were not looked up in the library.
6. Whether the imported Profile is auto-selected depends on `WorkspaceEditingProfile` being null and the user not navigating during import (`Profile8Consumers.cs:41, 77`).
