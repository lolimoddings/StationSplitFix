using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;

namespace Shared.Patches;

// ShouldBeStatic decides whether a static grid stays static after a split or a paste. Above 1024 blocks it
// skips the per block voxel check and keeps the grid static as soon as its bounding box contains voxels.
[HarmonyPatch(typeof(MyCubeGrid), nameof(MyCubeGrid.ShouldBeStatic))]
public static class ShouldBeStaticPatch
{
    // if (grid.GetBlocks().Count > 1024) return grid.IsStatic;
    [HarmonyTranspiler]
    private static List<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var countGetter = AccessTools.PropertyGetter(typeof(HashSet<MySlimBlock>), nameof(HashSet<>.Count));
        var il = instructions.ToList();
        var hits = 0;
        for (var i = 1; i + 1 < il.Count; i++)
        {
            if (!il[i - 1].Calls(countGetter) || !il[i].LoadsConstant(1024) || (il[i + 1].opcode != OpCodes.Ble_S && il[i + 1].opcode != OpCodes.Ble))
                continue;

            // Count > int.MaxValue never holds, so every grid gets the per block check
            il[i].opcode = OpCodes.Ldc_I4;
            il[i].operand = int.MaxValue;
            hits++;
        }

        return hits != 1 ? throw new InvalidOperationException($"{nameof(MyCubeGrid)}.{nameof(MyCubeGrid.ShouldBeStatic)}: expected 1 GetBlocks().Count > 1024, found {hits}") : il;
    }
}
