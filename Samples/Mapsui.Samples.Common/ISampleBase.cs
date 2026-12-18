namespace Mapsui.Samples.Common;

public interface ISampleBase
{
    string Name { get; }
    string Category { get; }

    /// <summary>
    /// Null when the sample is shown in the sample apps. Otherwise the reason it is hidden from users.
    /// The reason may depend on where the app runs, for example <c>OperatingSystem.IsBrowser()</c>.
    /// A hidden sample is still returned by <see cref="AllSamples.GetSamples"/>, so tests keep running it.
    /// </summary>
    string? HiddenReason => null;
}
