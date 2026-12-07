using System;
using System.Reflection;
using MultigridProjector.Logic;
using MultigridProjector.Utilities;
using Sandbox.Game.Entities.Blocks;
using Sandbox.Game.Entities.Cube;
using Torch.Managers.PatchManager;

namespace MultigridProjectorServer.Patches
{
    [PatchShim]
    [EnsureOriginalTorch(typeof(MyProjectorBase), "Build", null, "01325d34")]
    // ReSharper disable once InconsistentNaming
    // ReSharper disable once UnusedType.Global
    public static class MyProjectorBase_Build
    {
        public static void Patch(PatchContext ctx) => ctx.GetPattern(typeof (MyProjectorBase).GetMethod("Build", BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public)).Prefixes.Add(typeof (MyProjectorBase_Build).GetMethod(nameof(Prefix), BindingFlags.Static | BindingFlags.NonPublic));

        // Called by the ShipWelder to build blocks and any server side mods
        [ServerOnly]
        private static bool Prefix(
            // ReSharper disable once InconsistentNaming
            MyProjectorBase __instance,
            MySlimBlock cubeBlock,
            long owner,
            long builder,
            bool requestInstant,
            ref long builtBy)
        {
            var projector = __instance;

            try
            {
                // Find the multigrid projection, fall back to the default implementation if this projector is not handled by the plugin
                if (!MultigridProjection.TryFindProjectionByProjector(projector, out var projection))
                {
                    PluginLog.Info($"[MGP] Build: projector={projector.EntityId} not managed by MGP, passing through");
                    return true;
                }

                PluginLog.Info($"[MGP] Build: projector={projector.EntityId} block={cubeBlock.CubeGrid.EntityId} position={cubeBlock.Position} owner={owner} builder={builder} requestInstant={requestInstant}");

                if (!projection.TryFindPreviewGrid(cubeBlock.CubeGrid, out var gridIndex))
                {
                    PluginLog.Info($"[MGP] Build: projector={projector.EntityId} grid {cubeBlock.CubeGrid.EntityId} not found in preview, refusing");
                    return false;
                }

                PluginLog.Info($"[MGP] Build: projector={projector.EntityId} setting builtBy=gridIndex={gridIndex}");

                // Deliver the subgrid index via the builtBy field, the owner will be used instead in BuildInternal
                builtBy = gridIndex;
                return true;
            }
            catch (Exception e)
            {
                PluginLog.Error(e);
                return false;
            }
        }
    }
}