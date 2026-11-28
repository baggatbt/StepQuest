using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using StepQuest.Adventure;

public class PlayerData : MonoBehaviour
{
    private const string StepSaveKey = "StepQuest.Steps.v1";
    public static PlayerData Instance { get; private set; }

    public int level;
    public int exp;
    public long totalCopper;
    public int currentStageIndex;
    [Min(0.25f)] public float updateInterval = 1f;

    private StepLedger steps;
    private StepCounterController stepCounter;
    private long savedGold;
    public int inGameSteps => steps.bank;
    public long LifetimeSteps => steps.earned;
    public FarmAssignment ActiveFarm => steps.farm;
    public IdleFarmLedger IdleFarms => steps.idleFarms;
    public CreatureLedger Creatures => steps.creatures;
    public DungeonRun ActiveDungeon => steps.dungeon;

    // Walking progress and bank refreshes have separate signals. Spending never advances walking goals.
    public static event Action<int> OnStepsAdded;
    public static event Action OnStepBalanceChanged;
    public static event Action OnGoldBalanceChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadPlayerData();
    }

    private IEnumerator Start()
    {
        if (Instance != this) yield break;
        stepCounter = GetComponent<StepCounterController>();
        if (stepCounter == null) stepCounter = StepCounterController.Instance;
        var delay = new WaitForSecondsRealtime(Mathf.Max(0.25f, updateInterval));
        while (true)
        {
            SyncWalkingSteps();
            yield return delay;
        }
    }

    public bool SyncWalkingSteps()
    {
        if (stepCounter == null || !stepCounter.TryRead(out int total, out int boot)) return false;
        if (steps.AcceptReading(total, boot, out int earned))
        {
            SavePlayerData();
            PublishWalkingCredit(earned);
        }
        return true;
    }

    private void OnApplicationPause(bool paused)
    {
        if (Instance != this) return;
        SyncWalkingSteps();
        if (paused) SavePlayerData();
    }

    private void OnApplicationQuit()
    {
        if (Instance != this) return;
        SyncWalkingSteps();
        SavePlayerData();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void PublishWalkingCredit(int earned)
    {
        if (earned <= 0) return;
        OnStepsAdded?.Invoke(earned);
        OnStepBalanceChanged?.Invoke();
    }

    public void SavePlayerData()
    {
        PlayerPrefs.SetInt("PlayerLevel", level);
        PlayerPrefs.SetString("PlayerTotalCopper", totalCopper.ToString());
        PlayerPrefs.SetString(StepSaveKey, JsonUtility.ToJson(steps));
        PlayerPrefs.Save();
        if (savedGold == totalCopper) return;
        savedGold = totalCopper;
        OnGoldBalanceChanged?.Invoke();
    }

    public void LoadPlayerData()
    {
        level = PlayerPrefs.GetInt("PlayerLevel", 1);
        long.TryParse(PlayerPrefs.GetString("PlayerTotalCopper", "0"), out totalCopper);
        savedGold = totalCopper;

        try
        {
            steps = JsonUtility.FromJson<StepLedger>(PlayerPrefs.GetString(StepSaveKey, ""));
        }
        catch (ArgumentException)
        {
            Debug.LogError("The step record could not be read. Recovering the legacy step balance.");
            steps = null;
        }

        if (steps == null)
        {
            int legacyCursor = PlayerPrefs.GetInt("CurrentSensorTotal", PlayerPrefs.GetInt("BaselineSteps", 0));
            steps = StepLedger.FromLegacy(PlayerPrefs.GetInt("InGameSteps", 0), legacyCursor,
                Application.platform == RuntimePlatform.Android);
        }
        if (string.IsNullOrEmpty(steps.farm?.id)) steps.farm = null;
        steps.idleFarms ??= new IdleFarmLedger();
        steps.idleFarms.assignments ??= new();
        steps.idleFarms.carried ??= new();
        if (string.IsNullOrEmpty(steps.dungeon?.id)) steps.dungeon = null;
        steps.creatures ??= new CreatureLedger();
        steps.creatures.species ??= new();
    }

    public bool UseSteps(int amount)
    {
        if (!steps.TrySpend(amount)) return false;
        SavePlayerData();
        OnStepBalanceChanged?.Invoke();
        return true;
    }

    internal bool TryStartFarm(FarmAssignment assignment)
    {
        if (!steps.TryStartFarm(assignment)) return false;
        // Keep the assignment and its upfront charge in the same step save.
        SavePlayerData();
        OnStepBalanceChanged?.Invoke();
        return true;
    }

    internal void ClearFarm(string id)
    {
        if (steps.ClearFarm(id)) SavePlayerData();
    }

    internal bool TryTameCreature(CreatureDefinition creature)
    {
        if (!steps.TryTameCreature(creature.speciesId, creature.familiarityRequired, creature.tamingSteps)) return false;
        SavePlayerData();
        OnStepBalanceChanged?.Invoke();
        return true;
    }

    internal bool SelectCreature(string id)
    {
        if (!Creatures.Select(id, LifetimeSteps)) return false;
        SavePlayerData();
        return true;
    }

    internal bool TryStartDungeon(DungeonRun run, int stepCost)
    {
        if (!steps.TryStartDungeon(run, stepCost)) return false;
        SavePlayerData();
        OnStepBalanceChanged?.Invoke();
        return true;
    }

    internal bool ClearDungeon(string id)
    {
        if (!steps.ClearDungeon(id)) return false;
        SavePlayerData();
        return true;
    }

    internal void ApplyDungeonResult(string id, int encounterIndex, bool cleared, List<DungeonVitals> checkpoint)
    {
        var run = ActiveDungeon;
        if (run == null || run.id != id || run.encounterIndex != encounterIndex) return;
        if (cleared) steps.ClearDungeon(id);
        else run.TryAdvance(encounterIndex, checkpoint);
    }

    public void AddCopper(long amount)
    {
        if (amount <= 0) return;
        totalCopper += amount;
        SavePlayerData();
    }

    // Called by the legacy explicit save reset tools.
    public void ResetSteps()
    {
        steps = new StepLedger();
        SavePlayerData();
        OnStepBalanceChanged?.Invoke();
    }

#if UNITY_EDITOR
    public void DebugAddSteps(int amount)
    {
        if (amount <= 0) return;
        steps.Credit(amount);
        SavePlayerData();
        PublishWalkingCredit(amount);
    }
#endif
}
