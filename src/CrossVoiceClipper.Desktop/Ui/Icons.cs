using System.Windows.Media;

namespace CrossVoiceClipper.Desktop.Ui;

/// <summary>The mockups' stroke icons (docs/design/s0-foundation-20261118/build.py) as WPF
/// geometries in a 24 × 24 box.</summary>
public static class Icons
{
    public static readonly Geometry Grid = G("M4,4 h7 v7 h-7 z M13,4 h7 v7 h-7 z M4,13 h7 v7 h-7 z M13,13 h7 v7 h-7 z");
    /// <summary>The vertical window's «Colocación»: two panels, one beside the other.</summary>
    public static readonly Geometry Panels = G("M4,5 h16 v14 h-16 z M12,5 v14");
    public static readonly Geometry Tag = G("M3,12 V4 h8 l9,9 l-8,8 z M6,7.5 a1.5,1.5 0 1 0 3,0 a1.5,1.5 0 1 0 -3,0");
    public static readonly Geometry Chip = G("M7,7 h10 v10 h-10 z M9,3 v4 M15,3 v4 M9,17 v4 M15,17 v4 M3,9 h4 M3,15 h4 M17,9 h4 M17,15 h4");
    public static readonly Geometry Export = G("M12,15 V3 M7,8 l5,-5 l5,5 M4,14 v5 a2,2 0 0 0 2,2 h12 a2,2 0 0 0 2,-2 v-5");
    public static readonly Geometry Sliders = G("M4,6 h10 M18,6 h2 M4,12 h4 M12,12 h8 M4,18 h12 M14,6 a2,2 0 1 0 4,0 a2,2 0 1 0 -4,0 M8,12 a2,2 0 1 0 4,0 a2,2 0 1 0 -4,0 M16,18 a2,2 0 1 0 4,0 a2,2 0 1 0 -4,0");
    public static readonly Geometry Report = G("M3,12 a9,9 0 1 0 18,0 a9,9 0 1 0 -18,0 M12,7 v6 M12,16.5 v0.5");
    public static readonly Geometry Folder = G("M3,7 a2,2 0 0 1 2,-2 h4 l2,2 h8 a2,2 0 0 1 2,2 v8 a2,2 0 0 1 -2,2 H5 a2,2 0 0 1 -2,-2 z");
    public static readonly Geometry Plus = G("M12,5 v14 M5,12 h14");
    public static readonly Geometry Arrow = G("M5,12 h14 M13,6 l6,6 l-6,6");
    public static readonly Geometry Back = G("M19,12 H5 M11,6 l-6,6 l6,6");
    public static readonly Geometry Dots = G("M4.2,12 a0.8,0.8 0 1 0 1.6,0 a0.8,0.8 0 1 0 -1.6,0 M11.2,12 a0.8,0.8 0 1 0 1.6,0 a0.8,0.8 0 1 0 -1.6,0 M18.2,12 a0.8,0.8 0 1 0 1.6,0 a0.8,0.8 0 1 0 -1.6,0");
    public static readonly Geometry Pencil = G("M4,20 h4 L19,9 l-4,-4 L4,16 z M14,6 l4,4");
    public static readonly Geometry Trash = G("M4,7 h16 M9,7 V4 h6 v3 M6,7 l1,13 h10 l1,-13 M10,11 v6 M14,11 v6");
    public static readonly Geometry Globe = G("M3,12 a9,9 0 1 0 18,0 a9,9 0 1 0 -18,0 M3,12 h18 M12,3 c3,3.5 3,14.5 0,18 M12,3 c-3,3.5 -3,14.5 0,18");
    public static readonly Geometry Alert = G("M12,3 l10,18 H2 z M12,10 v5 M12,18 v0.5");
    public static readonly Geometry Copy = G("M8,8 h12 v12 h-12 z M16,8 V5 a1,1 0 0 0 -1,-1 H5 a1,1 0 0 0 -1,1 v10 a1,1 0 0 0 1,1 h3");
    public static readonly Geometry Refresh = G("M20,11 a8,8 0 1 0 -2.3,5.7 M20,4 v7 h-7");
    public static readonly Geometry Info = G("M3,12 a9,9 0 1 0 18,0 a9,9 0 1 0 -18,0 M12,11 v6 M12,7.5 v0.5");
    public static readonly Geometry Drive = G("M3,13 h18 v7 h-18 z M5,13 l2,-8 h10 l2,8 M16,16.5 h0.5");
    public static readonly Geometry External = G("M14,4 h6 v6 M20,4 l-9,9 M18,14 v5 a1,1 0 0 1 -1,1 H5 a1,1 0 0 1 -1,-1 V7 a1,1 0 0 1 1,-1 h5");
    public static readonly Geometry Search = G("M4,11 a7,7 0 1 0 14,0 a7,7 0 1 0 -14,0 M20,20 l-3.5,-3.5");
    public static readonly Geometry Check = G("M5,12 l4,4 l10,-10");
    public static readonly Geometry Close = G("M6,6 l12,12 M18,6 L6,18");
    public static readonly Geometry Bulb = G("M9,18 h6 M10,21 h4 M12,3 a6,6 0 0 0 -4,10.5 c0.8,0.8 1,1.5 1,2.5 h6 c0,-1 0.2,-1.7 1,-2.5 A6,6 0 0 0 12,3 z");

    // Slice S1 (docs/design/s1-models-20261118/build.py): the models, the GPU and the download.
    public static readonly Geometry Engine = G("M9,12 a3,3 0 1 0 6,0 a3,3 0 1 0 -6,0 M12,2.5 v3 M12,18.5 v3 M2.5,12 h3 M18.5,12 h3 M5.3,5.3 l2.1,2.1 M16.6,16.6 l2.1,2.1 M5.3,18.7 l2.1,-2.1 M16.6,7.4 l2.1,-2.1");
    public static readonly Geometry Wave = G("M3,12 h2 M7,8 v8 M11,5 v14 M15,9 v6 M19,11 v2");
    public static readonly Geometry Voice = G("M8,8 a4,4 0 1 0 8,0 a4,4 0 1 0 -8,0 M4,21 a8,8 0 0 1 16,0");
    public static readonly Geometry Spark = G("M12,3 l1.8,5.2 L19,10 l-5.2,1.8 L12,17 l-1.8,-5.2 L5,10 l5.2,-1.8 z");
    public static readonly Geometry Gpu = G("M5,7 h14 a2,2 0 0 1 2,2 v6 a2,2 0 0 1 -2,2 h-14 a2,2 0 0 1 -2,-2 v-6 a2,2 0 0 1 2,-2 z M6.5,12 a2.5,2.5 0 1 0 5,0 a2.5,2.5 0 1 0 -5,0 M13.5,12 a2.5,2.5 0 1 0 5,0 a2.5,2.5 0 1 0 -5,0");
    // M1 (174 B): system memory, a memory module.
    public static readonly Geometry Memory = G("M3,7 h18 v9 h-18 z M6,10 h3 v3 h-3 z M10.5,10 h3 v3 h-3 z M15,10 h3 v3 h-3 z M6,16 v3 M10,16 v3 M14,16 v3 M18,16 v3");
    public static readonly Geometry Download = G("M12,3 v12 M7,10 l5,5 l5,-5 M4,17 v2 a2,2 0 0 0 2,2 h12 a2,2 0 0 0 2,-2 v-2");
    public static readonly Geometry WifiOff = G("M2,8.5 a15,15 0 0 1 20,0 M5,12 a10,10 0 0 1 14,0 M8.5,15.5 a5,5 0 0 1 7,0 M12,19 h0.01 M3,3 l18,18");
    public static readonly Geometry FilePlus = G("M7,3 h7 l5,5 v13 h-12 z M14,3 v5 h5 M13,11 v6 M10,14 h6");
    /// <summary>M6.2: a page of a wiki, and pasting its text.</summary>
    public static readonly Geometry Doc = G("M6,3 h8 l4,4 v14 h-12 z M14,3 v4 h4 M9,12 h6 M9,16 h6");

    // Slice S2 (docs/design/s2-categories-20261118/build.py): templates, audio and clips.
    public static readonly Geometry Lock = G("M5,11 h14 v9 h-14 z M8,11 V8 a4,4 0 0 1 8,0 v3");
    public static readonly Geometry Layers = G("M12,3 l9,5 l-9,5 l-9,-5 z M3,13 l9,5 l9,-5");
    public static readonly Geometry Volume = G("M4,9 h4 l5,-4 v14 l-5,-4 H4 z M16.5,8.5 a5,5 0 0 1 0,7 M19,6 a8.5,8.5 0 0 1 0,12");
    /// <summary>D254 (183 A): an image, for a project's cover.</summary>
    public static readonly Geometry Image = G("M5,5 h14 a2,2 0 0 1 2,2 v10 a2,2 0 0 1 -2,2 h-14 a2,2 0 0 1 -2,-2 v-10 a2,2 0 0 1 2,-2 z M7,10 a1.5,1.5 0 1 0 3,0 a1.5,1.5 0 1 0 -3,0 M4,17 l5,-4 l3.5,2.5 L16,12 l5,4.5");
    /// <summary>D251 (180 A): «Igualar el volumen de los clips», bars under one line.</summary>
    public static readonly Geometry Level = G("M4,20 V10 M9,20 V6 M14,20 V12 M19,20 V8 M2,3 H22");
    /// <summary>D316: «Igualar el tono de los clips», an equalizer's sliders.</summary>
    public static readonly Geometry Tone = G("M6,3 V21 M12,3 V21 M18,3 V21 M3.5,15 H8.5 M9.5,8 H14.5 M15.5,16.5 H20.5");
    public static readonly Geometry Clock = G("M3,12 a9,9 0 1 0 18,0 a9,9 0 1 0 -18,0 M12,7 v5 l3,2");

    // Slice S3 (docs/design/s3-sources-20261118/build.py): sources, links and the preview.
    public static readonly Geometry Film = G("M5,5 h14 a2,2 0 0 1 2,2 v10 a2,2 0 0 1 -2,2 h-14 a2,2 0 0 1 -2,-2 v-10 a2,2 0 0 1 2,-2 z M7,5 v14 M17,5 v14 M3,9 h4 M3,15 h4 M17,9 h4 M17,15 h4");
    public static readonly Geometry Music = G("M9,18 V5 l11,-2 v13 M3,18 a3,3 0 1 0 6,0 a3,3 0 1 0 -6,0 M14,16 a3,3 0 1 0 6,0 a3,3 0 1 0 -6,0");
    public static readonly Geometry Link = G("M10,14 a4,4 0 0 0 5.7,0 l3,-3 a4,4 0 0 0 -5.7,-5.7 l-1,1 M14,10 a4,4 0 0 0 -5.7,0 l-3,3 a4,4 0 0 0 5.7,5.7 l1,-1");
    public static readonly Geometry Eye = G("M2,12 s3.6,-7 10,-7 s10,7 10,7 s-3.6,7 -10,7 S2,12 2,12 z M9,12 a3,3 0 1 0 6,0 a3,3 0 1 0 -6,0");
    public static readonly Geometry ChevronDown = G("M6,9 l6,6 l6,-6");
    public static readonly Geometry ChevronRight = G("M9,6 l6,6 l-6,6");
    public static readonly Geometry Tool = G("M14.7,6.3 a4,4 0 0 0 -5.4,5.4 L4,17 l3,3 l5.3,-5.3 a4,4 0 0 0 5.4,-5.4 l-2.5,2.5 l-2.5,-0.5 l-0.5,-2.5 z");
    /// <summary>Filled shapes: draw them with a fill, not a stroke.</summary>
    public static readonly Geometry Play = G("M8,5 v14 l11,-7 z");
    public static readonly Geometry Pause = G("M7,5 h3.5 v14 h-3.5 z M13.5,5 h3.5 v14 h-3.5 z");
    /// <summary>Filled: a sample that is playing stops with it (S4).</summary>
    public static readonly Geometry Stop = G("M6.5,6.5 h11 v11 h-11 z");

    // Slice S4 (docs/design/s4-voices-20261119/build.py): voices, the single-voice question and answers.
    public static readonly Geometry Mic = G("M9,5 a3,3 0 0 1 6,0 v6 a3,3 0 0 1 -6,0 z M5,11 a7,7 0 0 0 14,0 M12,18 v3");
    public static readonly Geometry Undo = G("M9,14 L4,9 l5,-5 M4,9 h11 a5,5 0 0 1 0,10 h-3");
    // S7: the clip editor (71 A, 72).
    public static readonly Geometry Scissors = G("M9,7 a3,3 0 1 1 -6,0 a3,3 0 1 1 6,0 M9,17 a3,3 0 1 1 -6,0 a3,3 0 1 1 6,0 M8.5,8.5 L20,19 M8.5,15.5 L20,5");
    public static readonly Geometry Join = G("M4,7 h6 v10 h-6 M20,7 h-6 v10 h6 M10,12 h4");
    public static readonly Geometry Skip = G("M6,5 l9,7 l-9,7 z M18,5 v14");
    public static readonly Geometry ChevronLeft = G("M15,6 l-6,6 l6,6");

    // Slice S5 (docs/design/s5-extraction-20261119/build.py): extraction, the Library and noise reduction.
    /// <summary>Two strokes, for «Pausar» inside a button (the filled <see cref="Pause"/> is for fills).</summary>
    public static readonly Geometry PauseLine = G("M8,5 v14 M16,5 v14");
    /// <summary>D278: a person and a question mark, a voice I keep saying «No» to.</summary>
    public static readonly Geometry VoiceQuestion = G("M6,8 a4,4 0 1 0 8,0 a4,4 0 1 0 -8,0 M3,21 c1.3,-4 4,-6 7,-6 c1.4,0 2.7,0.4 3.8,1.1 M17,15.5 a2,2 0 1 1 2.6,1.9 c-0.4,0.2 -0.6,0.5 -0.6,0.9 V19 M19,21.5 v0.1");
    public static readonly Geometry Users = G("M5.5,8 a3.5,3.5 0 1 0 7,0 a3.5,3.5 0 1 0 -7,0 M2.5,20 a6.5,6.5 0 0 1 13,0 M16,4.5 a3.5,3.5 0 0 1 0,7 M18,14 a6.5,6.5 0 0 1 3.5,6");
    /// <summary>Noise reduction: a voice's bars with a spark of cleaning.</summary>
    public static readonly Geometry Echo = G("M3,12 h2 M7,8.5 v7 M11,5.5 v13 M15,9 a4.5,4.5 0 0 1 0,6 M18,6.5 a8.5,8.5 0 0 1 0,11");
    public static readonly Geometry Denoise = G("M3,12 h2 M7,9 v6 M11,6 v12 M15,10 v4 M18.5,3 l0.9,2.1 l2.1,0.9 l-2.1,0.9 l-0.9,2.1 l-0.9,-2.1 l-2.1,-0.9 l2.1,-0.9 z");
    /// <summary>S10: sending a report (a paper plane).</summary>
    /// <summary>S10: what a report never carries (a shield with a check).</summary>
    public static readonly Geometry Shield = G("M12,3 l8,3 v6 c0,5 -3.5,8 -8,9 c-4.5,-1 -8,-4 -8,-9 V6 z M9,12 l2,2 l4,-4");
    /// <summary>S10: a technical problem (a wrench).</summary>
    public static readonly Geometry Wrench = G("M14.5,5.5 a4,4 0 0 0 5,5 L12,18 a2.1,2.1 0 0 1 -3,-3 l7.5,-7.5 M14.5,5.5 L17,3 l4,4 l-2.5,2.5");

    // Slice N2 (docs/design/n2-phrase-composer-20261210/build.py): composed lines, «A la Biblioteca» and «Otras tres».
    public static readonly Geometry Puzzle = G("M10,4 a2,2 0 1 1 4,0 v2 h4 v4 h-2 a2,2 0 1 0 0,4 h2 v4 h-4 v-2 a2,2 0 1 0 -4,0 v2 H6 v-4 h2 a2,2 0 1 0 0,-4 H6 V6 h4 z");
    public static readonly Geometry Save = G("M5,4 h11 l3,3 v13 H5 z M8,4 v5 h7 V4 M8,20 v-6 h8 v6");
    public static readonly Geometry Shuffle = G("M4,7 h3 l10,10 h3 M4,17 h3 l3,-3 M14,10 l3,-3 h3 M18,5 l2,2 l-2,2 M18,15 l2,2 l-2,2");

    // Slice M2 (docs/design/m2-large-projects-20261217/build.py): a folder of Clipper's own library (177 A).
    public static readonly Geometry Library = G("M4,4 h4 v16 H4 z M10,4 h4 v16 h-4 z M16.5,4.6 l3.8,-1 l3.2,15.4 l-3.8,1 z");

    // Slice M8 (docs/design/assistant-panel-20261221/build.py): the assistant.
    public static readonly Geometry Chat = G("M4,5 h16 v11 H11 l-5,4 v-4 H4 z M8,10.5 h0.01 M12,10.5 h0.01 M16,10.5 h0.01");
    public static readonly Geometry Hand = G("M8,12 V5.5 a1.5,1.5 0 0 1 3,0 V11 M11,10.5 v-6 a1.5,1.5 0 0 1 3,0 V11 M14,11 V6 a1.5,1.5 0 0 1 3,0 v8 a6,6 0 0 1 -6,6 c-3,0 -4.4,-1.6 -5.6,-4 L4,13.2 a1.4,1.4 0 0 1 2.4,-1.4 L8,14");
    public static readonly Geometry Ban = G("M3,12 a9,9 0 1 0 18,0 a9,9 0 1 0 -18,0 M5.6,5.6 l12.8,12.8");
    public static readonly Geometry List = G("M9,6 h11 M9,12 h11 M9,18 h11 M4.5,6 h0.01 M4.5,12 h0.01 M4.5,18 h0.01");
    public static readonly Geometry Resize = G("M4,12 h16 M8,8 l-4,4 l4,4 M16,8 l4,4 l-4,4");
    public static readonly Geometry Up = G("M12,19 V5 M6,11 l6,-6 l6,6");
    // Slice M7.1 (docs/design/assistant-guide-20261221/build.py): the guide.
    public static readonly Geometry Book = G("M5,4 h11 a3,3 0 0 1 3,3 v13 H8 a3,3 0 0 1 -3,-3 z M5,17 a3,3 0 0 1 3,-3 h11");
    /// <summary>M9.1 (docs/design/m9-assistant-20261224/build.py, 259 A): Clipper's own code.</summary>
    public static readonly Geometry Code = G("M9,7 l-5,5 l5,5 M15,7 l5,5 l-5,5");
    // 227 A (docs/design/library-order-20261222/build.py): the Library's headers that order it.
    public static readonly Geometry Down = G("M12,5 v14 M6,13 l6,6 l6,-6");
    public static readonly Geometry UpDown = G("M8,9 l4,-4 l4,4 M8,15 l4,4 l4,-4");

    static Geometry G(string data)
    {
        var geometry = Geometry.Parse(data);
        geometry.Freeze();
        return geometry;
    }
}
