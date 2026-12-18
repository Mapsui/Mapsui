using Mapsui.Layers;
using Mapsui.Rendering;
using NUnit.Framework;
using SkiaSharp;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Mapsui.UI.Maui.Tests;

/// <summary>
/// Tests how the RenderController requests frames. <see cref="FakePlatform"/> plays the part of the UI framework: it
/// receives the invalidate calls and paints on its own thread, so the test itself does not depend on the thread pool.
/// </summary>
[TestFixture]
[NonParallelizable] // One of the tests fills the thread pool of the whole process.
public class RenderLoopTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(10);
    private static Thread? _loopThread; // The thread that made the last invalidate call of a FakeControl.
    private static readonly TimeSpan _quietPeriod = TimeSpan.FromMilliseconds(300);

    [Test]
    public void FramesKeepComingWhenTheThreadPoolIsFull()
    {
        // Arrange
        using var platform = new FakePlatform();
        Assert.That(platform.WaitForFrames(1, _timeout), Is.True, "The first frame did not come");
        using var workCanFinish = new ManualResetEventSlim();
        const int workItemCount = 2000; // The pool adds only a few threads per second, so it stays full.
        using var workItems = new CountdownEvent(workItemCount);
        for (var i = 0; i < workItemCount; i++)
            ThreadPool.UnsafeQueueUserWorkItem(_ => { workCanFinish.Wait(); workItems.Signal(); }, null);

        try
        {
            Assert.That(SpinWait.SpinUntil(() => workItems.CurrentCount == workItemCount && ThreadPool.ThreadCount >= Environment.ProcessorCount, _timeout), Is.True);

            // Act
            platform.IsAnimating = true;
            platform.Controller.RefreshGraphics();
            var framesCame = platform.WaitForFrames(50, TimeSpan.FromSeconds(5));

            // Assert
            Assert.That(framesCame, Is.True, $"Only {platform.FrameCount} frames came while the thread pool was full");
        }
        finally
        {
            workCanFinish.Set();
            workItems.Wait(_timeout);
        }
    }

    [Test]
    public void OneRefreshRequestGivesOneFrame()
    {
        // Arrange
        using var platform = new FakePlatform();
        Assert.That(platform.WaitForFrames(1, _timeout), Is.True);
        Thread.Sleep(_quietPeriod);
        Assert.That(platform.FrameCount, Is.EqualTo(1), "A frame came without a request");

        // Act
        platform.Controller.RefreshGraphics();

        // Assert
        Assert.That(platform.WaitForFrames(2, _timeout), Is.True);
        Thread.Sleep(_quietPeriod);
        Assert.That(platform.FrameCount, Is.EqualTo(2));
    }

    [Test]
    public void ARequestFromAnotherThreadDuringTheUpdateGetsItsOwnFrame()
    {
        // Arrange
        using var platform = new FakePlatform();
        Assert.That(platform.WaitForFrames(1, _timeout), Is.True);
        Thread.Sleep(_quietPeriod);
        platform.OnNextUpdate = () =>
        {
            // Like a GPS thread that publishes a location just after the layer has taken its state for this frame.
            var gpsThread = new Thread(() => platform.Controller.RefreshGraphics());
            gpsThread.Start();
            gpsThread.Join();
        };

        // Act
        platform.Controller.RefreshGraphics();

        // Assert
        Assert.That(platform.WaitForFrames(3, _timeout), Is.True, "The request was lost");
    }

    [Test]
    public void ARequestFromTheUpdateItselfIsPartOfTheSameFrame()
    {
        // Arrange
        using var platform = new FakePlatform();
        Assert.That(platform.WaitForFrames(1, _timeout), Is.True);
        Thread.Sleep(_quietPeriod);
        platform.OnNextUpdate = platform.Controller.RefreshGraphics;

        // Act
        platform.PaintWithoutRequest();

        // Assert
        Assert.That(platform.WaitForFrames(2, _timeout), Is.True);
        Thread.Sleep(_quietPeriod);
        Assert.That(platform.FrameCount, Is.EqualTo(2));
    }

    [Test]
    public void ASkippedPaintDoesNotStallTheLoop()
    {
        // Arrange. Without a pixel density the view is not laid out yet and the paint is skipped.
        using var platform = new FakePlatform(pixelDensity: null);
        Assert.That(platform.WaitForFrames(1, _timeout), Is.True);

        // Act
        platform.Controller.RefreshGraphics();

        // Assert
        Assert.That(platform.WaitForFrames(2, _timeout), Is.True);
    }

    [Test]
    public void AControllerThatIsNeverDisposedIsCollected([Values] bool loopWaitsForRefresh)
    {
        // Arrange. The loop waits either for the draw to finish or for the next refresh request.
        using var invalidated = new ManualResetEventSlim();
        var owner = CreateOwnerWithoutDisposing(invalidated, loopWaitsForRefresh);

        // Act
        var isCollected = SpinWait.SpinUntil(() =>
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            Thread.Sleep(10);
            return !owner.IsAlive;
        }, _timeout);

        // Assert
        Assert.That(isCollected, Is.True, "The render loop keeps the control alive");
        Assert.That(SpinWait.SpinUntil(() => !_loopThread!.IsAlive, _timeout), Is.True, "The thread of the render loop did not end");
    }

    [Test]
    public void DisposeEndsTheThreadOfTheLoop([Values] bool loopWaitsForRefresh)
    {
        // Arrange
        using var invalidated = new ManualResetEventSlim();
        var control = new FakeControl(invalidated);
        Assert.That(invalidated.Wait(_timeout), Is.True);
        if (loopWaitsForRefresh)
        {
            control.FinishDraw();
            Thread.Sleep(100); // Let the loop get to the point where it waits for a refresh.
        }
        Assert.That(_loopThread!.IsThreadPoolThread, Is.False);

        // Act
#pragma warning disable IDISP017 // Dispose is what is being tested
        control.Dispose();
#pragma warning restore IDISP017

        // Assert
        Assert.That(_loopThread.Join(_timeout), Is.True);
    }

    [Test]
    public void TheLoopSurvivesAnExceptionInTheInvalidateCall()
    {
        // Arrange
        using var firstCall = new ManualResetEventSlim();
        using var secondCall = new ManualResetEventSlim();
        using var controller = new RenderController(() => null, () =>
        {
            if (firstCall.IsSet)
            {
                secondCall.Set();
                return;
            }
            firstCall.Set();
            throw new InvalidOperationException("Thrown by the test");
        });
        Assert.That(firstCall.Wait(_timeout), Is.True);

        // Act. The platform paints for a reason of its own, for instance a resize.
        controller.Render(new object(), null);
        controller.RefreshGraphics();

        // Assert
        Assert.That(secondCall.Wait(_timeout), Is.True);
    }

    [Test]
    public void TheLoopForTheBrowserGivesOneInvalidatePerRequest()
    {
        // Arrange
        var count = 0;
        var loop = new AsyncInvalidateLoop(() => Interlocked.Increment(ref count));
        Assert.That(SpinWait.SpinUntil(() => Volatile.Read(ref count) == 1, _timeout), Is.True);

        // Act
        loop.DrawDone();
        Thread.Sleep(_quietPeriod);
        var countWithoutRequest = Volatile.Read(ref count);
        loop.RequestFrame();

        // Assert
        Assert.That(countWithoutRequest, Is.EqualTo(1));
        Assert.That(SpinWait.SpinUntil(() => Volatile.Read(ref count) == 2, _timeout), Is.True);

        // Act
        loop.Stop();
        Thread.Sleep(_quietPeriod);

        // Assert
        Assert.That(Volatile.Read(ref count), Is.EqualTo(2), "Stop gave an extra invalidate");
    }

    [MethodImpl(MethodImplOptions.NoInlining)] // Otherwise a local variable could keep the owner alive in the test.
    private static WeakReference CreateOwnerWithoutDisposing(ManualResetEventSlim invalidated, bool finishDraw)
    {
#pragma warning disable IDISP001 // Not disposing it is the point of the test
        var owner = new FakeControl(invalidated);
#pragma warning restore IDISP001
        Assert.That(invalidated.Wait(_timeout), Is.True);
        if (finishDraw)
        {
            owner.FinishDraw();
            Thread.Sleep(100); // Let the loop get to the point where it waits for a refresh.
        }
        return new WeakReference(owner);
    }

    /// <summary>Like a MapControl: it owns the controller, and the controller calls back into it.</summary>
    private sealed class FakeControl : IDisposable
    {
        private readonly ManualResetEventSlim _invalidated;
        private readonly RenderController _controller;

        public FakeControl(ManualResetEventSlim invalidated)
        {
            _invalidated = invalidated;
            _controller = new RenderController(() => null, Invalidate);
        }

        private void Invalidate()
        {
            _loopThread = Thread.CurrentThread;
            _invalidated.Set();
        }

        public void FinishDraw() => _controller.Render(new object(), null);

        public void Dispose() => _controller.Dispose();
    }

    private sealed class UpdateHookLayer(Action onUpdate) : BaseLayer
    {
        public override IEnumerable<IFeature> GetFeatures(MRect box, double resolution) => [];

        public override bool UpdateAnimations()
        {
            onUpdate();
            return false;
        }
    }

    private sealed class FakePlatform : IDisposable
    {
        private readonly Map _map = new();
        private readonly BlockingCollection<bool> _paintRequests = [];
        private readonly Thread _uiThread;
        private readonly float? _pixelDensity;
        private int _frameCount;

        public FakePlatform(float? pixelDensity = 1)
        {
            _pixelDensity = pixelDensity;
            _map.Navigator.SetSize(10, 10);
            _map.Layers.Add(new UpdateHookLayer(() => Interlocked.Exchange(ref OnNextUpdate, null)?.Invoke()));
            Controller = new RenderController(() => _map, () => _paintRequests.Add(true));
            _uiThread = new Thread(Paint) { IsBackground = true };
            _uiThread.Start();
        }

        public RenderController Controller { get; }
        public volatile bool IsAnimating;
        public Action? OnNextUpdate; // Runs once, inside the update of the animations.
        public int FrameCount => Volatile.Read(ref _frameCount);

        public bool WaitForFrames(int count, TimeSpan timeout) => SpinWait.SpinUntil(() => FrameCount >= count, timeout);

        public void PaintWithoutRequest() => _paintRequests.Add(true);

        private void Paint()
        {
            using var surface = SKSurface.Create(new SKImageInfo(10, 10));
            foreach (var _ in _paintRequests.GetConsumingEnumerable())
            {
                Controller.Render(surface.Canvas, _pixelDensity);
                Interlocked.Increment(ref _frameCount);
                if (IsAnimating)
                    Controller.RefreshGraphics();
            }
        }

        public void Dispose()
        {
            IsAnimating = false;
            Controller.Dispose();
            Thread.Sleep(50); // Let an invalidate that is already on its way arrive.
            _paintRequests.CompleteAdding();
            _uiThread.Join(_timeout);
            _paintRequests.Dispose();
            _map.Dispose();
        }
    }
}
