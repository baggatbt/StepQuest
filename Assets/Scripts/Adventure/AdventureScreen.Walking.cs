using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepQuest.Adventure
{
    public partial class AdventureScreen
    {
        const string FirstVisitKey = "StepQuest.WalkingGuideSeen.v1";
        TMP_Text walkingStatus, walkingBank;
        Button walkingPermission, walkingSettings;
        HuntDefinition FirstHunt => townHub?.hunts.FirstOrDefault(hunt => hunt != null);

        void ShowFirstVisitGuide()
        {
            if (FirstHunt == null || HuntProgress.IsCompleted(FirstHunt.id) || PlayerPrefs.GetInt(FirstVisitKey) != 0) return;
            PlayerPrefs.SetInt(FirstVisitKey, 1);
            PlayerPrefs.Save();
            ShowWalkGuide();
        }

        void ShowWalkGuide()
        {
            OpenPanel();
            Label("Walking", 32);
            walkingBank = ui.InfoRow(content, "STEP BANK", "", ui.Steps);
            Label("Walk with your phone to earn steps. Unspent steps carry over.", 23);
            walkingStatus = Label("", 22);
            walkingPermission = ui.Button(content, "Enable step tracking", () =>
                StepCounterController.Instance?.RequestWalkingPermission(RefreshWalkingDisplay), RpgButtonKind.Primary);
            walkingSettings = MakeButton(content, "Open Android settings", () =>
                StepCounterController.Instance?.OpenWalkingSettings());

            if (FirstHunt != null && !HuntProgress.IsCompleted(FirstHunt.id))
            {
                Label("Your first hunt", 27);
                Art(FirstHunt.Portrait, 104);
                Label("Spend " + FirstHunt.stepCost + " steps to hunt on " + FirstHunt.title + " with the Knight.", 23);
                ui.Button(content, "View " + FirstHunt.title, () => OpenAdventureMap(FirstHunt.id), RpgButtonKind.Primary);
            }
            else
            {
                Label("New steps also advance hero training, bonding, and every assigned farm.", 23);
                var next = townHub.dungeons.FirstOrDefault(dungeon => dungeon != null && !DungeonProgress.IsCompleted(dungeon.id));
                if (DungeonProgress.IsUnlocked(next))
                {
                    Label("Prepare for longer fights at the Blacksmith and Training Grounds.", 23);
                    MakeButton(content, "View " + next.title, () => OpenAdventureMap(next.id));
                }
                else
                {
                    var openingHunt = townHub.hunts.Find(hunt => hunt != null && hunt.id == next?.requiredHuntId);
                    if (openingHunt != null) Label("Clear " + openingHunt.title + " to reach " + next.title + ".", 23);
                    MakeButton(content, "Open adventure map", ShowAdventureMap);
                }
            }
            if (dialogue != null && AdventureProgress.State == StoryQuestState.Won)
                MakeButton(content, "Claim mayor's reward", OpenMayor);
            else if (dialogue != null && AdventureProgress.State == StoryQuestState.Accepted)
                MakeButton(content, "Continue the mayor's errand", OpenForest);
            MakeButton(content, "Back to village", Close);
            RefreshWalkingDisplay();
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused) RefreshWalkingDisplay();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) SaveMapPosition();
            else RefreshFarmingDisplay();
        }

        void RefreshWalkingDisplay()
        {
            if (walkingStatus == null) return;
            walkingBank.text = (PlayerData.Instance?.inGameSteps ?? 0).ToString("N0");
            var state = StepCounterController.Instance?.Status ?? WalkingStatus.Unavailable;
            walkingStatus.text = state switch
            {
                WalkingStatus.Counting => "Step tracking is on.",
                WalkingStatus.WaitingForReading => "Walk a few steps to start your phone's counter.",
                WalkingStatus.PermissionNeeded => "Allow Physical activity to use your phone's step counter.",
                _ => Application.isEditor ? "Step tracking runs on supported Android phones." : "This device's step counter is unavailable."
            };
            walkingPermission.gameObject.SetActive(state == WalkingStatus.PermissionNeeded);
            walkingSettings.gameObject.SetActive(state == WalkingStatus.PermissionNeeded);
        }

        void ResetWalkingDisplay()
        {
            walkingStatus = walkingBank = null;
            walkingPermission = walkingSettings = null;
        }
    }
}
