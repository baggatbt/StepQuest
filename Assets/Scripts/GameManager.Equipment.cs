using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public partial class GameManager
{
    const string SmithReceiptKey = "StepQuest.SmithReceipt.v1";
    SmithReceipt smithReceipt;
    public BlacksmithSave Blacksmith { get; private set; } = new();

    long LastSmithReceipt => long.TryParse(PlayerPrefs.GetString(SmithReceiptKey), out var value) ? value : 0;

    internal bool RecoverSmithReceipt(bool refreshHero = true)
    {
        if (smithReceipt == null || smithReceipt.sequence <= LastSmithReceipt) return true;
        var player = PlayerData.Instance;
        if (player == null) return false;
        if (!string.IsNullOrEmpty(smithReceipt.heroId))
        {
            if (!characterDataDictionary.TryGetValue(smithReceipt.heroId, out var hero)) return false;
            PlayerPrefs.SetString("CharacterData_" + smithReceipt.heroId, smithReceipt.heroSave);
            if (refreshHero) hero.RestoreSave(smithReceipt.heroSave);
        }
        player.totalCopper = smithReceipt.goldAfter;
        smithReceipt.supply?.Apply(player.ActiveDungeon);
        PlayerPrefs.SetString(SmithReceiptKey, smithReceipt.sequence.ToString());
        player.SavePlayerData();
        return true;
    }

    // The bag write is the commit point. Gold and hero saves are replayed to absolute destinations.
    internal bool CommitGearChange(long goldDelta, Action apply, CharacterData hero = null, Equipment item = null,
        StepQuest.Adventure.DungeonSupplyUse supply = null)
    {
        if (PlayerData.Instance == null || !RecoverSmithReceipt()) return false;
        long balance = PlayerData.Instance.totalCopper;
        if (goldDelta < -balance || (goldDelta > 0 && balance > long.MaxValue - goldDelta)) return false;
        var previousItems = itemList.Where(entry => entry != null).Select(entry => (entry, entry.quantity)).ToArray();
        var previousSmith = Blacksmith.Copy();
        var previousReceipt = smithReceipt;
        var previousHero = hero?.CaptureSave();
        var previousStats = item != null ? item.Stats : default;
        var previousProgress = item != null ? JsonUtility.ToJson(item.CaptureProgress()) : null;
        apply();
        EquipmentCraftingManager.Instance?.PruneGoal();
        Blacksmith.sequence = Math.Max(Blacksmith.sequence, LastSmithReceipt) + 1;
        smithReceipt = new SmithReceipt
        {
            sequence = Blacksmith.sequence, goldAfter = balance + goldDelta,
            heroId = hero?.heroID, heroSave = hero?.CaptureSave(), supply = supply
        };
        try { SaveInventory(); }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            itemList.Clear();
            foreach (var (entry, quantity) in previousItems) { entry.quantity = quantity; itemList.Add(entry); }
            Blacksmith = previousSmith;
            smithReceipt = previousReceipt;
            if (item != null)
                item.LoadRolledData(item.uniqueInstanceId, previousStats.attack, previousStats.defense, previousStats.health,
                    previousStats.energy, previousStats.speed, JsonUtility.FromJson<EquipmentInstanceProgress>(previousProgress));
            if (hero != null) hero.RestoreSave(previousHero);
            Debug.LogWarning("The equipment change could not be saved. " + error.Message);
            return false;
        }

        RecoverSmithReceipt(false);
        RefreshInventory();
        if (hero != null) EquipmentManager.NotifyChanged(hero);
        return true;
    }

    // Prefer equipped IDs when migrating old bags that never saved one or copied an instance.
    void NormalizeEquipmentIdentity()
    {
        var seen = new HashSet<string>();
        bool Normalize(Equipment gear)
        {
            if (!string.IsNullOrEmpty(gear.uniqueInstanceId) && seen.Add(gear.uniqueInstanceId)) return false;
            gear.uniqueInstanceId = Guid.NewGuid().ToString("N");
            seen.Add(gear.uniqueInstanceId);
            return true;
        }

        foreach (var hero in characterDataDictionary.Values)
        {
            bool changed = false;
            foreach (var gear in hero.GetEquippedDictionary().Values) changed |= Normalize(gear);
            if (changed) hero.SaveData();
        }

        bool bagChanged = false;
        foreach (var gear in itemList.OfType<Equipment>()) bagChanged |= Normalize(gear);
        if (!bagChanged) return;
        try { SaveInventory(); }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        { Debug.LogWarning("Equipment IDs will be saved with the next successful inventory write."); }
    }
}
