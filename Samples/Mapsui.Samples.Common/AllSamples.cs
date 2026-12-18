using System.Collections.Generic;
using System.Linq;

namespace Mapsui.Samples.Common;

public static class AllSamples
{
    private static readonly List<ISampleBase> _registeredSamples = new();

    public static void Register(ISampleBase sample)
    {
        _registeredSamples.Add(sample);
    }

    /// <summary>
    /// All registered samples, including the hidden ones. This is what tests use, so hiding a sample
    /// from users never removes it from a test.
    /// </summary>
    public static IEnumerable<ISampleBase> GetSamples()
    {
        return _registeredSamples.OrderBy(f => f.Name);
    }

    /// <summary>
    /// The samples a sample app lists: those without a <see cref="ISampleBase.HiddenReason"/>.
    /// </summary>
    public static IEnumerable<ISampleBase> GetVisibleSamples()
    {
        if (SampleConfiguration.ShowHiddenSamples)
            return GetSamples();
        return GetSamples().Where(s => s.HiddenReason is null);
    }
}
