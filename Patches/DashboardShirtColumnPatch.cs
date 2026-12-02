using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Godot;
using HarmonyLib;

namespace GoFootNumeracaoCamisa.Patches;

public static class DashboardShirtColumnPatch
{
    private const string ShirtColumnName = "Camisa";
    private const string FlagColumnName = "Bandeira";
    private const string NameColumnName = "Nome";

    private static readonly FieldInfo? OriginalInfoColumnsField =
        AccessTools.Field(typeof(Dashboard), "InfoColumnNames");

    private static readonly AccessTools.FieldRef<Dashboard, string[]>? ColumnNamesRef =
        TryCreateFieldRef<Dashboard, string[]>("_columnNames");

    private static readonly AccessTools.FieldRef<Dashboard, Tree>? PlayersTableRef =
        TryCreateFieldRef<Dashboard, Tree>("_playersTable");

    private static readonly Func<string[], bool, float, int[]>? FitColumnWidthsDelegate =
        CreateFitColumnWidthsDelegate();

    private static readonly MethodInfo? ApplyPlayerTableColumnsMethod =
        AccessTools.Method(typeof(Dashboard), "ApplyPlayerTableColumns");

    private static readonly MethodInfo? PopulatePlayersTableMethod =
        AccessTools.Method(typeof(Dashboard), "PopulatePlayersTable");

    private static readonly MethodInfo? QueuePlayerTableColumnWidthRefreshMethod =
        AccessTools.Method(typeof(Dashboard), "QueuePlayerTableColumnWidthRefresh");

    public static readonly string[] InfoColumnNamesWithShirt = BuildInfoColumnNames();

    private static bool _toastShown;
    private static GoFootLoader.Api.IModContext? _context;

    internal static void AttachContext(GoFootLoader.Api.IModContext context) => _context = context;

    internal static void DetachContext() => _context = null;

    private static string[] BuildInfoColumnNames()
    {
        if (OriginalInfoColumnsField?.GetValue(null) is string[] original && original.Length > 0)
        {
            if (original.Contains(ShirtColumnName, StringComparer.Ordinal))
            {
                ModLogger.Info("Dashboard.InfoColumnNames já contém 'Camisa' nativamente; mantendo ordem original.");
                return original;
            }

            List<string> columns = new(original);
            int insertIndex = columns.IndexOf(FlagColumnName);
            if (insertIndex < 0)
            {
                insertIndex = columns.IndexOf(NameColumnName);
            }
            if (insertIndex < 0)
            {
                insertIndex = Math.Min(2, columns.Count);
            }

            columns.Insert(insertIndex, ShirtColumnName);
            ModLogger.Info($"InfoColumnNames montado dinamicamente ({columns.Count} colunas): {string.Join(", ", columns)}");
            return columns.ToArray();
        }

        string[] fallback =
        {
            "P", "Status", "Camisa", "Bandeira", "Nome", "Fase",
            "Características", "L", "OVER", "Salário", "Passe", "Idade", "Energia"
        };
        ModLogger.Warn("Fallback usado para InfoColumnNamesWithShirt (campo Dashboard.InfoColumnNames não lido).");
        return fallback;
    }

    private static AccessTools.FieldRef<T, TField>? TryCreateFieldRef<T, TField>(string name)
    {
        try
        {
            return AccessTools.FieldRefAccess<T, TField>(name);
        }
        catch (Exception ex)
        {
            ModLogger.Warn($"FieldRef não encontrado para {typeof(T).Name}.{name}: {ex.Message}");
            return null;
        }
    }

    private static Func<string[], bool, float, int[]>? CreateFitColumnWidthsDelegate()
    {
        try
        {
            MethodInfo? method = AccessTools.Method(
                typeof(Dashboard),
                "FitColumnWidths",
                new[] { typeof(string[]), typeof(bool), typeof(float) });

            if (method == null)
            {
                ModLogger.Error("Método Dashboard.FitColumnWidths(string[], bool, float) não encontrado.");
                return null;
            }

            return (Func<string[], bool, float, int[]>)Delegate.CreateDelegate(
                typeof(Func<string[], bool, float, int[]>), method);
        }
        catch (Exception ex)
        {
            ModLogger.Error("Falha ao vincular delegate Dashboard.FitColumnWidths", ex);
            return null;
        }
    }

    public static int[] ComputeColumnWidths(Dashboard dashboard, bool compact, float availableWidth)
    {
        if (FitColumnWidthsDelegate == null || ColumnNamesRef == null)
        {
            ModLogger.Warn("ComputeColumnWidths sem delegates válidos; retornando array vazio.");
            return Array.Empty<int>();
        }

        string[] infoCols = InfoColumnNamesWithShirt;
        string[] currentCols = ColumnNamesRef(dashboard);
        int[] infoWidths = FitColumnWidthsDelegate(infoCols, compact, availableWidth);

        if (currentCols == null || ReferenceEquals(currentCols, infoCols) || currentCols.SequenceEqual(infoCols))
        {
            return infoWidths;
        }

        int infoNameIdx = Array.IndexOf(infoCols, NameColumnName);
        int currNameIdx = Array.IndexOf(currentCols, NameColumnName);

        // Na aba Estatísticas (P, Status, Camisa, Nome, ...), mantém P/Status/Camisa travados
        // e dá a Nome a largura somada de Bandeira+Nome para alinhar o início das colunas à direita.
        if (infoNameIdx == 4
            && currNameIdx == 3
            && infoWidths.Length > 4
            && currentCols.Length > 4
            && currentCols[0] == infoCols[0]
            && currentCols[1] == infoCols[1]
            && currentCols[2] == infoCols[2])
        {
            int[] prefix =
            {
                infoWidths[0],
                infoWidths[1],
                infoWidths[2],
                infoWidths[3] + infoWidths[4]
            };

            int prefixSum = prefix[0] + prefix[1] + prefix[2] + prefix[3];
            float remaining = availableWidth - prefixSum;

            string[] tailNames = currentCols[4..];
            int[] tailWidths = FitColumnWidthsDelegate(tailNames, compact, remaining);

            int total = prefixSum;
            for (int i = 0; i < tailWidths.Length; i++)
            {
                total += tailWidths[i];
            }

            if (total <= Mathf.CeilToInt(availableWidth) + 2)
            {
                int[] combined = new int[prefix.Length + tailWidths.Length];
                Array.Copy(prefix, 0, combined, 0, prefix.Length);
                Array.Copy(tailWidths, 0, combined, prefix.Length, tailWidths.Length);
                return combined;
            }
        }

        // Fallback seguro para janelas muito estreitas ou layout diferente.
        return FitColumnWidthsDelegate(currentCols, compact, availableWidth);
    }

    internal static void RefreshActiveDashboards()
    {
        try
        {
            SceneTree? tree = GameManager.Instance?.GetTree();
            Node? root = tree?.Root;
            if (root == null)
            {
                ModLogger.Info("SceneTree.Root ainda não disponível no hot-attach.");
                return;
            }

            int refreshed = 0;
            WalkAndRefresh(root, ref refreshed);
            ModLogger.Info($"Hot-refresh concluído. Dashboards atualizados: {refreshed}");

            if (refreshed > 0)
            {
                ShowLoadedToastOnce();
            }
        }
        catch (Exception ex)
        {
            ModLogger.Error("Erro durante RefreshActiveDashboards", ex);
        }
    }

    private static void WalkAndRefresh(Node node, ref int refreshed)
    {
        if (node is Dashboard dashboard && GodotObject.IsInstanceValid(dashboard) && dashboard.IsInsideTree())
        {
            if (RefreshSingleDashboard(dashboard))
            {
                refreshed++;
            }
        }

        int childCount = node.GetChildCount();
        for (int i = 0; i < childCount; i++)
        {
            Node? child = node.GetChild(i);
            if (child != null)
            {
                WalkAndRefresh(child, ref refreshed);
            }
        }
    }

    private static bool RefreshSingleDashboard(Dashboard dashboard)
    {
        if (PlayersTableRef == null)
        {
            return false;
        }

        Tree? table = PlayersTableRef(dashboard);
        if (table == null || !GodotObject.IsInstanceValid(table))
        {
            return false;
        }

        // Limpa metas de largura em cache do GameDataTreeStyle antes de reconfigurar colunas.
        int clearCount = Math.Max(table.Columns, InfoColumnNamesWithShirt.Length) + 2;
        for (int i = 0; i < clearCount; i++)
        {
            string baseKey = $"game_data_tree_base_width_{i}";
            string fitKey = $"game_data_tree_fit_width_{i}";
            if (table.HasMeta(baseKey))
            {
                table.RemoveMeta(baseKey);
            }
            if (table.HasMeta(fitKey))
            {
                table.RemoveMeta(fitKey);
            }
        }

        ApplyPlayerTableColumnsMethod?.Invoke(dashboard, null);
        PopulatePlayersTableMethod?.Invoke(dashboard, null);
        QueuePlayerTableColumnWidthRefreshMethod?.Invoke(dashboard, null);
        return true;
    }

    internal static void ShowLoadedToastOnce()
    {
        if (_toastShown)
        {
            return;
        }
        _toastShown = true;

        try
        {
            if (_context != null)
            {
                _context.ShowToast("Mod Numeração da Camisa ativo na aba Informações!", ToastKind.Success);
            }
            else if (ToastManager.Instance != null)
            {
                ToastManager.ShowSuccess("Mod Numeração da Camisa ativo na aba Informações!");
            }
        }
        catch
        {
        }
    }

    [HarmonyPatch(typeof(Dashboard), "ApplyPlayerTableColumns")]
    internal static class ApplyPlayerTableColumnsTranspiler
    {
        private static readonly FieldInfo ReplacementField =
            AccessTools.Field(typeof(DashboardShirtColumnPatch), nameof(InfoColumnNamesWithShirt));

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> codes = new(instructions);
            int replaced = 0;

            if (OriginalInfoColumnsField != null && ReplacementField != null)
            {
                for (int i = 0; i < codes.Count; i++)
                {
                    if (codes[i].opcode == OpCodes.Ldsfld && Equals(codes[i].operand, OriginalInfoColumnsField))
                    {
                        codes[i].operand = ReplacementField;
                        replaced++;
                    }
                }
            }

            if (replaced == 0)
            {
                ModLogger.Error("Transpiler de Dashboard.ApplyPlayerTableColumns não encontrou ldsfld InfoColumnNames!");
            }
            else
            {
                ModLogger.Info($"Transpiler de Dashboard.ApplyPlayerTableColumns aplicado ({replaced} substituição).");
            }

            return codes;
        }
    }

    [HarmonyPatch(typeof(Dashboard), "FitPlayerTableWidths")]
    internal static class FitPlayerTableWidthsTranspiler
    {
        private static readonly MethodInfo ComputeMethod =
            AccessTools.Method(typeof(DashboardShirtColumnPatch), nameof(ComputeColumnWidths));

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> original = new(instructions);

            MethodInfo? getCompactMethod = null;
            foreach (CodeInstruction ci in original)
            {
                if ((ci.opcode == OpCodes.Call || ci.opcode == OpCodes.Callvirt)
                    && ci.operand is MethodInfo mi
                    && mi.Name == "get_Compact")
                {
                    getCompactMethod = mi;
                    break;
                }
            }

            getCompactMethod ??= typeof(Dashboard)
                .GetNestedType("DashboardLayoutMetrics", BindingFlags.NonPublic | BindingFlags.Public)?
                .GetProperty("Compact", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?
                .GetGetMethod(nonPublic: true);

            if (getCompactMethod == null || ComputeMethod == null)
            {
                ModLogger.Error("Transpiler de Dashboard.FitPlayerTableWidths não localizou get_Compact ou ComputeColumnWidths; mantendo IL original.");
                return original;
            }

            ModLogger.Info("Transpiler de Dashboard.FitPlayerTableWidths aplicado com sucesso.");
            return new List<CodeInstruction>
            {
                new(OpCodes.Ldarg_0),
                new(OpCodes.Ldarga_S, (byte)1),
                new(OpCodes.Call, getCompactMethod),
                new(OpCodes.Ldarg_2),
                new(OpCodes.Call, ComputeMethod),
                new(OpCodes.Ret)
            };
        }
    }

    [HarmonyPatch(typeof(Dashboard), nameof(Dashboard._Ready))]
    internal static class DashboardReadyPostfix
    {
        private static void Postfix(Dashboard __instance)
        {
            if (PlayersTableRef != null && PlayersTableRef(__instance) != null)
            {
                ShowLoadedToastOnce();
            }
        }
    }
}
