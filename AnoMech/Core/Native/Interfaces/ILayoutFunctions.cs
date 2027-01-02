namespace AnoMech.Core.Native.Interfaces;

// The zone's LGB layout instances.
public interface ILayoutFunctions
{
    string DescribeActiveLayers();
    string DescribeLiveEffects();

    // Whether a level object (a SharedGroup, by its layout id) is switched on; null while the client doesn't have it.
    bool? IsShown(uint layoutId);

    // Switches one off, until the client loads the level again.
    void Hide(uint layoutId);
}
