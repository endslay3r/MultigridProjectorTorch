using System;
using System.Reflection;
using MultigridProjector.Logic;
using MultigridProjector.Utilities;
using Sandbox.Game.Entities.Blocks;
using Torch.Managers.PatchManager;
using VRage.Network;
using VRageMath;

namespace MultigridProjectorServer.Patches
{
    [PatchShim]
    [EnsureOriginalTorch(typeof(MyProjectorBase), "BuildInternal", null,"f78ce8f7", "b08d536e")]
    // ReSharper disable once InconsistentNaming
    // ReSharper disable once UnusedType.Global
    public static class MyProjectorBase_BuildInternal
    {
        public static void Patch(PatchContext ctx) => ctx.GetPattern(typeof (MyProjectorBase).GetMethod("BuildInternal", BindingFlags.DeclaredOnly | BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.NonPublic)).Prefixes.Add(typeof (MyProjectorBase_BuildInternal).GetMethod(nameof(Prefix), BindingFlags.Static | BindingFlags.NonPublic));

        [ServerOnly]
        private static bool Prefix(
            // ReSharper disable once InconsistentNaming
            MyProjectorBase __instance,
            Vector3I cubeBlockPosition,
            long owner,
            long builder,
            bool requestInstant,
            long builtBy)
        {
            var projector = __instance;

            try
            {
                // Find the multigrid projection, fall back to the default implementation if this projector is not handled by the plugin
                if (!MultigridProjection.TryFindProjectionByProjector(projector, out var projection))
                {
                    PluginLog.Info($"[MGP] BuildInternal: projector={projector.EntityId} not managed by MGP, passing through");
                    return true;
                }

                var sender = MyEventContext.Current.Sender.Value;

                PluginLog.Info($"[MGP] BuildInternal: projector={projector.EntityId} pos={cubeBlockPosition} owner={owner} builder={builder} builtBy={builtBy} requestInstant={requestInstant} sender={sender} isLocal={MyEventContext.Current.IsLocallyInvoked}");

                // RPC validation only applies to client RPCs. Server-local calls (e.g. ToolCore welders)
                // bypass these checks - MGP's own Build patches pass the subgrid index in builtBy,
                // and the server has already validated the request internally.
                if (!MyEventContext.Current.IsLocallyInvoked)
                {
                    PluginLog.Info($"[MGP] BuildInternal: projector={projector.EntityId} client RPC, validating sender={sender} builder={builder} builtBy={builtBy}");
                    BuildRequests.NoteRpc(sender, owner, builtBy);
                    if (!BuildRequests.IsRpcAllowed(sender, builder, builtBy))
                    {
                        PluginLog.Info($"[MGP] BuildInternal: projector={projector.EntityId} RPC validation FAILED, refusing");
                        return false;
                    }
                }
                else
                {
                    PluginLog.Info($"[MGP] BuildInternal: projector={projector.EntityId} server-local call, skipping RPC validation");
                }

                PluginLog.Info($"[MGP] BuildInternal: projector={projector.EntityId} calling projection.BuildInternal");
                projection.BuildInternal(cubeBlockPosition, owner, builder, requestInstant, builtBy);
            }
            catch (Exception e)
            {
                PluginLog.Error(e);
            }

            return false;
        }
    }
}