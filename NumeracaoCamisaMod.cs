using System.Linq;
using GoFootLoader.Api;

namespace GoFootNumeracaoCamisa;

public sealed class NumeracaoCamisaMod : IGoFootMod
{
    private IModContext? _context;

    public void OnLoad(IModContext context)
    {
        _context = context;
        ModLogger.Attach(context.Log);
        Patches.DashboardShirtColumnPatch.AttachContext(context);

        context.Harmony.PatchAll(typeof(NumeracaoCamisaMod).Assembly);
        int count = context.Harmony.GetPatchedMethods().Count();
        context.Log.Info($"Patches da coluna Camisa aplicados ({count} método(s), GoFoot {context.GameVersion}).");
    }

    public void OnGameReady(IModContext context, GameManager gameManager)
    {
        context.RunOnMainThread(Patches.DashboardShirtColumnPatch.RefreshActiveDashboards);
    }

    public void OnUnload()
    {
        _context?.Harmony.UnpatchAll(_context.Harmony.Id);
        Patches.DashboardShirtColumnPatch.DetachContext();
        _context = null;
    }
}
