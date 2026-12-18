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
using Mapsui.Samples.Common.Maps.WFS;
using Mapsui.Samples.Common.Maps.Widgets;
using Mapsui.Samples.Common.Maps.WMS;
using Mapsui.Styles;
using Mapsui.Utilities;
using Mapsui.Widgets;
using Mapsui.Widgets.InfoWidgets;
using NUnit.Framework;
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

    public MapRegressionTests()
    {
        CacheHelper.InitCaches();
    }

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
        new Wfs2_0Sample(), // Its server (vogis.cnv.at) is down and GetFeature is not in the sqlite cache, so the test hangs.
        new WfsPointsSample(), // Its server (vogis.cnv.at) is down and GetFeature is not in the sqlite cache, so the test hangs.
        new RasterizingTileLayerWithDynamicPointsSample(), // Changes because it is dynamic.
        new ArcGISImageServiceSample(), // Changes and we did not cache the reponse in the sqlite yet.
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

    [Test]
    [Retry(5)]
    [TestCaseSource(nameof(RegressionSamples))]
    public async Task TestSampleAsync(ISampleBase sample)
    {
        var original = Logger.LogDelegate;
        try
        {
            SQLitePCL.Batteries.Init();
            Logger.LogDelegate = SampleHelper.ConsoleLog;
            // At the moment of writing this comment we do not have logging in the map. To compare
            // images we disable it for now. Perhaps we want logging to be part of the test image in some cases.
            LoggingWidget.ShowLoggingInMap = ActiveMode.No; // We do not want logging in the mag
            SampleHelper.ConsoleLog(LogLevel.Debug, $"Start MapRegressionTest {sample.GetType().Name}", null);
            await TestSampleAsync(sample, true).ConfigureAwait(false);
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
