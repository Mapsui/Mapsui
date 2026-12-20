using Mapsui.Animations;
using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;

namespace Mapsui.Tests.Animations;

[TestFixture]
public class AnimationTests
{
    [Test]
    public void UpdateAnimationsHandlesAnEntryRemovedWhileCopying()
    {
        // Arrange
        // Another thread removes an entry after Count was read but before CopyTo runs, as the MapView's
        // MyLocationLayer can do from a location update (issue #3258).
        var ticks = 0;
        var entry = new AnimationEntry<object>(0, 1, 0, 1,
            tick: (t, e, v) => { ticks++; return new AnimationResult<object>(t, true); },
            final: (t, e) => new AnimationResult<object>(t, false));
        Animation.Start(entry, duration: 10000);
        var entries = new EntryRemovedDuringCopy<AnimationEntry<object>>(entry);

        // Act
        var result = Animation.UpdateAnimations(new object(), entries);

        // Assert
        Assert.That(result.IsRunning, Is.True);
        Assert.That(ticks, Is.EqualTo(1));
    }

    /// <summary>
    /// Reports one more item in <see cref="Count"/> than it copies in <see cref="CopyTo"/>.
    /// </summary>
    private sealed class EntryRemovedDuringCopy<T>(T item) : ICollection<T>
    {
        public int Count => 2;
        public bool IsReadOnly => true;
        public void CopyTo(T[] array, int arrayIndex) => array[arrayIndex] = item;
        public IEnumerator<T> GetEnumerator() { yield return item; }
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        public void Add(T i) => throw new System.NotSupportedException();
        public void Clear() => throw new System.NotSupportedException();
        public bool Contains(T i) => EqualityComparer<T>.Default.Equals(i, item);
        public bool Remove(T i) => throw new System.NotSupportedException();
    }
}
