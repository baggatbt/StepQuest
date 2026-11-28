using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System;
using System.Linq;
using System.IO;
using UnityEngine.EventSystems;


//Storing and managing game states across scenes
public partial class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
     public List<StageData> allStagesData = new List<StageData>(); // List of all stages
    private Dictionary<string, StageData> stageDictionary = new Dictionary<string, StageData>();
    // Ephemeral "run" state stages reset on loss
    public bool InDungeonRun { get; private set; }
    private HashSet<string> runUnlockedStageIDs = new HashSet<string>();
    public event Action OnRunUnlocksChanged;

    public List<string> currentPartyHeroIDs = new List<string>();
   



    public StageData currentStage; // The current stage being played
    public GameObject knightPrefab; 
    public GameObject archerPrefab; 
    public GameObject wizardPrefab;
    public GameObject tamedGoblinPrefab;

    public GameObject characterSelectionPanel;
    public BattleConfig CurrentBattleConfig; 
    public Stage CurrentStage; // Track the current stage
    public HashSet<string> UnlockedStageNames = new HashSet<string>();
    public Character companion1; 
    public Character companion2; 
    public Character companion3;
    public Companion currentCompanion; //Used to expose the selected companion 
    public Inventory inventory;
    public EquipmentManager equipmentManager; // Reference to the EquipmentManager

    //WORKER SECTION
    public int totalWorkers = 2;
    public int availableWorkers;

    // Centralized item list managed by GameManager
    [SerializeField]
    private List<Item> allItemsMasterList = new List<Item>(); //All items in game

    public List<Item> itemList = new List<Item>(); //Items player has
    public List<Companion> currentParty = new List<Companion>(); //This is getting an instance, NOT the companions data
    public List<InventorySlotData> inventorySlots = new List<InventorySlotData>();
    public int maxInventorySlots = 4;
    public int currentStageIndex;
    private bool isUnlocked;
    //public List<BattleConfig> allStages; // list is populated with all stages in order

    public List<Companion> companions = new List<Companion>();
   

    //Instantiate any unlocked characters
    public Knight knight;
    public Wizard wizard;
    public Archer archer;
    
    //Used in EnemyAttack() to weight enemy targets
    public float probabilityCompanion1; // Default probability for companion1 to be attacked
    public float probabilityCompanion2;// Default probability for companion2 to be attacked
    public float probabilityCompanion3;

    public int accountLevel;

    //Testing data object implementation
    public Dictionary<string, CharacterData> characterDataDictionary = new Dictionary<string, CharacterData>();
    public List<CharacterData> allCharacterData = new List<CharacterData>(); 
    public CharacterData currentCompanionData;
    public CharacterData knightData;
    public CharacterData archerData;
    

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        maxInventorySlots = 16;
        EnsureInventorySlots();
        InitializeStageDictionary();
        LoadUnlockedStages();
        LoadHeroRoster();
        LoadCurrentPartyIDs();
        currentCompanionData = knightData;

        probabilityCompanion1 = probabilityCompanion2 = probabilityCompanion3 = 1f;
        Application.targetFrameRate = 60;
    }

    public Companion InstantiateCharacter(GameObject characterPrefab, CharacterData characterData, Vector3 position, Quaternion rotation)
    {
        GameObject characterObject = Instantiate(characterPrefab, position, rotation);
        Companion companion = characterObject.GetComponent<Companion>();
        companion.characterData = characterData;
        return companion;
    }

    public GameObject GetCharacterPrefab(string heroID)
{
    if (registeredHeroes.TryGetValue(heroID, out var registered)) return registered.prefab;
    switch (heroID)
    {
        case "Knight":
            return knightPrefab;
        case "Archer":
            return archerPrefab;
        case "TamedGoblin":
            return tamedGoblinPrefab;
    
        // Add cases for other characters
        default:
            return null;
    }
}

    [Serializable]
    private class SerializableCompanionData
    {
        public string type;
        public string json;
    }

    // Initialize the stage dictionary for quick lookups
    private void InitializeStageDictionary()
    {
        foreach (StageData stageData in allStagesData)
        {
            if (!stageDictionary.ContainsKey(stageData.stageID))
            {
                stageDictionary.Add(stageData.stageID, stageData);
            }
        }
    }
    /*
    public void GetNextStage(int nextIndex)
    {
        if (currentStage != null && nextIndex < currentStage.connectedStageIDs.Count)
        {
            string nextStageID = currentStage.connectedStageIDs[nextIndex];
            if (stageDictionary.TryGetValue(nextStageID, out StageData nextStage))
            {
                SaveCurrentParty();
                currentStage = nextStage; // Update the current stage to the new one
                Debug.Log("Transitioning to next stage: " + nextStage.stageID);
                CurrentBattleConfig = currentStage.stageBattleConfig;
                SceneManager.LoadScene(currentStage.battleSceneName, LoadSceneMode.Single);

            }
            else
            {
                Debug.LogError("No stage found with ID: " + nextStageID);
            }
        }
        else
        {
            Debug.LogWarning("Invalid stage transition index: " + nextIndex);
        }
    }

    */

    public void SaveCurrentParty()
    {
        Debug.Log("Attempting to save party");
        List<string> companionDataList = new List<string>();
       foreach (var companion in currentParty)
{
    if (string.IsNullOrEmpty(companion.heroID))
        Debug.LogError("Companion has missing heroID!");

    string json = SerializationHelper.SerializeCompanion(companion);
    companionDataList.Add(json);
}

        string jsonList = JsonUtility.ToJson(new SerializableList<string>(companionDataList));
        PlayerPrefs.SetString("CurrentParty", jsonList);
        PlayerPrefs.Save();
    }

    public void LoadCurrentParty()
{
    // Do we even have saved party data?
    if (!PlayerPrefs.HasKey("CurrentParty"))
    {
        Debug.Log("No saved party; keeping whatever is already in currentParty.");
        return;
    }

    string jsonList = PlayerPrefs.GetString("CurrentParty", "");
    if (string.IsNullOrEmpty(jsonList))
    {
        Debug.Log("Saved party string empty; skipping load.");
        return;
    }

    Debug.Log("Loading saved party from PlayerPrefs…");
    currentParty.Clear();

    var companionDataList = JsonUtility.FromJson<SerializableList<string>>(jsonList);
    foreach (var json in companionDataList.Items)
    {
        var data = SerializationHelper.DeserializeCompanionData(json);
        // Prefer the authoritative ScriptableObject so we keep saved HP/EN/etc.
        var companion = InstantiateSelectedCompanion(data.heroID) as Companion;
        if (companion == null)
        {
            Debug.LogError($"Failed to instantiate companion for {data.heroID}");
            continue;
        }

        // If you persist level in your serialized snapshot, align it (HP/EN stay as in SO)
        if (data.heroLevel > 0)
            companion.heroLevel = data.heroLevel;

        // Persist any alignment back to SO
        companion.SaveCharacterData();

        currentParty.Add(companion);
        Debug.Log($"Loaded and added to party: {data.heroID} (HP {companion.health}/{companion.maxHealth})");
    }
}



    

    private Companion InstantiateCompanion(CompanionData data)
{
    GameObject prefab = GetCharacterPrefab(data.heroID);
    if (prefab == null)
    {
        Debug.LogError($"[InstantiateCompanion] No prefab for {data.heroID}");
        return null;
    }

    var go = Instantiate(prefab);
    var companion = go.GetComponent<Companion>();

    // Use the ScriptableObject to pull the saved HP/EN/etc.
    if (characterDataDictionary.TryGetValue(data.heroID, out var so))
    {
        so.LoadData();                 // make sure we have freshest saved values
        companion.SetCharacterData(so); // applies saved health/energy into runtime instance

        // If your serialized snapshot stores level, align it (optional)
        if (data.heroLevel > 0)
            companion.heroLevel = data.heroLevel;

        companion.SaveCharacterData();
    }
    else
    {
        // Fallback: copy whatever the serialized data contains (only if you store these in CompanionData)
        Debug.LogWarning($"[InstantiateCompanion] No CharacterData SO found for {data.heroID}; using serialized snapshot.");
        companion.heroID    = data.heroID;
        companion.heroLevel = data.heroLevel;

        // Only do these if your CompanionData actually has them; otherwise omit.
        // companion.maxHealth = data.maxHealth;
        // companion.health    = Mathf.Clamp(data.health, 1, data.maxHealth);
        // companion.maxEnergy = data.maxEnergy;
        // companion.energy    = Mathf.Clamp(data.energy, 0, data.maxEnergy);
        // companion.attackPower  = data.attackPower;
        // companion.defensePower = data.defensePower;
        // companion.speed        = data.speed;
    }

    return companion;
}



    [Serializable]
    private class SerializableList<T>
    {
        public List<T> Items;

        public SerializableList(List<T> items)
        {
            Items = items;
        }
    }

    private void Start()
    {
        if (Instance != this) return;
        LoadInventory();
        NormalizeEquipmentIdentity();
        StepQuest.Adventure.HuntProgress.MigrateCreatureFamiliarity();
        StepQuest.Adventure.HuntProgress.TryDeliverPendingReward();
    }

   [Header("Run Loot (Unsecured)")]
public RunLootBucket currentRunLoot = new RunLootBucket();

// Fires whenever the run loot changes (UI can listen)
public event Action OnRunLootChanged;


   

    public void AddLootItem(Item item, int amount = 1)
{
    if (item == null)
    {
        Debug.LogError("[GameManager] AddLootItem called with null item.");
        return;
    }

    if (amount <= 0)
        return;

    if (InDungeonRun)
    {
        currentRunLoot.AddItem(item, amount);
        Debug.Log($"[RunLoot] +{amount} {item.itemName} (unsecured)");
        OnRunLootChanged?.Invoke();
        return;
    }

    AddItem(item, amount);
    Debug.Log($"[GameManager] Added loot item to inventory: {item.itemName} x{amount}");
}


    // Backwards-compatible: if old code calls EndDungeonRun(), treat it as a failure (lose loot)
public void EndDungeonRun()
{
   // EndDungeonRun(false);
}

    public void ClearRunLoot()
{
    currentRunLoot.Clear();
    OnRunLootChanged?.Invoke();
}

public void CommitRunLootToInventory()
{
    foreach (var stack in currentRunLoot.items)
    {
        if (stack.item == null) continue;

        AddItem(stack.item, stack.quantity);
    }

    currentRunLoot.Clear();
    OnRunLootChanged?.Invoke();
}


    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ReassignInventoryComponent();
    }

    public void LoadDefaultPartyCharacter()
    {
        LoadCurrentPartyIDs();
    }

    public void LoadStageData()
    {
        // Here you would dynamically re-link or recreate stages when loading a new scene
        foreach (StageData stageData in allStagesData)
        {
            // Instantiate or find the stage and assign data as needed
            // Example: Find the stage by name or ID, then configure it with data
        }
    }

    private void ReassignInventoryComponent()
    {
        GameObject inventoryPanel = GameObject.Find("Inventory Panel");
        if (inventoryPanel != null)
        {
            inventory = inventoryPanel.GetComponent<Inventory>();
            if (inventory != null)
            {
                Debug.Log("Inventory component reassigned successfully.");
                inventory.UpdateInventoryUI();  // Optionally update UI here if it's safe to do so
            }
            else
            {
                Debug.LogError("Failed to find Inventory component on the Inventory Panel.");
            }
        }
        else
        {
            Debug.Log("Inventory Panel not found in the scene. This may be expected in some scenes.");
        }
    }

    void OnEnable()
    {
        if (Instance == this) SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        Debug.Log("SceneManagement is disabled and unregistering from sceneLoaded event.");
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    public void LoadAllItems()
    {
        // Assuming all item prefabs are stored under a Resources/Items directory
        Item[] items = Resources.LoadAll<Item>("Items");
        itemList = new List<Item>(items);

        if (itemList == null || itemList.Count == 0)
        {
            Debug.LogError("Failed to load items or no items available.");
            return;
        }

        foreach (Item item in itemList)
        {
            Debug.Log("Loaded item: " + item.itemName);
        }
    }

    public static event Action OnInventoryChanged;

    public void AddItem(Item newItem)
{
    AddItem(newItem, 1);
}

/// <summary>
/// Adds an item to the player's real inventory.
/// itemList is now the source of truth.
/// inventorySlots is kept only as a legacy mirror for older UI/scripts.
/// </summary>
public void AddItem(Item newItem, int amount)
{
    Debug.Log("[GameManager] Adding item to inventory: " + (newItem != null ? newItem.itemName : "null") + " x" + amount);

    if (newItem == null)
    {
        Debug.LogError("Attempted to add a null item to the inventory.");
        return;
    }

    if (amount <= 0)
        return;

    if (itemList == null)
        itemList = new List<Item>();

    // Equipment is unique and never stacks.
    if (newItem is Equipment equipment)
    {
        for (int i = 0; i < amount; i++)
        {
            if (itemList.Count >= maxInventorySlots)
            {
                Debug.LogWarning("Inventory is full! Could not add equipment: " + equipment.itemName);
                break;
            }

            Equipment equipmentToAdd;

            // If this is already a rolled instance, preserve it when adding one item.
            // This matters when unequipping an item back into inventory.
            if (equipment.hasBeenRolled && amount == 1)
            {
                equipmentToAdd = equipment;
            }
            else
            {
                equipmentToAdd = Instantiate(equipment);

                if (!equipmentToAdd.hasBeenRolled) equipmentToAdd.RollNewStats();
                else equipmentToAdd.uniqueInstanceId = Guid.NewGuid().ToString("N");
            }

            if (equipmentToAdd == equipment && itemList.Exists(entry => entry is Equipment owned &&
                (owned == equipment || (!string.IsNullOrEmpty(owned.uniqueInstanceId) && owned.uniqueInstanceId == equipment.uniqueInstanceId)))) continue;

            equipmentToAdd.quantity = 1;
            itemList.Add(equipmentToAdd);
        }

        SaveInventory();
        SyncInventorySlotsFromItemList();
        OnInventoryChanged?.Invoke();

        if (inventory != null)
            inventory.UpdateInventoryUI();

        return;
    }

    if (!TryAddStackableItem(newItem, amount)) return;
    SaveInventory();
    RefreshInventory();
}

    internal bool TryAddStackableItem(Item item, int amount)
    {
        var stack = itemList.Find(candidate => candidate != null && candidate.itemID == item.itemID && candidate.IsStackable());
        if (stack != null)
        {
            stack.quantity += amount;
            return true;
        }

        if (itemList.Count >= maxInventorySlots) return false;
        var copy = Instantiate(item);
        copy.quantity = amount;
        itemList.Add(copy);
        return true;
    }

    public Item FindItemInMasterList(int id)
    {
        foreach (Item item in allItemsMasterList)
        {
            if (item.itemID == id)
                return item;
        }
        Debug.LogWarning("Item with ID " + id + " not found in master list.");
        return null;
    }

    public bool RemoveItem(int itemID, int amount)
{
    if (amount <= 0)
        return true;

    if (itemList == null)
        itemList = new List<Item>();

    int remaining = amount;

    for (int i = itemList.Count - 1; i >= 0; i--)
    {
        Item item = itemList[i];

        if (item == null || item.itemID != itemID)
            continue;

        if (item is Equipment)
        {
            // Equipment is unique. Removing 1 removes the whole item.
            itemList.RemoveAt(i);
            remaining -= 1;
        }
        else
        {
            int take = Mathf.Min(item.quantity, remaining);
            item.quantity -= take;
            remaining -= take;

            if (item.quantity <= 0)
                itemList.RemoveAt(i);
        }

        if (remaining <= 0)
            break;
    }

    if (remaining > 0)
    {
        Debug.LogWarning($"[GameManager] Tried to remove item ID {itemID} x{amount}, but only removed {amount - remaining}.");
        return false;
    }

    SaveInventory();
    SyncInventorySlotsFromItemList();
    OnInventoryChanged?.Invoke();

    if (inventory != null)
        inventory.UpdateInventoryUI();

    return true;
}

public bool HasItem(int itemID, int amount)
{
    if (amount <= 0)
        return true;

    int total = GetItemCount(itemID);
    Debug.Log($"[GameManager] HasItem check | Needed ID: {itemID} | Needed Qty: {amount} | Found Qty: {total}");

    return total >= amount;
}

public bool HasItem(Item item, int quantity)
{
    if (item == null) return false;
    return HasItem(item.itemID, quantity);
}

public void RemoveItem(Item item, int quantity)
{
    if (item == null) return;
    RemoveItem(item.itemID, quantity);
}



    [Serializable]
private class InventorySlotContainer
{
    public List<InventorySlotData> Slots = new List<InventorySlotData>();
}

public void SaveInventory()
{
    InventorySaveData saveData = new InventorySaveData { blacksmith = Blacksmith, smithReceipt = smithReceipt };

    if (itemList == null)
        itemList = new List<Item>();

    foreach (Item item in itemList)
    {
        if (item == null)
            continue;

        InventoryItemSaveData itemData = new InventoryItemSaveData
        {
            itemID = item.itemID,
            quantity = Mathf.Max(1, item.quantity)
        };

        if (item is Equipment equipment)
        {
            itemData.isEquipment = true;
            itemData.uniqueInstanceId = equipment.uniqueInstanceId;
            itemData.progress = equipment.CaptureProgress();

            itemData.attackBonus = equipment.attackBonus;
            itemData.defenseBonus = equipment.defenseBonus;
            itemData.maxHealthBonus = equipment.maxHealthBonus;
            itemData.maxEnergyBonus = equipment.maxEnergyBonus;
            itemData.speedBonus = equipment.speedBonus;
        }

        saveData.items.Add(itemData);
    }

    string json = JsonUtility.ToJson(saveData, true);
    string path = Path.Combine(Application.persistentDataPath, "inventory.json");
    string temporary = path + ".tmp";
    File.WriteAllText(temporary, json);
    if (File.Exists(path)) File.Replace(temporary, path, path + ".bak");
    else File.Move(temporary, path);

    Debug.Log("Inventory saved.");
}

internal void RefreshInventory()
{
    SyncInventorySlotsFromItemList();
    if (inventory != null) inventory.UpdateInventoryUI();
    OnInventoryChanged?.Invoke();
}

    public void LoadInventory()
{
    string filePath = Path.Combine(Application.persistentDataPath, "inventory.json");

    itemList.Clear();
    var saveData = ReadInventory(filePath) ?? ReadInventory(filePath + ".bak");
    Blacksmith = saveData?.blacksmith ?? new BlacksmithSave();
    Blacksmith.level = Mathf.Max(1, Blacksmith.level);
    smithReceipt = saveData?.smithReceipt;
    if (saveData == null)
    {
        RefreshInventory();
        return;
    }

    foreach (InventoryItemSaveData itemData in saveData.items)
    {
        Item template = FindItemInMasterList(itemData.itemID);

        if (template == null)
        {
            Debug.LogWarning("Could not find item with ID: " + itemData.itemID);
            continue;
        }

        if (itemData.isEquipment && template is Equipment equipmentTemplate)
        {
            Equipment loadedEquipment = Instantiate(equipmentTemplate);

            loadedEquipment.LoadRolledData(
                itemData.uniqueInstanceId,
                itemData.attackBonus,
                itemData.defenseBonus,
                itemData.maxHealthBonus,
                itemData.maxEnergyBonus,
                itemData.speedBonus,
                itemData.progress
            );

            loadedEquipment.quantity = 1;
            itemList.Add(loadedEquipment);
        }
        else
        {
            Item loadedItem = Instantiate(template);
            loadedItem.quantity = Mathf.Max(1, itemData.quantity);
            itemList.Add(loadedItem);
        }
    }

    RecoverSmithReceipt();
    RefreshInventory();

    Debug.Log("Inventory loaded.");
}

    private static InventorySaveData ReadInventory(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            var data = JsonUtility.FromJson<InventorySaveData>(File.ReadAllText(path));
            if (data?.items != null) return data;
            Debug.LogWarning("The inventory file contains no item list: " + path);
        }
        catch (Exception exception) when (exception is IOException || exception is ArgumentException || exception is UnauthorizedAccessException)
        {
            Debug.LogWarning("Could not read inventory " + path + ": " + exception.Message);
        }
        return null;
    }
    [Serializable]
    class ItemContainer
    {
        public List<Item> Items;
    }

    public Item testItem;
    public void AddTestItem()
    {
        AddItem(testItem);
    }
    
    /// <summary>Return how many of this item the player has.</summary>
public int GetItemCount(int itemID)
{
    if (itemList == null)
        return 0;

    int total = 0;

    foreach (Item item in itemList)
    {
        if (item == null) continue;

        if (item.itemID == itemID)
            total += Mathf.Max(1, item.quantity);
    }

    return total;
}


    public Companion InstantiateSelectedCompanion(string heroID)
{
    if (!characterDataDictionary.TryGetValue(heroID, out var heroData) || !IsHeroAvailable(heroData)) return null;
    GameObject prefab = GetCharacterPrefab(heroID);

    if (prefab == null)
    {
        Debug.LogError("No prefab found for heroID: " + heroID);
        return null;
    }

    GameObject obj = Instantiate(prefab);
    Companion companion = obj.GetComponent<Companion>();

    if (companion == null)
    {
        Debug.LogError("Prefab does not have Companion component: " + heroID);
        Destroy(obj);
        return null;
    }

    if (companion.characterData != heroData)
        companion.SetCharacterData(heroData);
    companion.InitializeSkillsBasedOnLevel();

    return companion;
}

    private void CreateAndLoadCompanion(GameObject prefab, string heroID)
    {
        GameObject companionObject = Instantiate(prefab);
        Companion companion = companionObject.GetComponent<Companion>();
        if (companion != null)
        {
            companion.heroID = heroID;
            companion.LoadCharacterData(); // Load saved data or initialize with default values
            RegisterCompanion(companion);
        }
    }

    public void UnlockConnectedStages(Stage completedStage)
{
    if (completedStage == null)
    {
        Debug.LogWarning("Completed stage is null.");
        return;
    }

    bool unlockedAny = false;

    foreach (Stage connectedStage in completedStage.connectedStages)
    {
        if (connectedStage == null) continue;

        if (!UnlockedStageNames.Contains(connectedStage.stageID))
        {
            UnlockedStageNames.Add(connectedStage.stageID);
            unlockedAny = true;

            Debug.Log("Unlocked stage: " + connectedStage.stageID);
        }
    }

    if (unlockedAny)
    {
        SaveUnlockedStages();
    }
}

    private void SaveUnlockedStages()
{
    List<string> unlockedStagesList = new List<string>(UnlockedStageNames);
    string json = JsonUtility.ToJson(new StageList { Stages = unlockedStagesList });

    PlayerPrefs.SetString("UnlockedStages", json);
    PlayerPrefs.Save();

    Debug.Log("Unlocked stages saved: " + string.Join(", ", unlockedStagesList));
}

    private void LoadUnlockedStages()
{
    string json = PlayerPrefs.GetString("UnlockedStages", "");

    UnlockedStageNames.Clear();

    if (!string.IsNullOrEmpty(json))
    {
        StageList stageList = JsonUtility.FromJson<StageList>(json);

        if (stageList != null && stageList.Stages != null)
        {
            foreach (string stageID in stageList.Stages)
            {
                UnlockedStageNames.Add(stageID);
            }
        }
        if (UnlockedStageNames.Count == 0)
{
    UnlockedStageNames.Add("1.1");
    SaveUnlockedStages();
}
    }

    // Default first stage unlocked
    if (UnlockedStageNames.Count == 0)
    {
        UnlockedStageNames.Add("1.1"); // change this to your first stage ID
        SaveUnlockedStages();
    }
}

    public void ResetStagesOnBossDefeat()
    {
        // Clear all currently unlocked stages
        UnlockedStageNames.Clear();

        // Re-unlock the initial stage (assuming stage ID "0" is your initial stage ID)
        UnlockedStageNames.Add("0");

        // Optionally, force update UI or state of all stages if they are listening to changes
        // UpdateAllStagesState();

        // Save the updated stage unlocks
        SaveUnlockedStages();
    }

    [Serializable]
    private class StageList
    {
        public List<string> Stages;
    }

    //Testing method for deleting all saved data
    public void DeleteEverything()
    {
        // Delete data for each companion
        foreach (var companion in companions)
        {
            if (companion != null)
            {
                companion.DeleteCharacterData();
                companion.SaveCharacterData();
                Debug.Log("Deleted data for " + companion.name);
            }
        }

        // After individual deletions, clear all PlayerPrefs
        PlayerPrefs.DeleteAll();
        Debug.Log("All PlayerPrefs deleted");
        DeleteSavedInventory();
        PlayerData.Instance.ResetSteps();
        PlayerData.Instance.SavePlayerData();
    }

    public void DeleteSavedInventory()
    {
        string path = Path.Combine(Application.persistentDataPath, "inventory.json");
        File.Delete(path);
        File.Delete(path + ".bak");
        File.Delete(path + ".tmp");
        itemList.Clear();
        RefreshInventory();
    }

    // Method to add a companion to the list
    public void RegisterCompanion(Companion companion)
    {
        if (!companions.Contains(companion))
        {
            companions.Add(companion);
        }
    }

    public void UpdateCompanionExp(string heroID, int expGained)
    {
        foreach (var companion in companions)
        {
            if (companion.heroID == heroID)
            {
                companion.heroExp += expGained;
                companion.LevelUp(); // Check and apply level up if applicable
                companion.SaveCharacterData(); // Save updated data
            }
        }
    }

    /* removing stam

    public void UpdateCompanionStamina(string heroID)
    {
        foreach (var companion in companions)
        {
            if (companion.heroID == heroID && companion.stamina > 0)
            {
                companion.stamina -= 1;
                Debug.Log("Companion stamina: " + companion.stamina);
                RestoreHealthAndEnergyForCompanion(companion);
                companion.SaveCharacterData(); // Save updated data
            }
        }
    }
    */

    public void RestoreHealthAndEnergyForCompanion(Companion companion)
    {
       // companion.health = companion.maxHealth;
        //companion.energy = companion.maxEnergy;
    }

    public void RecoverCompanion()
    {
       // currentCompanion.health = currentCompanion.maxHealth;
        //currentCompanion.energy = currentCompanion.maxEnergy;
        currentCompanion.stamina = currentCompanion.maxStamina;
        Debug.Log("Current Companion " + currentCompanion);
        currentCompanion.SaveCharacterData();
    }

    private void IncrementCompanionStamina()
    {
        foreach (Companion companion in companions)
            if (companion.stamina < companion.maxStamina)
            {
                companion.stamina += 1;
            }
    }

    public void RecoverAllForSteps()
    {
        int stepsToUse = CalculateStepCostForResting();

        if (PlayerData.Instance.UseSteps(stepsToUse))
        {
            RecoverCompanion();
        }
        else
        {
            Debug.Log("not enough steps");
        }
    }

    public int CalculateStepCostForResting() //Later include modifiers for upgraded player buildings
    {
        int staminaToRecover = (currentCompanion.maxStamina - currentCompanion.stamina);
        int calculatedStepCost = (staminaToRecover * 200); //1000 steps for full recovery

        return calculatedStepCost;
    }

    // WILL BE PHASING THIS OUT ONCE REPLACED WITH SCRIPTABLE DATA OBJECTS
    public void SaveAllCompanionData()
    {
        foreach (var companion in companions)
        {
            companion?.SaveCharacterData();
            Debug.Log("In game manager saving: " + companion);
        }
    }
    public int GetBattleStepCost(StageData stage)
    {
        if (stage != null && stage.stepCost > 0) return stage.stepCost;
        return 200; // fallback default if unset
    }

    public bool TryPaySteps(int amount)
    {
        return amount == 0 || (PlayerData.Instance != null && PlayerData.Instance.UseSteps(amount));
    }


    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this)
        {
            foreach (var data in runtimeHeroData) if (data != null) Destroy(data);
            Instance = null;
        }
    }

    public Equipment GetItemForSlot(EquipmentType slotType)
    {
        // Loop through the itemList to find an equipment item that matches the slot type
        foreach (Item item in itemList)
        {
            if (item is Equipment equipment && equipment.equipmentType == slotType)
            {
                inventory.UpdateInventoryUI();
                return equipment;
            }
        }
        // If no matching item is found, return null
        return null;
    }


    //Map Nodes Management
    public Node currentNode; // The player's current node
    public List<Node> allNodes; // List of all nodes in the scene

    public int CalculateTravelCost(Node fromNode, Node toNode)
    {
        return Node.CalculateCost(fromNode, toNode);
    }

    public void OnNodeSelected(Node selectedNode)
    {
        if (selectedNode != null && selectedNode != currentNode)
        {
            int cost = CalculateTravelCost(currentNode, selectedNode);
            bool paymentConfirmed = PromptPayment(cost);

            if (paymentConfirmed)
            {
                MoveToNode(selectedNode);
            }
        }
    }

    private bool PromptPayment(int cost)
    {
        // Implement your payment prompt logic here
        // Example: Show a UI dialog asking for confirmation to pay the cost
        // Return true if the payment is confirmed, otherwise return false

        Debug.Log($"Prompting payment of {cost} units to move to the selected node.");
        // Simulate payment confirmation for the example
        return true; // Replace this with actual confirmation logic
    }

    
    

    public void MoveToNode(Node destinationNode)
    {
        // Move player to the destination node
        currentNode = destinationNode;
        transform.position = destinationNode.position; // Update the player's position
        Debug.Log($"Moved to {destinationNode.nodeName}");
    }

    //STAGE REWORK METHODS
    
    public StageData GetStageData(string stageID)
{
    if (string.IsNullOrEmpty(stageID)) return null;
    if (stageDictionary.TryGetValue(stageID, out var sd)) return sd;
    Debug.LogError($"[GetStageData] No StageData for id: {stageID}");
    return null;
}
public void ClearAllStageUnlockedFlags()
{
    foreach (var sd in allStagesData) sd.isUnlocked = false;
}
public void StartDungeonRun(string startingStageID)
{
    InDungeonRun = true;
    runUnlockedStageIDs.Clear();
    ClearAllStageUnlockedFlags();
    ClearRunLoot();


    var start = GetStageData(startingStageID);
    if (start == null) { Debug.LogError($"[Run] Missing StageData for {startingStageID}"); return; }

    currentStage = start;
    runUnlockedStageIDs.Add(start.stageID);
    start.isUnlocked = true;                     // for UI gating during this run
    CurrentBattleConfig = start.stageBattleConfig;

    Debug.Log($"[Run] Started at {start.stageID}");
    OnRunUnlocksChanged?.Invoke();
}

public void EndDungeonRun(bool success)
{
    if (success)
        CommitRunLootToInventory();
    else
        ClearRunLoot();

    InDungeonRun = false;
    runUnlockedStageIDs.Clear();
    ClearAllStageUnlockedFlags();
    currentStage = null;
    CurrentBattleConfig = null;

    Debug.Log($"[Run] Ended (success={success})");
    OnRunUnlocksChanged?.Invoke();
}

public void UnlockConnectedStagesForRun(StageData completedStage)
{
    if (!InDungeonRun) { Debug.LogWarning("[Run] Not in a run; unlock ignored."); return; }
    if (completedStage == null) { Debug.LogError("[Run] completedStage is null"); return; }

    var list = completedStage.connectedStageIDs;
    if (list == null || list.Count == 0)
    {
        Debug.LogWarning($"[Run] StageData {completedStage.stageID} has no connectedStageIDs.");
        return;
    }

    foreach (var nextId in list)
    {
        var next = GetStageData(nextId);
        if (next == null) { Debug.LogError($"[Run] Missing StageData for neighbor {nextId}"); continue; }

        if (runUnlockedStageIDs.Add(next.stageID))
        {
            next.isUnlocked = true; // UI flag for THIS RUN only
            Debug.Log($"[Run] Unlocked {next.stageID} from {completedStage.stageID}");
        }
    }

    OnRunUnlocksChanged?.Invoke();
}
public bool IsStageUnlockedForRun(string stageID)
{
    if (!InDungeonRun) return true; // outside a run, don't gate
    return runUnlockedStageIDs.Contains(stageID);
}

public bool IsStageUnlocked(string stageID)
{
    return UnlockedStageNames.Contains(stageID);
}

// GameManager.cs
public void EnterStageByID(string stageID)
{
    var next = GetStageData(stageID);
    if (next == null) return;

    // Auto-start or gate the run
    if (!InDungeonRun)
    {
        InDungeonRun = true;
        runUnlockedStageIDs.Clear();
        ClearAllStageUnlockedFlags();
        ClearRunLoot();

        runUnlockedStageIDs.Add(next.stageID);
        next.isUnlocked = true;
        Debug.Log($"[Run] Auto-started at {next.stageID}");
        OnRunUnlocksChanged?.Invoke();
    }
    else if (!runUnlockedStageIDs.Contains(next.stageID))
    {
        Debug.LogWarning($"[Run] Stage {stageID} is not unlocked yet.");
        return;
    }

    // Set current stage + config BEFORE switching scenes
    currentStage = next;
    CurrentBattleConfig = next.stageBattleConfig;

    Debug.Log($"[Nav] Loading battle scene SINGLE: {next.battleSceneName} (stage {next.stageID})");
    SceneManager.LoadScene(next.battleSceneName, LoadSceneMode.Single);
}


// GameManager.cs
private IEnumerator LoadBattleAdditive(string battleScene)
{
    var op = SceneManager.LoadSceneAsync(battleScene, LoadSceneMode.Additive);
    yield return op;

    var b = SceneManager.GetSceneByName(battleScene);
    SceneManager.SetActiveScene(b);

    // Turn OFF Town raycasters (your existing helper)
    SetUIRaycastsForScene("CharacterInfoPage", false);

    PromoteBattleCamera(b);       // <— new
    EnsureSingleEventSystem();    // <— new
}

private void PromoteBattleCamera(Scene battleScene)
{
    // Remove MainCamera tag from all other cameras
    foreach (var cam in Camera.allCameras)
        cam.tag = "Untagged";

    // Tag the first camera we find in the battle scene as MainCamera and bring it on top
    foreach (var root in battleScene.GetRootGameObjects())
    {
        var cam = root.GetComponentInChildren<Camera>(true);
        if (cam)
        {
            cam.tag = "MainCamera";
            cam.depth = 10;    // above Town camera
            cam.enabled = true;
            Debug.Log($"[BattleLoad] Promoted camera '{cam.name}' as MainCamera (scene {battleScene.name}).");
            break;
        }
    }
}


private void EnsureSingleEventSystem()
{
    var all = GameObject.FindObjectsOfType<EventSystem>(true);
    bool keptOne = false;
    foreach (var es in all)
    {
        bool enable = !keptOne;
        es.gameObject.SetActive(enable);
        if (enable) keptOne = true;
    }
    if (keptOne) return;

    // Create legacy module since you're on StandaloneInputModule
    new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
}

private void EnableOnlyEventSystemIn(Scene target)
{
    var all = GameObject.FindObjectsOfType<EventSystem>(true);
    bool anyEnabled = false;
    foreach (var es in all)
    {
        bool enable = es.gameObject.scene == target;
        es.gameObject.SetActive(enable);
        anyEnabled |= enable;
    }

    if (!anyEnabled)
    {
        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        SceneManager.MoveGameObjectToScene(go, target);
    }
}

public static void Show(CanvasGroup cg, bool show)
{
    cg.alpha = show ? 1 : 0;
    cg.interactable   = show;
    cg.blocksRaycasts = show;
}





public void GetNextStage(int nextIndex)
{
    if (currentStage == null)
    {
        Debug.LogError("[Nav] currentStage is null"); 
        return;
    }
    var list = currentStage.connectedStageIDs;
    if (list == null || nextIndex < 0 || nextIndex >= list.Count)
    {
        Debug.LogWarning("[Nav] Invalid stage transition index.");
        return;
    }

    string nextId = list[nextIndex];
    EnterStageByID(nextId); // <- this now handles auto-run start + gating
}

// GameManager.cs
public void SetUIRaycastsForScene(string sceneName, bool enable)
{
    for (int i = 0; i < SceneManager.sceneCount; i++)
    {
        var s = SceneManager.GetSceneAt(i);
        if (!s.IsValid() || s.name != sceneName) continue;

        foreach (var root in s.GetRootGameObjects())
        {
            foreach (var gr in root.GetComponentsInChildren<UnityEngine.UI.GraphicRaycaster>(true))
                gr.enabled = enable;

            foreach (var cg in root.GetComponentsInChildren<CanvasGroup>(true))
                cg.blocksRaycasts = enable;
        }
    }
}

private bool IsSceneLoaded(string sceneName)
{
    for (int i = 0; i < SceneManager.sceneCount; i++)
    {
        var s = SceneManager.GetSceneAt(i);
        if (s.IsValid() && s.isLoaded && s.name == sceneName) return true;
    }
    return false;
}

private BattleManager FindBattleManagerInScene(string sceneName)
{
    var scene = SceneManager.GetSceneByName(sceneName);
    if (!scene.IsValid() || !scene.isLoaded) return null;

    foreach (var root in scene.GetRootGameObjects())
    {
        var bm = root.GetComponentInChildren<BattleManager>(true);
        if (bm != null) return bm;
    }
    return null;
}


public void ReturnToTownFromBattle()
{
    SceneManager.LoadScene("CharacterInfoPage", LoadSceneMode.Single);
}


private IEnumerator ReturnTownRoutine()
{
    var battle = SceneManager.GetActiveScene();
    var town   = SceneManager.GetSceneByName("CharacterInfoPage");
    if (town.IsValid()) SceneManager.SetActiveScene(town);

    SetUIRaycastsForScene(town.name, true);
    SetCanvasGroupInteractable(town, true);   // <-- add this

    PromoteSceneCamera(town, 0);
    EnableOnlyEventSystemIn(town);

    Cursor.lockState = CursorLockMode.None;   // safety
    Cursor.visible   = true;
    Time.timeScale   = 1f;

    yield return SceneManager.UnloadSceneAsync(battle);
    Debug.Log("[BattleExit] Back in town.");
}


private void PromoteSceneCamera(Scene target, float depth)
{
    // clear MainCamera tag everywhere
    foreach (var cam in Camera.allCameras) cam.tag = "Untagged";

    // tag Town camera as MainCamera and enable it
    foreach (var root in target.GetRootGameObjects())
    {
        var cam = root.GetComponentInChildren<Camera>(true);
        if (!cam) continue;
        cam.tag = "MainCamera";
        cam.depth = depth;
        cam.enabled = true;
        Debug.Log($"[Camera] Promoted '{cam.name}' as MainCamera for scene {target.name}");
        break;
    }
}




private void SetCanvasGroupInteractable(Scene scene, bool enable)
{
    foreach (var root in scene.GetRootGameObjects())
    {
        foreach (var cg in root.GetComponentsInChildren<CanvasGroup>(true))
        {
            cg.interactable   = enable;  // <-- makes Buttons/etc. respond again
            cg.blocksRaycasts = enable;  // you already set this elsewhere; keep in sync here
        }
    }
}

public bool TryAddToInventory(int itemID, int amount = 1)
{
    Item template = FindItemInMasterList(itemID);

    if (template == null)
    {
        Debug.LogWarning("[GameManager] TryAddToInventory failed. No item with ID: " + itemID);
        return false;
    }

    AddItem(template, amount);
    return true;
}



public Item GetItemInInventorySlot(int slotIndex)
{
    if (itemList == null) return null;
    if (slotIndex < 0 || slotIndex >= itemList.Count) return null;

    return itemList[slotIndex];
}

public InventorySlotData GetInventorySlot(int index)
{
    SyncInventorySlotsFromItemList();

    if (index < 0 || index >= inventorySlots.Count)
        return null;

    return inventorySlots[index];
}

public bool TryAddToInventoryAtSlot(int itemID, int slotIndex, int amount = 1)
{
    // itemList is now the source of truth. Slot index is treated as a UI preference only.
    // For now, this adds normally and then mirrors the result to inventorySlots.
    Item template = FindItemInMasterList(itemID);

    if (template == null)
        return false;

    AddItem(template, amount);
    return true;
}

public bool TryRemoveFromInventorySlot(int slotIndex, int amount = 1)
{
    if (itemList == null) return false;
    if (slotIndex < 0 || slotIndex >= itemList.Count) return false;
    if (amount <= 0) return false;

    Item item = itemList[slotIndex];

    if (item == null)
        return false;

    if (item is Equipment)
    {
        itemList.RemoveAt(slotIndex);
    }
    else
    {
        if (item.quantity < amount)
            return false;

        item.quantity -= amount;

        if (item.quantity <= 0)
            itemList.RemoveAt(slotIndex);
    }

    SaveInventory();
    SyncInventorySlotsFromItemList();
    OnInventoryChanged?.Invoke();

    if (inventory != null)
        inventory.UpdateInventoryUI();

    return true;
}

private void EnsureInventorySlots()
{
    if (itemList == null)
        itemList = new List<Item>();

    SyncInventorySlotsFromItemList();
}

private void SyncInventorySlotsFromItemList()
{
    if (inventorySlots == null)
        inventorySlots = new List<InventorySlotData>();

    inventorySlots.Clear();

    if (itemList != null)
    {
        foreach (Item item in itemList)
        {
            InventorySlotData slot = new InventorySlotData();

            if (item != null)
                slot.Set(item.itemID, Mathf.Max(1, item.quantity));

            inventorySlots.Add(slot);
        }
    }

    while (inventorySlots.Count < maxInventorySlots)
        inventorySlots.Add(new InventorySlotData());
}

public void AddCharacterDataToParty(CharacterData characterData)
{
    if (!IsHeroAvailable(characterData)) return;

    if (currentPartyHeroIDs.Count >= 3)
    {
        Debug.Log("Party is full.");
        return;
    }

    if (currentPartyHeroIDs.Contains(characterData.heroID))
    {
        Debug.Log(characterData.heroID + " is already in the party.");
        return;
    }

    currentPartyHeroIDs.Add(characterData.heroID);
    SaveCurrentPartyIDs();

    Debug.Log("Added to party: " + characterData.heroID);
}

public void RemoveCharacterDataFromParty(CharacterData characterData)
{
    if (characterData == null) return;

    currentPartyHeroIDs.Remove(characterData.heroID);
    SaveCurrentPartyIDs();

    Debug.Log("Removed from party: " + characterData.heroID);
}

public void ClearCurrentPartyIDs()
{
    currentPartyHeroIDs.Clear();
    SaveCurrentPartyIDs();
}

public void SaveCurrentPartyIDs()
{
    string json = JsonUtility.ToJson(new SerializableStringList(currentPartyHeroIDs));
    PlayerPrefs.SetString("CurrentPartyHeroIDs", json);
    PlayerPrefs.Save();
}

public void LoadCurrentPartyIDs()
{
    string json = PlayerPrefs.GetString("CurrentPartyHeroIDs", "");
    SerializableStringList loaded = null;
    try
    {
        if (!string.IsNullOrEmpty(json)) loaded = JsonUtility.FromJson<SerializableStringList>(json);
    }
    catch (ArgumentException)
    {
        Debug.LogWarning("The saved active party could not be read. Using the Knight for this session.");
    }

    currentPartyHeroIDs = loaded?.items ?? new List<string>();
    FilterUnavailablePartyMembers();
    if (currentPartyHeroIDs.Count == 0 && knightData != null)
        currentPartyHeroIDs.Add(knightData.heroID);

    // Keep existing party records intact until the player explicitly edits the party.
    if (string.IsNullOrEmpty(json)) SaveCurrentPartyIDs();
}

[System.Serializable]
public class SerializableStringList
{
    public List<string> items;

    public SerializableStringList(List<string> items)
    {
        this.items = items;
    }
}

[System.Serializable]
private class InventorySaveData
{
    public List<InventoryItemSaveData> items = new List<InventoryItemSaveData>();
    public BlacksmithSave blacksmith;
    public SmithReceipt smithReceipt;
}

[System.Serializable]
private class InventoryItemSaveData
{
    public int itemID;
    public int quantity;

    public bool isEquipment;
    public string uniqueInstanceId;
    public EquipmentInstanceProgress progress;

    public int attackBonus;
    public int defenseBonus;
    public int maxHealthBonus;
    public int maxEnergyBonus;
    public int speedBonus;
}

}
