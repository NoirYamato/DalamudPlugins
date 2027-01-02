using FFXIVClientStructs.FFXIV.Client.LayoutEngine;

namespace AnoMech.Core.Native.Implementations.Interop;

// Switching a SharedGroup of the loaded level on and off, as the client does with its layers.
internal static unsafe class LevelObjects
{
    public static bool? IsShown(uint layoutId)
    {
        var instance = Find(layoutId);
        return instance == null ? null : instance->IsActive;
    }

    public static void Hide(uint layoutId)
    {
        var instance = Find(layoutId);
        if (instance != null) instance->SetActive(false);
    }

    private static ILayoutInstance* Find(uint layoutId)
    {
        var world = LayoutWorld.Instance();
        return world == null || world->ActiveLayout == null ? null : world->GetLayoutInstance(InstanceType.SharedGroup, layoutId);
    }
}
