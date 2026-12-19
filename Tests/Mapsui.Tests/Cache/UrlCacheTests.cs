using System;
using System.IO;
using Mapsui.Extensions.Cache;
using NUnit.Framework;

namespace Mapsui.Tests.Cache;

[TestFixture]
public class UrlCacheTests
{
    private string _folder = string.Empty;

    [SetUp]
    public void SetUp()
    {
        // Each test gets its own cache file, so tests cannot see each other's entries.
        _folder = Path.Combine(Path.GetTempPath(), $"mapsui-url-cache-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_folder);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, true);
    }

    [Test]
    public void PostDataCacheKeyWorks()
    {
        var cache = new SqlitePersistentCache("testCache", folder: _folder);
        cache.Add("https://test.com", new byte[] { 1, 2, 3 }, new byte[] { 1, 1, 1 });

        var found = cache.Find("https://test.com", new byte[] { 1, 2, 3 });
        Assert.That(found != null);
        Assert.That(found!.Length == 3);
        Assert.That(found[0] == 1);
        Assert.That(found[1] == 1);
        Assert.That(found[2] == 1);

        var notfound = cache.Find("https://test.com", null);
        Assert.That(notfound == null);
    }

    [Test]
    public void CacheKeyWorks()
    {
        var cache = new SqlitePersistentCache("testCache", folder: _folder);
        cache.Add("https://test.com", null, new byte[] { 1, 1, 1 });

        var found = cache.Find("https://test.com", null);
        Assert.That(found != null);
        Assert.That(found!.Length == 3);
        Assert.That(found[0] == 1);
        Assert.That(found[1] == 1);
        Assert.That(found[2] == 1);

        var notfound = cache.Find("https://test.com", new byte[] { 1, 2, 3 });
        Assert.That(notfound == null);
    }
}
