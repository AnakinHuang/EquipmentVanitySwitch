using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using EquipmentVanitySwitch.Common.Diagnostics;

namespace EquipmentVanitySwitch.Common.Status;

// One local status lifetime owner, optional load-scoped SBM registration.
// No cross-mod callbacks, new hooks, custom packets or direct Buff array writes.
internal sealed class EquipmentStatusSystem : ModSystem
{
    private Mod sbm;
    private int buffType;
    private bool rowsV2;
    private bool registered, addAttempted, published, panelWasOpen, wasEnabled;
    private ulong lastAdd, lastPublish, lastEvidence;
    private bool evidenceSeen;

    public override void PostSetupContent()
    {
        if (Main.dedServ) return;
        buffType = ModContent.BuffType<EquipmentStatusBuff>();
        if (!ModLoader.TryGetMod("SummonBuffManager", out sbm)) return;
        try
        {
            if (sbm.Call("GetStatusBuffApiVersion") is not int version || version != 1)
                return;
            try { rowsV2 = sbm.Call("GetStatusBuffRowsApiVersionV2") is int typed && typed == 2; }
            catch (Exception) { rowsV2 = false; }
            registered = sbm.Call("RegisterStatusBuffV1", Mod, buffType, true, 4, true) is true;
            if (registered)
                Mod.Logger.Info("[EVS][STATUS] SBM V1 registered pin=True index=4");
            else
                Mod.Logger.Warn("[EVS][STATUS] SBM rejected registration; native fallback retained");
        }
        catch (Exception ex)
        {
            Mod.Logger.Warn("[EVS][STATUS] SBM registration unavailable: " + ex.GetType().Name);
        }
    }

    public override void PostUpdateEverything()
    {
        if (Main.dedServ || Main.netMode == NetmodeID.Server || Main.gameMenu ||
            Main.myPlayer < 0 || Main.myPlayer >= Main.maxPlayers || buffType <= 0) return;
        Player p = Main.LocalPlayer;
        if (p == null || !p.active || p.whoAmI != Main.myPlayer) return;

        // Use the actual loader capacity. Reject incompatible array layouts
        // rather than running a native AddBuff/DelBuff on an uncertain array.
        int length = Player.MaxBuffs;
        if (length <= 0 || p.buffType.Length != length || p.buffTime.Length != length) return;
        int own = -1, free = 0;
        for (int i = 0; i < length; i++)
        {
            int type = p.buffType[i];
            if (type == 0) free++;
            else if (type == buffType && own < 0) own = i;
        }

        bool enabled = ModContent.GetInstance<EVSClientConfig>().ShowStatusBuff;
        ulong now = Main.GameUpdateCount;
        if (enabled != wasEnabled)
        {
            addAttempted = false;
            wasEnabled = enabled;
        }
        var action = StatusBuffPolicy.Decide(enabled, !p.dead, own, free,
            own >= 0 ? p.buffTime[own] : 0,
            StatusBuffPolicy.Due(addAttempted, lastAdd, now, StatusBuffPolicy.RetryTicks));
        switch (action)
        {
            case StatusBuffAction.Remove:
                // Only the exact owned slot found in this update.
                p.DelBuff(own);
                own = -1;
                addAttempted = true;
                lastAdd = now;
                break;
            case StatusBuffAction.Add:
                p.AddBuff(buffType, StatusBuffPolicy.Duration, quiet: true);
                addAttempted = true;
                lastAdd = now;
                own = p.FindBuffIndex(buffType);
                break;
            case StatusBuffAction.Refresh:
                p.AddBuff(buffType, StatusBuffPolicy.Duration, quiet: true);
                break;
        }

        if (ModContent.GetInstance<EVSClientConfig>().DebugMode)
            ReportEvidence(now, enabled, !p.dead, own, free, length,
                own >= 0 && own < length ? p.buffTime[own] : 0, action);
        else evidenceSeen = false;

        if (!enabled || p.dead || own < 0 || own >= length ||
            p.buffType[own] != buffType || p.buffTime[own] <= 0)
        {
            ResetPanel();
            return;
        }
        Publish(now);
    }

    private void ReportEvidence(ulong now, bool enabled, bool alive, int own, int free,
        int capacity, int timeAfter, StatusBuffAction action)
    {
        if (evidenceSeen && now >= lastEvidence && now - lastEvidence < 120UL) return;
        Mod.Logger.Info($"[EVS][STATUS][OBS] tick={now} enabled={enabled} alive={alive} capacity={capacity} usedBefore={capacity - free} freeBefore={free} action={action} present={own >= 0 && timeAfter > 0} slot={own} timeAfter={timeAfter} inventory={Main.playerInventory} screen={Main.screenWidth}x{Main.screenHeight} uiScale={Main.UIScale} drawObservation=not-instrumented");
        evidenceSeen = true;
        lastEvidence = now;
    }

    private void Publish(ulong now)
    {
        if (!registered || sbm == null) return;
        try
        {
            bool open = sbm.Call("IsStatusBuffPanelOpenV1", Mod, buffType) is true;
            if (!open)
            {
                ResetPanel();
                return;
            }

            if (!panelWasOpen) published = false;
            panelWasOpen = true;
            if (!StatusBuffPolicy.Due(published, lastPublish, now, StatusBuffPolicy.PublishTicks)) return;

            // Closed panels never request the expanded data. The first
            // open update can legitimately contain N/A until the next sample.
            string[][] rows = rowsV2 ? EquipmentDiagnostics.GetRowsV2() : EquipmentDiagnostics.GetRows();
            bool accepted = sbm.Call(rowsV2 ? "PublishStatusBuffRowsV2" : "PublishStatusBuffRowsV1", Mod, buffType, rows) is true;
            published = true;
            lastPublish = now;
            if (!accepted && !rowsV2)
            {
                DisableIntegration("SBM rejected status rows");
            }
        }
        catch (Exception ex)
        {
            DisableIntegration("SBM status publication unavailable: " + ex.GetType().Name);
        }
    }

    // If publishing fails, stop using the optional panel for this load.
    // Unregistering restores normal native classification and RightClick.
    private void DisableIntegration(string reason)
    {
        Unregister();
        ResetPanel();
        Mod.Logger.Warn("[EVS][STATUS] " + reason + "; native statistics remains available");
    }

    private void Unregister()
    {
        if (!registered || sbm == null) return;
        registered = false;
        try { sbm.Call("UnregisterStatusBuffV1", Mod, buffType); }
        catch (Exception ex)
        {
            Mod.Logger.Warn("[EVS][STATUS] SBM unregister unavailable: " + ex.GetType().Name);
        }
    }

    private void ResetPanel()
    {
        published = panelWasOpen = false;
        lastPublish = 0;
    }

    private void ResetWorld()
    {
        ResetPanel();
        addAttempted = wasEnabled = false;
        lastAdd = lastEvidence = 0;
        evidenceSeen = false;
    }

    public override void OnWorldLoad() => ResetWorld();
    public override void OnWorldUnload() => ResetWorld();

    public override void Unload()
    {
        Unregister();
        sbm = null;
        buffType = 0;
        ResetWorld();
    }
}
