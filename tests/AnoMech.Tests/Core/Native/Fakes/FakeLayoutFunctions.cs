using AnoMech.Core.Native.Interfaces;

namespace AnoMech.Tests;

internal sealed class FakeLayoutFunctions : ILayoutFunctions
{
    public string DescribeActiveLayers() => "fake";
    public string DescribeLiveEffects() => "fake";

    // The level objects the client has up, and whether each shows.
    public Dictionary<uint, bool> Objects { get; } = [];

    public bool? IsShown(uint layoutId) => Objects.TryGetValue(layoutId, out var shown) ? shown : null;
    public void Hide(uint layoutId) => Objects[layoutId] = false;
}
