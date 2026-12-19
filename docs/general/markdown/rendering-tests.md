---
title: Rendering Tests
description: How Mapsui's pixel-comparison rendering regression tests work, how to run them, and how to update reference images after intentional rendering changes.
---

# Rendering Tests

Mapsui has rendering tests where images are generated and compared to reference images that are stored as files in the repository. They are regression tests but executed by our unit test framework. The images are compared pixel by pixel. If there are too many differences the test will fail. 

### Fix the code or update the image?
If a test fails the developer needs to decide whether to:

- Accept the changes because the generated image is as intended.
- Change the code because the generated image is not as intended.

To make this decision the developer needs to visually inspect the generated images. This can be done in two ways.

#### Inspect the sample in the app
Every rendering test that can fail corresponds to a sample. You can view any sample by running one of the sample apps (we have one for each platform). Even if you have not seen the reference image you can often spot a mistake by looking at the sample, it can be an obvious bug.  

You need to know the name and the category of the sample. For this you need to look at the error of the failed test. Which could be:

```text
Failed TestSampleAsync(Mapsui.Samples.Common.Maps.Tests.LineSample) [4 s]
```
In this case the sample is in the file `LineSample.cs`. If you open that file you will see it is named `Line` and in category `Tests`.

#### Compare the generated images

The generated images are written to:

    {Mapsui.slnx folder}\Tests\Mapsui.Rendering.Skia.Tests\bin\Debug\net9.0\Resources\Images\GeneratedRegression

You will need to compare those to the original ones that have been copied to this folder as part of the build:

    {Mapsui.slnx folder}\Tests\Mapsui.Rendering.Skia.Tests\bin\Debug\net9.0\Resources\Images\OriginalRegression

Such a folder would look like this:

![image](https://user-images.githubusercontent.com/963462/139462183-cf8126ba-8dc5-4c17-b107-11752196dd19.png)



### Update the image
If after code changes there are expected changes in the generated files they should be committed to git so they need to be copied to:

    {Mapsui.slnx folder}\Tests\Mapsui.Rendering.Skia.Tests\Resources\Images\OriginalRegression
    
Use this command:
```powershell
PS> .\Scripts\CopyGeneratedImagesOverOriginalImages.ps1
```
It copies only the images whose test failed or had no reference image in the last run. The tests put those in `bin\Debug\net9.0\Resources\Images\ChangedRegression`.

Keep reference-image updates rare, because every version of a binary file stays in the Git history and makes every clone bigger:

- Never replace the reference image of a passing test, even if the new image differs slightly. The tolerance of the comparison is there for exactly that.
- Update only for an intended change. A failure caused by something else is fixed in the code or the test.
- Update once at the end of a pull request, and name the changed images and the reason in the pull request description.
- Make samples deterministic before giving them a reference image: no live data (use the test cache), no clocks or randomness without a fixed seed, and embedded fonts where text matters.

The tests cannot reach outside servers. Every HTTP request goes through the app client of [`HttpClientSettings.HttpClient`](http-client.md), which the test project fills with a record/replay handler. It answers from plain-file recordings in `Tests\Mapsui.Rendering.Skia.Tests\Resources\HttpRecordings`: one index per sample, and response files named by the hash of their content. A request without a recording fails the test and names the URL. To record a sample again, set the environment variable `MAPSUI_TEST_NETWORK` to `record` and run its test; the index and response files are written straight to the source folder. `live` sends every request to the real server without recording.

## A logged error fails the test

Mapsui logs a failed fetch and carries on, so a sample that could not get its data still renders, only with less on the map. The test therefore also fails when the sample logs anything at `LogLevel.Error`, and prints the messages. Fix the cause. An error that a sample logs on purpose goes in `_expectedErrors` in `MapRegressionTests.cs`, with the reason.
