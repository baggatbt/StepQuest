using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using StepQuest.Adventure;

public class RunLootPanelUI : MonoBehaviour
{
    [Header("Panel")]
    public CanvasGroup cg;

    [Header("Header")]
    public TMP_Text titleText;

    [Header("List")]
    public Transform contentRoot;          // Content (VerticalLayoutGroup)
    public RunLootRowUI rowPrefab;         // prefab

    [Header("Buttons")]
    public Button continueButton;
    public Button leaveButton;

    // Keep references so we can destroy/rebuild cleanly
    readonly List<GameObject> _spawned = new();

    void Awake()
    {
        if (cg == null) cg = GetComponent<CanvasGroup>();
        HideImmediate();
    }

    void OnEnable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnRunLootChanged += Rebuild;
    }

    void OnDisable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnRunLootChanged -= Rebuild;
    }

    public void Show()
    {
        Rebuild();

        if (cg != null)
        {
            cg.alpha = 1f;
            cg.interactable = true;
            cg.blocksRaycasts = true;
        }

        gameObject.SetActive(true);
    }

    public void ShowHunt(HuntDefinition hunt, bool firstClear, bool rewardDelivered)
    {
        Show();
        if (rewardDelivered)
        {
            AddRow().Bind(hunt.material, hunt.materialQuantity);
            var creature = CreatureProgress.Find(hunt.Enemy?.enemyID);
            if (creature != null && hunt.familiarity > 0)
            {
                var familiarity = AddRow();
                familiarity.Bind(null, hunt.familiarity);
                if (familiarity.nameText != null) familiarity.nameText.text = creature.displayName + " familiarity";
            }
            if (!firstClear) return;
        }

        var notice = AddRow();
        notice.Bind(null, 0);
        if (notice.nameText != null)
            notice.nameText.text = rewardDelivered ? "First clear" : "Rewards pending";
        if (notice.countText != null) notice.countText.text = "";
        if (rewardDelivered && hunt.firstClearRecipe != null)
            AddNotice("Recipe unlocked · " + hunt.firstClearRecipe.recipeName);
        if (rewardDelivered && GameManager.Instance != null)
            foreach (var hero in GameManager.Instance.RecruitsForHunt(hunt.id)) AddNotice("Recruited " + hero);
    }

    private RunLootRowUI AddRow()
    {
        var row = Instantiate(rowPrefab, contentRoot);
        _spawned.Add(row.gameObject);
        return row;
    }

    public void ShowDungeon(DungeonDefinition dungeon, DungeonEncounter encounter, bool boss, bool firstClear, bool delivered)
    {
        Show();
        if (!delivered) { AddNotice("Rewards waiting to save"); return; }
        AddRow().Bind(encounter.material, encounter.materialQuantity);
        if (firstClear)
        {
            if (!string.IsNullOrEmpty(dungeon.recruitDisplayName)) AddNotice("Recruited " + dungeon.recruitDisplayName);
            if (dungeon.rewardRecipe != null) AddNotice("Recipe unlocked · " + dungeon.rewardRecipe.recipeName);
            if (HeroTraining.UnlocksSecondSlot(dungeon.id)) AddNotice("Second training slot unlocked");
        }
        else AddNotice(boss ? "Dungeon cleared" : "Checkpoint saved");
    }

    public void ShowDungeonNotice(string message)
    {
        Show();
        AddNotice(message);
    }

    private void AddNotice(string message)
    {
        var row = AddRow();
        row.Bind(null, 0);
        if (row.nameText != null) row.nameText.text = message;
        if (row.countText != null) row.countText.text = "";
    }

    public void Hide()
    {
        if (cg != null)
        {
            cg.alpha = 0f;
            cg.interactable = false;
            cg.blocksRaycasts = false;
        }
    }

    void HideImmediate()
    {
        gameObject.SetActive(true); // keep active so references exist
        Hide();
    }

    void Rebuild()
    {
        // clear old
        foreach (var row in _spawned)
        {
            if (row == null) continue;
            row.SetActive(false);
            Destroy(row);
        }
        _spawned.Clear();

        var gm = GameManager.Instance;
        if (gm == null || gm.currentRunLoot == null) return;

        // header summary (optional)
        int distinct = gm.currentRunLoot.items.Count;
        int totalCount = 0;
        foreach (var s in gm.currentRunLoot.items) totalCount += s.quantity;

        if (titleText)
            titleText.text = $"Unsecured Loot: {totalCount} items ({distinct} types)";

        // rows
        foreach (var stack in gm.currentRunLoot.items)
        {
            if (stack.item == null || stack.quantity <= 0) continue;

            AddRow().Bind(stack.item, stack.quantity);
        }

        // buttons
        if (continueButton)
        {
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(() =>
            {
                Hide(); // just close the panel and keep going
            });
        }

        if (leaveButton)
        {
            leaveButton.onClick.RemoveAllListeners();
            leaveButton.onClick.AddListener(() =>
            {
                // Bank loot & end run
                GameManager.Instance.EndDungeonRun(true);
                // If you also want to return to town here:
                GameManager.Instance.ReturnToTownFromBattle();
            });
        }
    }
}
