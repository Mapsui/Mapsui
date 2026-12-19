// Copyright (c) The Mapsui authors.
// The Mapsui authors licensed this file under the MIT license.
// See the LICENSE file in the project root for full license information.

using Mapsui.Logging;
using Mapsui.Rendering.Skia.Tests.Helpers;
using Mapsui.Rendering.Skia.Tests.Utilities;
using Mapsui.Samples.Common;
using Mapsui.Samples.Common.Maps.DataFormats;
using Mapsui.Samples.Common.Maps.FeatureAnimations;
using Mapsui.Samples.Common.Maps.Geometries;
using Mapsui.Samples.Common.Maps.MapInfo;
using Mapsui.Samples.Common.Maps.Performance;
using Mapsui.Samples.Common.Maps.Special;
using Mapsui.Samples.Common.Maps.Styles;
using Mapsui.Samples.Common.Maps.Tests;
using Mapsui.Samples.Common.Maps.Tiles;
using Mapsui.Samples.Common.Maps.WFS;
using Mapsui.Samples.Common.Maps.Widgets;
using Mapsui.Samples.Common.Maps.WMS;
using Mapsui.Styles;
using Mapsui.Utilities;
using Mapsui.Widgets;
using Mapsui.Widgets.InfoWidgets;
using NUnit.Framework;
using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Mapsui.Rendering.Skia.Tests;

[TestFixture, Apartment(ApartmentState.STA)]
public class MapRegressionTests
{
    static MapRegressionTests()
    {
        Samples.Common.Samples.Register();
    }

    private static ISampleBase[]? _excludedSamples;
    private static ISampleBase[]? _regressionSamples;

    public static object[] RegressionSamples => _regressionSamples ??=
    [
        .. AllSamples.GetSamples().Where(f => ExcludedSamples
            .All(e => e.GetType() != f.GetType())).OrderBy(f => f.GetType().FullName),
    ];

    // Samples excluded in every rendering mode (animations, network-dependent, unreliable).
    public static ISampleBase[] AlwaysExcludedSamples =>
    [
        new AnimatedPointsSample(), // We have no reliable way yet to compare animations.
        new MutatingTriangleSample(), // We have no reliable way yet to compare animations.
        new ManyMutatingLayersSample(), // We have no reliable way yet to compare animations.
        new ArcGISDynamicServiceSample(), // Excluded cause it was not reliable and had no priority to fix.
        new CustomSvgColorSample(), // Is currently not functioning and should be fixed with a redesign.
        new ImageCalloutSample(), // Is currently not functioning and should be fixed with a rewrite of the sample.
        new WmsBasilicataSample(), // Times out,
        new RasterizingTileLayerWithThousandsOfPolygonsSample(), // Crashes on the build server. Perhaps a memory limitation.
        new WfsGeometryFilterSample(), // Crashes on the build server.
        new Wfs2_0Sample(), // Its server (vogis.cnv.at) is down and GetFeature is not recorded.
        new WfsPointsSample(), // Its server (vogis.cnv.at) is down and GetFeature is not recorded.
        new RasterizingTileLayerWithDynamicPointsSample(), // Changes because it is dynamic.
        new ArcGISImageServiceSample(), // Changes, and its responses are not recorded yet.
        new VecTilesSample(), // VecTiles.NET does its own HTTP, which the tests cannot record or replay.
    ];

    // Samples that require the experimental renderer (FontSource, RTK bidi/emoji).
    // Excluded when running with the standard renderer; included when running with the experimental renderer.
    public static ISampleBase[] ExperimentalOnlySamples =>
    [
        new CalloutWrapAroundSample(), // FontSource (custom font) renders Chinese text; the standard renderer doesn't support it.
        new CustomFontWidgetSample(), // Uses FontSource for Arabic and Chinese fonts; the standard renderer doesn't support FontSource.
        new RightToLeftSample(), // Uses FontSource for Arabic font; the standard renderer doesn't support FontSource.
        new EmojiSample(), // Emoji rendering requires RTK bidi/font-fallback in the experimental renderer.
    ];

    public static object[] ExcludedSamples =>
        _excludedSamples ??=
        [
            .. AlwaysExcludedSamples,
            // In standard-renderer mode, also exclude samples that only work with the experimental renderer.
            .. (TestConfiguration.IsExperimentalRenderer ? [] : ExperimentalOnlySamples),
        ];

    // Well under the 60 second hang timeout of the CI test run (--blame-hang-timeout:60s). A sample that
    // takes longer then fails on its own, with its name, instead of killing the whole run.
    private static readonly TimeSpan _timeLimit = TimeSpan.FromSeconds(30);

    // Requests that the real server cannot answer either, so there is nothing to record. Blocking them changes
    // nothing about the image. Keep this list short and give each its reason.
    private static readonly string[] _unavailableRequests =
    [
        // Michelin's level 0 tile has returned a server error since at least 2021 (see WmtsMichelinSample).
        "https://map1.viamichelin.com/map/mapdirect?map=viamichelin&z=0&x=0&y=0&",
    ];

    // Errors that a sample is known to log and that say nothing about the image. Keep this list short and give
    // each its reason.
    private static readonly string[] _expectedErrors =
    [
        // LoggingWidgetSample logs one message of every level to show them in its widget.
        "Error test",
    ];

    [Test]
    [Retry(5)]
    [TestCaseSource(nameof(RegressionSamples))]
    public async Task TestSampleAsync(ISampleBase sample)
    {
        var original = Logger.LogDelegate;
        var loggedErrors = new ConcurrentQueue<string>();
        try
        {
            Logger.LogDelegate = (level, message, exception) =>
            {
                SampleHelper.ConsoleLog(level, message, exception);
                if (level == LogLevel.Error)
                    loggedErrors.Enqueue(exception is null ? message : $"{message} ({exception.GetType().Name}: {exception.Message})");
            };
            // At the moment of writing this comment we do not have logging in the map. To compare
            // images we disable it for now. Perhaps we want logging to be part of the test image in some cases.
            LoggingWidget.ShowLoggingInMap = ActiveMode.No; // We do not want logging in the mag
            SampleHelper.ConsoleLog(LogLevel.Debug, $"Start MapRegressionTest {sample.GetType().Name}", null);
            var test = TestSampleAsync(sample, true);
            if (await Task.WhenAny(test, Task.Delay(_timeLimit)).ConfigureAwait(false) != test)
                // An exception, not an assertion: NUnit retries failures but not errors, and a retry would
                // only take the run past the hang timeout after all.
                throw new TimeoutException($"Sample '{sample.Name}' did not finish within {_timeLimit.TotalSeconds} seconds.");
            await test.ConfigureAwait(false);

            // Mapsui logs a failed fetch and carries on, so a sample that could not get its data still renders,
            // only with less on the map. Without this check such a sample passes as soon as its reference image
            // was made in the same broken state.
            var errors = loggedErrors.Where(e => !_expectedErrors.Any(p => e.Contains(p, StringComparison.Ordinal))).ToList();
            if (errors.Count > 0)
                Assert.Fail($"Sample '{sample.Name}' logged {errors.Count} error(s) while it was rendered. A sample in a " +
                    $"regression test must run without errors. Fix the cause, or exclude the sample with the reason. " +
                    $"Logged errors:\n{string.Join("\n", errors.Distinct().Take(10))}");
        }
        finally
        {
            SampleHelper.ConsoleLog(LogLevel.Debug, $"End MapRegressionTest {sample.GetType().Name}", null);
            Logger.LogDelegate = original;
        }
    }

    public static async Task TestSampleAsync(ISampleBase sample, bool compareImages)
    {
        try
        {
            // Arrange
            var fileName = sample.GetType().Name + ".Regression.png";
            _ = NetworkGuard.TakeBlockedRequests(); // Forget requests that earlier tests left running.
            HttpRecorder.Begin(sample.GetType().Name);
            using var mapControl = await SampleHelper.InitMapAsync(sample).ConfigureAwait(false);
            var map = mapControl.Map;
            await SampleHelper.DisplayMapAsync(mapControl).ConfigureAwait(false);
            Performance.DefaultIsActive = ActiveMode.No; // Never show performance in rendering tests so that Release and Debug runs generate the same image.
            Mapsui.Rendering.Skia.MapRenderer.RegisterWidgetRenderer(typeof(CustomWidget), new CustomWidgetSkiaRenderer());

            if (map != null)
            {
                // Act

                _ = await map.RenderService.ImageSourceCache.FetchAllImageDataAsync(Image.SourceToSourceId);
                await map.RenderService.FontSourceCache.FetchAllFontDataAsync();

                using var bitmap = mapControl.Renderer.RenderToBitmapStream(map.Navigator.Viewport, map.Layers,
                    map.RenderService, map.BackColor, 2, map.GetWidgetsOfMapAndLayers());

                // aside
                if (bitmap is { Length: > 0 })
                {
                    File.WriteToGeneratedRegressionFolder(fileName, bitmap);
                }
                else
                {
                    Assert.Fail("Should generate Image");
                }

                // Assert
                if (compareImages)
                {
                    var blockedRequests = HttpRecorder.TakeMisses().Concat(NetworkGuard.TakeBlockedRequests())
                        .Where(u => !_unavailableRequests.Any(p => u.Contains(p, StringComparison.Ordinal)))
                        .ToList();
                    if (blockedRequests.Count > 0)
                        Assert.Fail($"Sample '{sample.Name}' requested data that is not recorded. Tests may not " +
                            $"reach outside servers. Record the responses with {HttpRecorder.EnvironmentVariable}=record, or exclude the sample with the reason. " +
                            $"Blocked requests:\n{NetworkGuard.FormatBlockedRequests(blockedRequests)}");

                    using var originalStream = File.ReadFromOriginalRegressionFolder(fileName);
                    if (originalStream == null)
                    {
                        File.WriteToChangedRegressionFolder(fileName, bitmap);
                        Assert.Inconclusive($"No Regression Test Data for {sample.Name}");
                    }
                    else
                    {
                        var generatedPath = File.GetGeneratedRegressionPath(fileName);
                        var originalPath = File.GetOriginalRegressionPath(fileName);
                        var isEqual = BitmapComparer.Compare(originalStream, bitmap, 1, 0.995);
                        // A passing test also clears the image of an earlier failed run or retry.
                        if (isEqual)
                            File.DeleteFromChangedRegressionFolder(fileName);
                        else
                            File.WriteToChangedRegressionFolder(fileName, bitmap);
                        Assert.That(isEqual, Is.True,
                            $"Fail in sample '{sample.Name}' in category '{sample.Category}'. Image compare failed. The generated image is not equal to the reference image.\n" +
                            $"Generated: file:///{generatedPath.Replace('\\', '/')}\n" +
                            $"Reference: file:///{originalPath.Replace('\\', '/')}");
                    }
                }
                else
                {
                    // Don't compare images here because to unreliable
                    Assert.That(true, Is.True);
                }
            }
        }
        finally
        {
            HttpRecorder.End();
            // At this point we would like to dispose the samples but the instance is created
            // once and reused for all retries. Instead we should create an instance per test run.
        }
    }

    [Test]
    [Explicit]
    [TestCaseSource(nameof(ExcludedSamples))]
    public async Task ExcludedTestSampleAsync(ISampleBase sample)
    {
        await TestSampleAsync(sample, false);
    }
}
