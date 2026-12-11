using NuggetDl.Core;
using NuggetDl.Core.Audio;
using NuggetDl.Core.Extraction;
using NuggetDl.Core.Sources;
using NuggetDl.Core.Video;
using NuggetDl.CriInterop;
using NuggetDl.UnityInterop;
using System.CommandLine;

namespace NuggetDl.Cli;

/// <summary>
/// Targets System.CommandLine 3.0.0-preview.7, whose API differs a lot from
/// the older 2.0.0-betas (SetAction instead of SetHandler, Options.Add /
/// Arguments.Add instead of collection-initializer add, Required instead of
/// IsRequired, Parse(args).Invoke() instead of InvokeAsync(args) directly on
/// the command). Confirmed working against this exact API in the last build.
///
/// `list` now goes through SourceSetBuilder: --preset defaults to "global" when nothing else is
/// given, or --primary/--patch/--obb/--game-dir can be set explicitly.
/// </summary>
public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        var patternsArgument = new Argument<string[]>("patterns")
        {
            Description = "Only print bundles containing all of these (case-insensitive substring)",
        };

        var presetOption = new Option<string?>("--preset")
        {
            Description = "Preset to use for primary and patch: global, korea, japan, taiwan, china, china-beta",
        };

        var primaryOption = new Option<string?>("--primary")
        {
            Description = "Primary source to use: obb, local, EN_PC, KR_PC, JP_PC, TW_PC, CN_PC, CN_PC_BETA",
        };

        var obbOption = new Option<string?>("--obb")
        {
            Description = "Path to obb file. Only valid when --primary is 'obb'",
        };

        var gameDirOption = new Option<string?>("--game-dir")
        {
            Description = "Path to an installed game directory. Only valid when --primary is 'local'",
        };

        var patchOption = new Option<string?>("--patch")
        {
            Description = "Patch source to use, e.g. EN_PC",
        };

        var versionOption = new Option<string?>("--version")
        {
            Description = "The client version to use, e.g. 4.5.0. Inferred by default",
        };

        var prereleaseOption = new Option<bool>("--prerelease")
        {
            Description = "Use the prerelease patch source, if available",
        };

        var namesOption = new Option<string?>("--names")
        {
            Description = "Bundle name catalog used to name hashed bundles. Defaults to the file written by scan-names",
        };

        var listCommand = new Command("list", "List all available bundles");
        listCommand.Arguments.Add(patternsArgument);
        listCommand.Options.Add(presetOption);
        listCommand.Options.Add(primaryOption);
        listCommand.Options.Add(obbOption);
        listCommand.Options.Add(gameDirOption);
        listCommand.Options.Add(patchOption);
        listCommand.Options.Add(versionOption);
        listCommand.Options.Add(prereleaseOption);
        listCommand.Options.Add(namesOption);

        listCommand.SetAction(async (parseResult, cancellationToken) =>
        {
            var options = new SourceSetOptions(
                Preset: parseResult.GetValue(presetOption),
                Prerelease: parseResult.GetValue(prereleaseOption),
                Primary: parseResult.GetValue(primaryOption),
                Obb: parseResult.GetValue(obbOption),
                GameDir: parseResult.GetValue(gameDirOption),
                Patch: parseResult.GetValue(patchOption),
                Version: parseResult.GetValue(versionOption),
                NamesPath: parseResult.GetValue(namesOption));

            var patterns = parseResult.GetValue(patternsArgument) ?? [];
            await RunListAsync(patterns, options, cancellationToken);
            return 0;
        });

        var bundlesArgument = new Argument<string[]>("bundles")
        {
            Description = "Exact bundle names to extract, e.g. assets/temp/bytes/share/weekchallenge.ab",
        };

        var outputOption = new Option<string>("--output")
        {
            Description = "Directory to write extracted files to",
            Required = true,
        };

        var patternOption = new Option<string[]>("--pattern")
        {
            Description = "Also select bundles containing all of these (case-insensitive substring); repeatable",
        };

        var allOption = new Option<bool>("--all")
        {
            Description = "Select every bundle the source set can list",
        };

        var allTempOption = new Option<bool>("--all-temp")
        {
            Description = "Select every temp (text) bundle",
        };

        var allImagesOption = new Option<bool>("--all-images")
        {
            Description = "Select every texture bundle",
        };

        var allAudioOption = new Option<bool>("--all-audio")
        {
            Description = "Select every audio (.acb) bundle",
        };

        var allVideoOption = new Option<bool>("--all-video")
        {
            Description = "Select every video (.usm) bundle",
        };

        var hlsOption = new Option<bool>("--hls")
        {
            Description = "Also generate an HLS variant playlist for each video, alongside the MP4",
        };

        var assetOption = new Option<string[]>("--asset")
        {
            Description = "Extract only this asset, found through the asset index, e.g. assets/product/texture/image/<folder>/<name>.png; repeatable",
        };

        var assetListOption = new Option<string?>("--asset-list")
        {
            Description = "File with one asset path per line, extracted like --asset",
        };

        var assetIndexOption = new Option<string?>("--asset-index")
        {
            Description = "Asset index written by scan-assets. Defaults to the shared asset index location",
        };

        var extractCommand = new Command("extract", "Extract one or more bundles to disk");
        extractCommand.Arguments.Add(bundlesArgument);
        extractCommand.Options.Add(outputOption);
        extractCommand.Options.Add(patternOption);
        extractCommand.Options.Add(allOption);
        extractCommand.Options.Add(allTempOption);
        extractCommand.Options.Add(allImagesOption);
        extractCommand.Options.Add(allAudioOption);
        extractCommand.Options.Add(allVideoOption);
        extractCommand.Options.Add(hlsOption);
        extractCommand.Options.Add(assetOption);
        extractCommand.Options.Add(assetListOption);
        extractCommand.Options.Add(assetIndexOption);
        extractCommand.Options.Add(presetOption);
        extractCommand.Options.Add(primaryOption);
        extractCommand.Options.Add(obbOption);
        extractCommand.Options.Add(gameDirOption);
        extractCommand.Options.Add(patchOption);
        extractCommand.Options.Add(versionOption);
        extractCommand.Options.Add(prereleaseOption);
        extractCommand.Options.Add(namesOption);

        extractCommand.SetAction(async (parseResult, cancellationToken) =>
        {
            var options = new SourceSetOptions(
                Preset: parseResult.GetValue(presetOption),
                Prerelease: parseResult.GetValue(prereleaseOption),
                Primary: parseResult.GetValue(primaryOption),
                Obb: parseResult.GetValue(obbOption),
                GameDir: parseResult.GetValue(gameDirOption),
                Patch: parseResult.GetValue(patchOption),
                Version: parseResult.GetValue(versionOption),
                NamesPath: parseResult.GetValue(namesOption));

            var selection = new BundleSelection(
                Explicit: parseResult.GetValue(bundlesArgument) ?? [],
                Patterns: parseResult.GetValue(patternOption) ?? [],
                All: parseResult.GetValue(allOption),
                AllTemp: parseResult.GetValue(allTempOption),
                AllImages: parseResult.GetValue(allImagesOption),
                AllAudio: parseResult.GetValue(allAudioOption),
                AllVideo: parseResult.GetValue(allVideoOption));

            var output = parseResult.GetValue(outputOption)!;
            var hls = parseResult.GetValue(hlsOption);
            var assets = (parseResult.GetValue(assetOption) ?? []).ToList();
            var assetList = parseResult.GetValue(assetListOption);
            if (assetList is not null)
            {
                if (!File.Exists(assetList))
                {
                    Console.Error.WriteLine($"Asset list {assetList} not found");
                    return 1;
                }

                assets.AddRange(File.ReadLines(assetList).Select(line => line.Trim()).Where(line => line.Length > 0));
            }

            var assetIndex = parseResult.GetValue(assetIndexOption) ?? AssetCatalog.DefaultPath;
            return await RunExtractAsync(selection, assets, assetIndex, output, hls, options, cancellationToken);
        });

        var root = new RootCommand("nugget-dl");
        root.Subcommands.Add(listCommand);
        root.Subcommands.Add(extractCommand);

        var spineBundlesArgument = new Argument<string[]>("bundles")
        {
            Description = "Bundle names to extract Spine skeletons from",
        };

        var spineCommand = new Command("spine", "Extract Spine skeletons from one or more bundles");
        spineCommand.Arguments.Add(spineBundlesArgument);
        spineCommand.Options.Add(outputOption);
        spineCommand.Options.Add(presetOption);
        spineCommand.Options.Add(primaryOption);
        spineCommand.Options.Add(obbOption);
        spineCommand.Options.Add(gameDirOption);
        spineCommand.Options.Add(patchOption);
        spineCommand.Options.Add(versionOption);
        spineCommand.Options.Add(prereleaseOption);
        spineCommand.Options.Add(namesOption);

        spineCommand.SetAction(async (parseResult, cancellationToken) =>
        {
            var options = new SourceSetOptions(
                Preset: parseResult.GetValue(presetOption),
                Prerelease: parseResult.GetValue(prereleaseOption),
                Primary: parseResult.GetValue(primaryOption),
                Obb: parseResult.GetValue(obbOption),
                GameDir: parseResult.GetValue(gameDirOption),
                Patch: parseResult.GetValue(patchOption),
                Version: parseResult.GetValue(versionOption),
                NamesPath: parseResult.GetValue(namesOption));

            var bundles = parseResult.GetValue(spineBundlesArgument) ?? [];
            var output = parseResult.GetValue(outputOption)!;
            await RunSpineAsync(bundles, output, options, cancellationToken);
            return 0;
        });

        root.Subcommands.Add(spineCommand);

        var catalogOutputOption = new Option<string?>("--output")
        {
            Description = "File to write the bundle name catalog to. Defaults to the shared catalog location",
        };

        var parallelismOption = new Option<int>("--parallel")
        {
            Description = "Number of bundles to read at once",
            DefaultValueFactory = _ => Environment.ProcessorCount,
        };

        var scanNamesCommand = new Command(
            "scan-names", "Build the bundle name catalog by reading the name each bundle records about itself");
        scanNamesCommand.Options.Add(catalogOutputOption);
        scanNamesCommand.Options.Add(parallelismOption);
        scanNamesCommand.Options.Add(presetOption);
        scanNamesCommand.Options.Add(primaryOption);
        scanNamesCommand.Options.Add(obbOption);
        scanNamesCommand.Options.Add(gameDirOption);
        scanNamesCommand.Options.Add(patchOption);
        scanNamesCommand.Options.Add(versionOption);
        scanNamesCommand.Options.Add(prereleaseOption);
        scanNamesCommand.Options.Add(namesOption);

        scanNamesCommand.SetAction(async (parseResult, cancellationToken) =>
        {
            var options = new SourceSetOptions(
                Preset: parseResult.GetValue(presetOption),
                Prerelease: parseResult.GetValue(prereleaseOption),
                Primary: parseResult.GetValue(primaryOption),
                Obb: parseResult.GetValue(obbOption),
                GameDir: parseResult.GetValue(gameDirOption),
                Patch: parseResult.GetValue(patchOption),
                Version: parseResult.GetValue(versionOption),
                NamesPath: parseResult.GetValue(namesOption));

            var output = parseResult.GetValue(catalogOutputOption) ?? BundleNameCatalog.DefaultPath;
            var parallelism = Math.Max(1, parseResult.GetValue(parallelismOption));
            await RunScanNamesAsync(options, output, parallelism, cancellationToken);
            return 0;
        });

        root.Subcommands.Add(scanNamesCommand);

        var assetIndexOutputOption = new Option<string?>("--output")
        {
            Description = "File to write the asset index to. Defaults to the shared asset index location",
        };

        var scanPatternOption = new Option<string[]>("--pattern")
        {
            Description = "Only read bundles containing all of these (case-insensitive substring); repeatable. Defaults to \"texture\"",
        };

        var scanAllOption = new Option<bool>("--all")
        {
            Description = "Read every .ab bundle instead of only texture bundles",
        };

        var scanAssetsCommand = new Command(
            "scan-assets", "Build the asset index by reading which asset paths each bundle contains");
        scanAssetsCommand.Options.Add(assetIndexOutputOption);
        scanAssetsCommand.Options.Add(scanPatternOption);
        scanAssetsCommand.Options.Add(scanAllOption);
        scanAssetsCommand.Options.Add(parallelismOption);
        scanAssetsCommand.Options.Add(presetOption);
        scanAssetsCommand.Options.Add(primaryOption);
        scanAssetsCommand.Options.Add(obbOption);
        scanAssetsCommand.Options.Add(gameDirOption);
        scanAssetsCommand.Options.Add(patchOption);
        scanAssetsCommand.Options.Add(versionOption);
        scanAssetsCommand.Options.Add(prereleaseOption);
        scanAssetsCommand.Options.Add(namesOption);

        scanAssetsCommand.SetAction(async (parseResult, cancellationToken) =>
        {
            var options = new SourceSetOptions(
                Preset: parseResult.GetValue(presetOption),
                Prerelease: parseResult.GetValue(prereleaseOption),
                Primary: parseResult.GetValue(primaryOption),
                Obb: parseResult.GetValue(obbOption),
                GameDir: parseResult.GetValue(gameDirOption),
                Patch: parseResult.GetValue(patchOption),
                Version: parseResult.GetValue(versionOption),
                NamesPath: parseResult.GetValue(namesOption));

            var output = parseResult.GetValue(assetIndexOutputOption) ?? AssetCatalog.DefaultPath;
            var patterns = parseResult.GetValue(scanPatternOption) ?? [];
            var all = parseResult.GetValue(scanAllOption);
            var parallelism = Math.Max(1, parseResult.GetValue(parallelismOption));
            return await RunScanAssetsAsync(options, output, all ? [] : patterns.Length > 0 ? patterns : ["texture"], parallelism, cancellationToken);
        });

        root.Subcommands.Add(scanAssetsCommand);

        // Source problems (unknown preset, missing client config, unreachable CDN) are reported as one line, not
        // as a stack trace; anything else still goes to the default handler.
        try
        {
            return await root.Parse(args).InvokeAsync(new InvocationConfiguration { EnableDefaultExceptionHandler = false });
        }
        catch (SourceException e)
        {
            Console.Error.WriteLine(e.Message);
            return 1;
        }
    }

    /// <summary>
    /// Extracts each requested bundle together with its related bundles, so
    /// spines split across several .ab files combine correctly (see
    /// SpineCliBridge.ExtractGroup for why that grouping is required).
    /// Related bundles are found by name: the game packs a split spine as
    /// `<name>.ab` plus `<name>/<part>.ab`, so everything under the bundle's
    /// own directory prefix is loaded alongside it. Passing several bundles
    /// explicitly still works - they're grouped by prefix, and any extra
    /// bundle named on the command line joins the group it belongs to.
    /// </summary>
    private static async Task RunSpineAsync(
        string[] bundles, string outputDir, SourceSetOptions options, CancellationToken ct)
    {
        var bundleIndexReader = new UnityBundleIndexReader();
        var resolved = await SourceSetBuilder.BuildAsync(options, bundleIndexReader, ct);

        var decryptKeyBytes = string.IsNullOrEmpty(resolved.DecryptKey)
            ? null
            : System.Text.Encoding.UTF8.GetBytes(resolved.DecryptKey);

        var allBundles = await resolved.Sources.ListAllBundlesAsync(ct);
        var explicitlyRequested = new HashSet<string>(bundles, StringComparer.OrdinalIgnoreCase);

        foreach (var bundle in bundles)
        {
            try
            {
                var group = new List<string> { bundle };

                // `foo.ab` -> everything under `foo/`, which is where the game puts
                // the skeleton-data halves of a split spine.
                if (bundle.EndsWith(".ab", StringComparison.OrdinalIgnoreCase))
                {
                    var prefix = bundle[..^".ab".Length] + "/";
                    group.AddRange(allBundles
                        .Where(b => b.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                            && b.EndsWith(".ab", StringComparison.OrdinalIgnoreCase)
                            && !explicitlyRequested.Contains(b))
                        .OrderBy(b => b, StringComparer.Ordinal));
                }

                if (group.Count > 1)
                {
                    Console.Error.WriteLine(
                        $"{bundle}: loading {group.Count - 1} related bundle(s) for cross-bundle references");
                }

                var fetched = new List<(string, byte[])>();
                foreach (var member in group)
                {
                    fetched.Add((member, await resolved.Sources.FindBundleAsync(member, ct)));
                }

                SpineCliBridge.ExtractGroup(fetched, decryptKeyBytes, outputDir, resolved.Version);
            }
            catch (Exception e)
            {
                Console.Error.WriteLine($"Failed to extract spine from {bundle}: {e.Message}");
            }
        }
    }

    /// <summary>Bundle-selection flags shared by commands that operate on a
    /// chosen set of bundles.</summary>
    private sealed record BundleSelection(
        string[] Explicit, string[] Patterns, bool All, bool AllTemp, bool AllImages, bool AllAudio, bool AllVideo)
    {
        public bool HasAnyFilter => All || AllTemp || AllImages || AllAudio || AllVideo || Patterns.Length > 0;
    }

    /// <summary>Resolves a BundleSelection into the deduplicated, sorted set
    /// of bundle names to act on.</summary>
    private static async Task<List<string>> ResolveSelectionAsync(BundleSelection selection, SourceSet sources, CancellationToken ct)
    {
        var selected = new HashSet<string>(selection.Explicit, StringComparer.Ordinal);

        if (selection.HasAnyFilter)
        {
            var allBundles = await sources.ListAllBundlesAsync(ct);

            foreach (var bundle in allBundles)
            {
                var isAb = bundle.EndsWith(".ab", StringComparison.OrdinalIgnoreCase);
                if (selection.All
                    || (selection.AllTemp && isAb && bundle.Contains(AssetPaths.TempBundleMarker, StringComparison.Ordinal))
                    || (selection.AllImages && isAb && bundle.Contains(AssetPaths.TextureBundleMarker, StringComparison.Ordinal))
                    || (selection.AllAudio && bundle.EndsWith(".acb", StringComparison.OrdinalIgnoreCase))
                    || (selection.AllVideo && bundle.EndsWith(".usm", StringComparison.OrdinalIgnoreCase)))
                {
                    selected.Add(bundle);
                }
            }

            if (selection.Patterns.Length > 0)
            {
                foreach (var bundle in FilterBundles(allBundles, selection.Patterns))
                {
                    selected.Add(bundle);
                }
            }
        }

        return selected.OrderBy(b => b, StringComparer.Ordinal).ToList();
    }

    private static async Task<int> RunExtractAsync(
        BundleSelection selection,
        IReadOnlyList<string> assets,
        string assetIndexPath,
        string outputDir,
        bool hls,
        SourceSetOptions options,
        CancellationToken ct)
    {
        var bundleIndexReader = new UnityBundleIndexReader();
        var resolved = await SourceSetBuilder.BuildAsync(options, bundleIndexReader, ct);

        var bundles = await ResolveSelectionAsync(selection, resolved.Sources, ct);
        var wholeBundles = bundles.ToHashSet(StringComparer.Ordinal);
        var assetsByBundle = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var failCount = 0;
        var missingAssets = 0;

        if (assets.Count > 0)
        {
            var catalog = AssetCatalog.Load(assetIndexPath);
            if (catalog.Count == 0)
            {
                Console.Error.WriteLine($"No asset index at {assetIndexPath}; run scan-assets first");
                return 1;
            }

            foreach (var asset in assets.Select(AssetCatalog.Normalize).Distinct(StringComparer.Ordinal))
            {
                var bundle = catalog.BundleFor(asset);
                if (bundle is null)
                {
                    Console.Error.WriteLine($"Asset not in the index: {asset}");
                    missingAssets++;
                    continue;
                }

                if (!assetsByBundle.TryGetValue(bundle, out var wanted))
                {
                    wanted = new HashSet<string>(StringComparer.Ordinal);
                    assetsByBundle[bundle] = wanted;
                }

                wanted.Add(asset);
            }

            bundles = bundles.Union(assetsByBundle.Keys, StringComparer.Ordinal).OrderBy(b => b, StringComparer.Ordinal).ToList();
        }

        if (bundles.Count == 0)
        {
            Console.Error.WriteLine(missingAssets > 0 ? "None of the requested assets are in the index" : "No bundles specified");
            return 1;
        }

        // Separate concrete reader from the one SourceSetBuilder configured -
        // its own decrypt key needs setting independently.
        var contentReader = new UnityBundleContentReader();
        contentReader.SetDecryptKey(resolved.DecryptKey);

        // The CRI worker (audio/.acb/.awb, video/.usm demux) is only started
        // if something in this batch actually needs it - a plain .ab extract
        // shouldn't pay for spinning up uv/Python at all.
        var needsCri = bundles.Any(b =>
            b.EndsWith(".acb", StringComparison.OrdinalIgnoreCase) || b.EndsWith(".usm", StringComparison.OrdinalIgnoreCase));
        var needsVideo = bundles.Any(b => b.EndsWith(".usm", StringComparison.OrdinalIgnoreCase));

        CriWorkerClient? cri = null;
        string? criStartError = null;
        CueRegistry? cues = null;
        List<IVideoEncoder> videoEncoders = [new Mp4Encoder()];
        if (hls)
        {
            videoEncoders.Add(new HlsEncoder());
        }

        if (needsCri)
        {
            try
            {
                cri = CriWorkerClient.Start();
            }
            catch (Exception e)
            {
                criStartError = e.Message;
            }

            if (cri is not null && bundles.Any(b => b.EndsWith(".acb", StringComparison.OrdinalIgnoreCase)))
            {
                cues = new CueRegistry();
                try
                {
                    await cues.InitAsync(resolved.Sources, contentReader, resolved.Version, ct);
                }
                catch (Exception e)
                {
                    Console.Error.WriteLine(
                        $"Failed to load the audio cue sheet, falling back to per-bundle .awb lookup: {e.Message}");
                    cues = null;
                }
            }
        }

        if (needsVideo)
        {
            foreach (var encoder in videoEncoders)
            {
                await encoder.SetupAsync(ct);
            }
        }

        try
        {
            foreach (var bundle in bundles)
            {
                if (bundle.EndsWith(".awb", StringComparison.OrdinalIgnoreCase))
                {
                    continue; // pulled in alongside its .acb, not extracted on its own
                }

                try
                {
                    if (bundle.EndsWith(".ab", StringComparison.OrdinalIgnoreCase))
                    {
                        var bundleBytes = await resolved.Sources.FindBundleAsync(bundle, ct);
                        Func<string, bool>? include = !wholeBundles.Contains(bundle) && assetsByBundle.TryGetValue(bundle, out var wanted)
                            ? path => wanted.Contains(AssetCatalog.Normalize(path))
                            : null;
                        var contents = contentReader.LoadContents(bundleBytes, include);
                        BundleExtractor.ExtractBundle(
                            contents,
                            outputDir,
                            resolved.Version,
                            onExtracted: path => Console.WriteLine($"Extracted {path}"));
                    }
                    else if (bundle.EndsWith(".acb", StringComparison.OrdinalIgnoreCase))
                    {
                        if (cri is null)
                        {
                            throw new InvalidOperationException($"CRI worker unavailable: {criStartError}");
                        }

                        await ExtractAudioAsync(bundle, resolved.Sources, outputDir, cri, cues, ct);
                    }
                    else if (bundle.EndsWith(".usm", StringComparison.OrdinalIgnoreCase))
                    {
                        if (cri is null)
                        {
                            throw new InvalidOperationException($"CRI worker unavailable: {criStartError}");
                        }

                        await ExtractUsmAsync(bundle, resolved.Sources, outputDir, cri, videoEncoders, ct);
                    }
                    else
                    {
                        Console.Error.WriteLine($"Skipping {bundle}: unsupported bundle type");
                        failCount++;
                    }
                }
                catch (Exception e)
                {
                    Console.Error.WriteLine($"Failed to extract {bundle}: {e.Message}");
                    failCount++;
                }
            }
        }
        finally
        {
            if (cri is not null)
            {
                await cri.DisposeAsync();
            }
        }

        if (failCount > 0)
        {
            Console.Error.WriteLine($"{failCount} of {bundles.Count} bundle(s) failed");
        }

        if (missingAssets > 0)
        {
            Console.Error.WriteLine($"{missingAssets} asset(s) not in the index");
        }

        return failCount > 0 || missingAssets > 0 ? 1 : 0;
    }

    /// <summary>Resolves an .acb's companion .awb (via the cue sheet if one
    /// was loaded, otherwise a same-name sibling lookup), decodes every cue's
    /// waveform through the CRI worker, and writes each as a .wav.</summary>
    private static async Task ExtractAudioAsync(
        string bundle, SourceSet sources, string outputDir, CriWorkerClient cri, CueRegistry? cues, CancellationToken ct)
    {
        var cueSheet = cues?.GetCueSheet(bundle);

        string baseName;
        byte[] acbData;
        byte[]? awbData = null;

        if (cueSheet is not null)
        {
            baseName = cueSheet.BaseName;
            acbData = await sources.FindBundleAsync(cueSheet.Acb, ct);
            if (!string.IsNullOrEmpty(cueSheet.Awb))
            {
                awbData = await sources.FindBundleAsync(cueSheet.Awb, ct);
            }
        }
        else
        {
            baseName = CueSheetEntry.DeriveBaseName(bundle);
            acbData = await sources.FindBundleAsync(bundle, ct);
            try
            {
                awbData = await sources.FindBundleAsync(bundle.Replace(".acb", ".awb", StringComparison.Ordinal), ct);
            }
            catch (BlobNotFoundException)
            {
                // AWB is optional - the ACB may carry its waveforms inline.
            }
        }

        var tracks = await cri.DecodeAcbAsync(acbData, awbData, AudioConstants.AudioKey, ct);
        var dir = Path.Combine(outputDir, "audio", baseName.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(dir);

        foreach (var track in tracks)
        {
            var path = Path.Combine(dir, track.Name + ".wav");
            await File.WriteAllBytesAsync(path, track.Wav, ct);
            Console.WriteLine($"Extracted {path}");
        }
    }

    /// <summary>Demuxes a USM's video/audio streams through the CRI worker,
    /// writes them to a scratch temp dir, then muxes them into an MP4 (and,
    /// with --hls, an HLS variant playlist alongside it) via ffmpeg.</summary>
    private static async Task ExtractUsmAsync(
        string bundle, SourceSet sources, string outputDir, CriWorkerClient cri,
        IReadOnlyList<IVideoEncoder> videoEncoders, CancellationToken ct)
    {
        var baseName = CueSheetEntry.DeriveBaseName(bundle);
        var data = await sources.FindBundleAsync(bundle, ct);
        var demuxed = await cri.DemuxUsmAsync(data, AudioConstants.AudioKey, ct);

        var tempDir = Directory.CreateTempSubdirectory("nuggetdl-usm-");
        try
        {
            var videoTracks = new List<VideoTrack>();
            var audioTracks = new List<VideoTrack>();

            foreach (var track in demuxed)
            {
                // No extension needed - ffmpeg sniffs the elementary
                // stream/WAV content directly, matching the Python side's
                // own unextended tempfile names.
                var path = Path.Combine(tempDir.FullName, track.Name.TrimStart('@'));
                await File.WriteAllBytesAsync(path, track.Data, ct);

                switch (track.Kind)
                {
                    case "audio":
                        audioTracks.Add(new VideoTrack(track.Name, path, track.Language));
                        break;
                    case "video":
                        videoTracks.Add(new VideoTrack(track.Name, path));
                        break;
                }
            }

            if (videoTracks.Count == 0)
            {
                Console.Error.WriteLine($"{bundle}: no video track in demuxed output, nothing to encode");
                return;
            }

            var baseOutputPath = Path.Combine(outputDir, "video", baseName.Replace('/', Path.DirectorySeparatorChar));

            foreach (var encoder in videoEncoders)
            {
                await encoder.EncodeAsync(baseOutputPath, videoTracks, audioTracks, ct);
            }

            Console.WriteLine($"Extracted {baseOutputPath}.mp4");
        }
        finally
        {
            tempDir.Delete(recursive: true);
        }
    }

    private static async Task RunScanNamesAsync(
        SourceSetOptions options, string outputPath, int parallelism, CancellationToken ct)
    {
        var bundleIndexReader = new UnityBundleIndexReader();
        var resolved = await SourceSetBuilder.BuildAsync(options, bundleIndexReader, ct);

        var blobs = await resolved.Sources.ListAllBlobsAsync(ct);
        var bundleBlobs = blobs.Where(b => b.EndsWith(".uab", StringComparison.Ordinal)).ToList();

        var names = new System.Collections.Concurrent.ConcurrentDictionary<string, byte>(StringComparer.Ordinal);
        foreach (var known in BundleNameCatalog.Shared.Names)
        {
            names.TryAdd(known, 0);
        }

        foreach (var bundle in await resolved.Sources.ListAllBundlesAsync(ct))
        {
            if (!BlobNames.IsBlobName(bundle) && blobs.Contains(BlobNames.ForBundle(bundle)))
            {
                names.TryAdd(bundle, 0);
            }
        }

        var read = 0;
        var failed = 0;
        var parallelOptions = new ParallelOptions { MaxDegreeOfParallelism = parallelism, CancellationToken = ct };

        await Parallel.ForEachAsync(bundleBlobs, parallelOptions, async (blob, token) =>
        {
            try
            {
                var bytes = await resolved.Sources.FindBlobAsync(blob, token);
                var description = bundleIndexReader.ReadBundleSelfDescription(bytes);
                if (description is not null)
                {
                    foreach (var candidate in description.Dependencies.Prepend(description.Name))
                    {
                        if (blobs.Contains(BlobNames.ForBundle(candidate)))
                        {
                            names.TryAdd(candidate, 0);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Interlocked.Increment(ref failed);
                Console.Error.WriteLine($"Failed to read {blob}: {e.Message}");
            }

            var done = Interlocked.Increment(ref read);
            if (done % 5000 == 0)
            {
                Console.Error.WriteLine($"Read {done}/{bundleBlobs.Count} bundles, {names.Count} names so far");
            }
        });

        BundleNameCatalog.Save(outputPath, names.Keys);
        var catalog = new BundleNameCatalog(names.Keys);
        var named = bundleBlobs.Count(b => catalog.NameForBlob(b) is not null);

        Console.WriteLine($"Named {named}/{bundleBlobs.Count} bundles ({failed} unreadable), {names.Count} names written to {outputPath}");
    }

    private static async Task<int> RunScanAssetsAsync(
        SourceSetOptions options, string outputPath, string[] patterns, int parallelism, CancellationToken ct)
    {
        var bundleIndexReader = new UnityBundleIndexReader();
        var resolved = await SourceSetBuilder.BuildAsync(options, bundleIndexReader, ct);

        var abBundles = (await resolved.Sources.ListAllBundlesAsync(ct))
            .Where(b => b.EndsWith(".ab", StringComparison.OrdinalIgnoreCase));
        var bundles = (patterns.Length > 0 ? FilterBundles(abBundles, patterns) : abBundles.ToList())
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (bundles.Count == 0)
        {
            Console.Error.WriteLine("No bundles match");
            return 1;
        }

        var entries = new System.Collections.Concurrent.ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        var read = 0;
        var failed = 0;
        var parallelOptions = new ParallelOptions { MaxDegreeOfParallelism = parallelism, CancellationToken = ct };

        await Parallel.ForEachAsync(bundles, parallelOptions, async (bundle, token) =>
        {
            try
            {
                var bytes = await resolved.Sources.FindBundleAsync(bundle, token);
                foreach (var path in bundleIndexReader.ReadContainerPaths(bytes))
                {
                    entries.TryAdd(AssetCatalog.Normalize(path), bundle);
                }
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                Interlocked.Increment(ref failed);
                Console.Error.WriteLine($"Failed to read {bundle}: {e.Message}");
            }

            var done = Interlocked.Increment(ref read);
            if (done % 1000 == 0)
            {
                Console.Error.WriteLine($"Read {done}/{bundles.Count} bundles, {entries.Count} assets so far");
            }
        });

        AssetCatalog.Save(outputPath, entries);
        Console.WriteLine($"Indexed {entries.Count} assets from {bundles.Count - failed}/{bundles.Count} bundles ({failed} unreadable), written to {outputPath}");
        return failed > 0 ? 1 : 0;
    }

    private static async Task RunListAsync(string[] patterns, SourceSetOptions options, CancellationToken ct)
    {
        var bundleIndexReader = new UnityBundleIndexReader();
        var resolved = await SourceSetBuilder.BuildAsync(options, bundleIndexReader, ct);

        var bundles = await resolved.Sources.ListAllBundlesAsync(ct);

        var useColor = patterns.Length > 0
            && !Console.IsOutputRedirected
            && Environment.GetEnvironmentVariable("NO_COLOR") is null;

        foreach (var bundle in FilterBundles(bundles, patterns))
        {
            Console.WriteLine(useColor ? Highlight(bundle, patterns) : bundle);
        }
    }

    /// <summary>Sorts bundles; with patterns, keeps those matching every one
    /// as a case-insensitive substring (AND-combined).</summary>
    private static List<string> FilterBundles(IEnumerable<string> bundles, string[] patterns)
    {
        var ordered = bundles.OrderBy(b => b, StringComparer.Ordinal).ToList();
        if (patterns.Length == 0)
        {
            return ordered;
        }

        var needles = patterns.Select(p => p.ToLowerInvariant()).ToArray();
        return ordered
            .Where(b => needles.All(n => b.Contains(n, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }

    private const string HighlightStart = "\u001b[01;31m";
    private const string HighlightReset = "\u001b[0m";

    /// <summary>Wraps every case-insensitive match of any pattern in ANSI
    /// color, grep-style, merging overlaps.</summary>
    private static string Highlight(string text, string[] patterns)
    {
        var lowered = text.ToLowerInvariant();
        var spans = new List<(int Start, int End)>();

        foreach (var pattern in patterns)
        {
            var needle = pattern.ToLowerInvariant();
            if (needle.Length == 0)
            {
                continue;
            }

            var start = lowered.IndexOf(needle, StringComparison.Ordinal);
            while (start >= 0)
            {
                spans.Add((start, start + needle.Length));
                start = lowered.IndexOf(needle, start + needle.Length, StringComparison.Ordinal);
            }
        }

        if (spans.Count == 0)
        {
            return text;
        }

        spans.Sort();
        var merged = new List<(int Start, int End)> { spans[0] };
        foreach (var (s, e) in spans.Skip(1))
        {
            var last = merged[^1];
            if (s <= last.End)
            {
                merged[^1] = (last.Start, Math.Max(last.End, e));
            }
            else
            {
                merged.Add((s, e));
            }
        }

        var result = new System.Text.StringBuilder();
        var prev = 0;
        foreach (var (s, e) in merged)
        {
            result.Append(text.AsSpan(prev, s - prev));
            result.Append(HighlightStart).Append(text.AsSpan(s, e - s)).Append(HighlightReset);
            prev = e;
        }

        result.Append(text.AsSpan(prev));
        return result.ToString();
    }
}
