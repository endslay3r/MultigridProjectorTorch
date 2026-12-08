using System;
using System.Reflection;
using MultigridProjector.Logic;
using MultigridProjector.Utilities;
using Sandbox.Game.Entities.Blocks;
using Sandbox.Game.Entities.Cube;
using Sandbox.ModAPI;
using Torch.Managers.PatchManager;

namespace MultigridProjectorServer.Patches
{
    [PatchShim]
    [EnsureOriginalTorch(typeof(MyProjectorBase), "CanBuild", new []{typeof(MySlimBlock), typeof(bool)}, "52ad3019")]
    // ReSharper disable once InconsistentNaming
    // ReSharper disable once UnusedType.Global
    public static class MyProjectorBase_CanBuild
    {
        public static void Patch(PatchContext ctx) => ctx.GetPattern(typeof(MyProjectorBase).GetMethod("CanBuild", BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public)).Prefixes
            .Add(typeof(MyProjectorBase_CanBuild).GetMethod(nameof(Prefix), BindingFlags.Static | BindingFlags.NonPublic));

        [ServerOnly]
        // ReSharper disable once UnusedMember.Local
        private static bool Prefix(
            // ReSharper disable once InconsistentNaming
            MyProjectorBase __instance,
            MySlimBlock projectedBlock,
            bool checkHavokIntersections,
            // ReSharper disable once InconsistentNaming
            ref BuildCheckResult __result)
        {
            var projector = __instance;

            __result = BuildCheckResult.NotWeldable;

            try
            {
                // Find the multigrid projection, fall back to the default implementation if this projector is not handled by the plugin
                if (!MultigridProjection.TryFindProjectionByProjector(projector, out var projection))
                {
                    PluginLog.Info($"[MGP] CanBuild: projector={projector.EntityId} not managed by MGP, passing through");
                    return true;
                }

                PluginLog.Info($"[MGP] CanBuild: projector={projector.EntityId} block={projectedBlock.Position} definition={projectedBlock.BlockDefinition.Id.SubtypeName} checkHavok={checkHavokIntersections}");

                __result = projection.CanBuild(projectedBlock, checkHavokIntersections, out var fallback);
                PluginLog.Info($"[MGP] CanBuild: projector={projector.EntityId} result={__result} fallback={fallback}");

                // If MGP says OK, allow the build regardless of fallback.
                // fallback only matters when MGP rejects the block (e.g. NotConnected).
                if (__result == BuildCheckResult.OK)
                    return true;

                return fallback;
            }
            catch (Exception e)
            {
                PluginLog.Error(e);
                return false;
            }
        }
    }
}