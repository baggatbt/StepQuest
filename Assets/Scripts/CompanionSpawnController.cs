using System.Collections;
using System;
using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Linq;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using StepQuest.Adventure;

public class CompanionSpawnController : MonoBehaviour
{
    public GameObject companionPrefab;
    public Transform[] companionSpawnPoints;
    public Slider associatedHealthBarSlider;
    public Slider associatedEnergyBarSlider;
    public TextMeshProUGUI associatedHealthText;
    public TextMeshProUGUI associatedEnergyText;
    public Slider associatedHealthBarSlider2;
    public Slider associatedEnergyBarSlider2;
    public TextMeshProUGUI associatedHealthText2;
    public TextMeshProUGUI associatedEnergyText2;
    public GameObject heroHealthUI1;
    public GameObject heroHealthUI2;
    public BattleManager battleManager;
    public List<Character> activeCompanions = new List<Character>();

    private void Start()
    {
        var game = GameManager.Instance;
        if (game == null) return;
        IEnumerable<string> ids = DungeonProgress.InBattle ? DungeonProgress.BattleHeroIds :
            AdventureProgress.BattleHeroIds ?? game.currentPartyHeroIDs;
        int index = 0;
        foreach (string id in ids.Take(3))
        {
            var hero = game.InstantiateSelectedCompanion(id);
            if (hero == null) continue;
            if (DungeonProgress.InBattle) DungeonProgress.RestoreVitals(hero);
            SetupCompanions(hero, index++);
            hero.originalPosition = hero.transform.position;
            if (DungeonProgress.InBattle && hero.health <= 0)
            {
                hero.gameObject.SetActive(false);
                hero.enemyHealthUI?.SetActive(false);
            }
        }
    }

    public void SetupCompanion(Character companionCharacter, int index)
    {
        if (index < 0 || index >= 3 || companionSpawnPoints.Length < 2) return;
        var existing = companionCharacter is Companion hero
            ? activeCompanions.OfType<Companion>().FirstOrDefault(other => other.heroID == hero.heroID)
            : null;
        if (existing != null && existing != companionCharacter) RemoveCompanion(existing);

        var anchor = companionSpawnPoints[Math.Min(index, companionSpawnPoints.Length - 1)];
        if (!anchor.gameObject.activeSelf) anchor.gameObject.SetActive(true);
        var position = anchor.position;
        if (index == 2 && companionSpawnPoints.Length == 2)
            position = (companionSpawnPoints[0].position + companionSpawnPoints[1].position) * .5f + Vector3.left * 1.2f;
        companionCharacter.transform.SetPositionAndRotation(position, anchor.rotation);

        if (index == 0)
            SetupBars(companionCharacter, associatedHealthBarSlider, associatedEnergyBarSlider,
                associatedHealthText, associatedEnergyText, heroHealthUI1);
        else if (index == 1)
            SetupBars(companionCharacter, associatedHealthBarSlider2, associatedEnergyBarSlider2,
                associatedHealthText2, associatedEnergyText2, heroHealthUI2);
        else
            SetupThirdBars(companionCharacter);

        activeCompanions.Add(companionCharacter);
        companionCharacter.isSelected = true;
    }

    void SetupThirdBars(Character hero)
    {
        var clone = Instantiate(heroHealthUI2, heroHealthUI2.transform.parent);
        clone.name = "Third hero vitals";
        var third = (RectTransform)clone.transform;
        var first = (RectTransform)heroHealthUI1.transform;
        var second = (RectTransform)heroHealthUI2.transform;
        third.anchoredPosition = (first.anchoredPosition + second.anchoredPosition) * .5f;
        SetupBars(hero, CloneReference(associatedHealthBarSlider2), CloneReference(associatedEnergyBarSlider2),
            CloneReference(associatedHealthText2), CloneReference(associatedEnergyText2), clone);

        T CloneReference<T>(T original) where T : Component
        {
            var address = new Stack<int>();
            for (var current = original.transform; current != heroHealthUI2.transform; current = current.parent)
                address.Push(current.GetSiblingIndex());
            Transform copy = clone.transform;
            foreach (int child in address) copy = copy.GetChild(child);
            return copy.GetComponent<T>();
        }
    }

    private void SetupBars(Character character, Slider healthBar, Slider energyBar, TextMeshProUGUI healthText, TextMeshProUGUI energyText, GameObject heroHealthUI)
{
    heroHealthUI.SetActive(true);

    character.healthText = healthText;
    healthBar.maxValue = character.maxHealth;
    healthBar.value = character.health;
    character.healthBar = healthBar;
    healthText.text = character.health.ToString();

    character.energyText = energyText;
    energyBar.maxValue = character.maxEnergy;
    energyBar.value = character.energy;
    character.energyBar = energyBar;
    energyText.text = character.energy.ToString();

    character.enemyHealthUI = heroHealthUI;

    // Position the health UI based on the sprite bounds
   // PositionHealthUIAboveCharacter(heroHealthUI, character);
}

private void PositionHealthUIAboveCharacter(GameObject heroHealthUI, Character character)
{
    SpriteRenderer spriteRenderer = character.GetComponent<SpriteRenderer>();
    if (spriteRenderer != null)
    {
        // Get the sprite bounds and calculate the offset
        float spriteHeight = spriteRenderer.bounds.size.y;
        Vector3 offset = new Vector3(0, spriteHeight + 0.5f, 0); // Add extra offset above the character if needed

        // Set the health UI position above the character
        heroHealthUI.transform.position = character.transform.position + offset;
    }
    else
    {
        Debug.LogWarning("Character does not have a SpriteRenderer component.");
    }
}



    public void RemoveCompanion(Character companionCharacter)
    {
        if (activeCompanions.Remove(companionCharacter))
        {
            companionCharacter.isSelected = false;
            DisableHeroUI(companionCharacter);

            if (battleManager.playerParty.Contains(companionCharacter))
            {
                battleManager.playerParty.Remove(companionCharacter);
            }

            Destroy(companionCharacter.gameObject);
        }
    }

    public void CreateHeroSelectionUI()
    {
        foreach (Transform child in battleManager.heroSelectionPanel.transform)
        {
            Destroy(child.gameObject);
        }

        foreach (Companion companion in GameManager.Instance.companions)
        {
            GameObject buttonObj = Instantiate(battleManager.heroButtonPrefab, battleManager.heroSelectionPanel.transform);
            buttonObj.GetComponentInChildren<TextMeshProUGUI>().text = companion.heroID;

            Companion localCompanion = companion;
            buttonObj.GetComponent<Button>().onClick.AddListener(() => OnHeroSelected(localCompanion));
        }

        battleManager.battleStartButton.SetActive(true);
    }

    private int selectedCompanionCount = 0;

   public void OnHeroSelected(Companion selectedCompanion)
{
    if (selectedCompanion.isSelected)
    {
        RemoveCompanionFromGame(selectedCompanion);
        selectedCompanion.isSelected = false;
        selectedCompanionCount--;
    }
    else
    {
        Character instantiatedCompanion = GameManager.Instance.InstantiateSelectedCompanion(selectedCompanion.heroID);
        Companion companion = instantiatedCompanion as Companion;
        if (instantiatedCompanion != null)
        {
            companion.SetCharacterData(selectedCompanion.characterData);
            companion.InitializeSkillsBasedOnLevel();
            SetupCompanion(instantiatedCompanion, selectedCompanionCount);
            AssignCompanion(instantiatedCompanion);
            EnableHeroUI(instantiatedCompanion);
            selectedCompanion.InitializeSkillsBasedOnLevel();
            selectedCompanion.isSelected = true;
            Debug.Log($"Companion {selectedCompanion} added at index {selectedCompanionCount}.");
        }
        else
        {
            Debug.LogError("Failed to instantiate companion.");
        }
    }
}


    private void AssignCompanion(Character companion)
    {
        if (selectedCompanionCount == 0)
        {
            battleManager.companion1 = companion;
        }
        else if (selectedCompanionCount == 1)
        {
            battleManager.companion2 = companion;
        }

        selectedCompanionCount++;
    }

    private void SetupCompanions(Character selectedCompanion, int index)
    {
        SetupCompanion(selectedCompanion, index);
        battleManager.playerParty.Add(selectedCompanion);
    }

    public void EnableHeroUI(Character selectedCompanion)
    {
        selectedCompanion.healthBar.gameObject.SetActive(true);
        selectedCompanion.energyBar.gameObject.SetActive(true);
    }

    public void DisableHeroUI(Character selectedCompanion)
    {
        selectedCompanion.healthBar.gameObject.SetActive(false);
        selectedCompanion.energyBar.gameObject.SetActive(false);
    }

    private void RemoveCompanionFromGame(Companion companion)
    {
        var characterToRemove = activeCompanions.FirstOrDefault(c => c.characterIDNumber == companion.characterIDNumber);
        if (characterToRemove != null)
        {
            RemoveCompanion(characterToRemove);
        }
    }
}
