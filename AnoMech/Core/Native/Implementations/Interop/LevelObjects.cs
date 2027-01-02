using System.Collections.Generic;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine.Group;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine.Layer;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine.Node;

namespace AnoMech.Core.Native.Implementations.Interop;

// Switching a SharedGroup of the loaded level off. SetActive reaches the group's children, but an effect that the client
// streams back in comes up again by its own play flag, and its group still reads as off. So whether a group shows is asked of
// its effects too, and hiding it takes the flag from them. Until the group's file is loaded it has no children and a
// SetActive is lost, so it counts as not there.
internal static unsafe class LevelObjects
{
    private const int MostNested = 4;
    private const byte PlaysByItself = 1;

    public static bool? IsShown(uint layoutId)
    {
        var group = Find(layoutId);
        if (group == null || ((SharedGroupLayoutInstance*)group)->Instances.Instances.Count == 0) return null;
        if (group->IsActive) return true;
        foreach (VfxLayoutInstance* effect in EffectsOf(group))
            if (effect->IsActive) return true;
        return false;
    }

    public static void Hide(uint layoutId)
    {
        var group = Find(layoutId);
        if (group == null) return;
        group->SetActive(false);
        foreach (VfxLayoutInstance* effect in EffectsOf(group))
        {
            effect->Flags &= unchecked((byte)~PlaysByItself);
            effect->SetActive(false);
        }
    }

    private static ILayoutInstance* Find(uint layoutId)
    {
        var world = LayoutWorld.Instance();
        return world == null || world->ActiveLayout == null ? null : world->GetLayoutInstance(InstanceType.SharedGroup, layoutId);
    }

    private static List<nint> EffectsOf(ILayoutInstance* group)
    {
        var effects = new List<nint>();
        Collect(group, MostNested, effects);
        return effects;
    }

    private static void Collect(ILayoutInstance* group, int depth, List<nint> into)
    {
        var children = ((SharedGroupLayoutInstance*)group)->Instances.Instances;
        for (var i = 0; i < children.Count; i++)
        {
            var node = (ChildNodeInstance*)children[i].Value;
            var child = node == null ? null : node->Instance;
            if (child == null) continue;
            if (child->Id.Type == InstanceType.Vfx) into.Add((nint)child);
            else if (child->Id.Type == InstanceType.SharedGroup && depth > 1) Collect(child, depth - 1, into);
        }
    }
}
