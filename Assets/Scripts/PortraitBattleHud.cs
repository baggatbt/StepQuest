using System;
using System.Collections.Generic;
using System.Linq;
using StepQuest.Adventure;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class PortraitBattleHud : IDisposable
{
    readonly BattleManager battle;
    readonly Camera arenaCamera;
    readonly RpgUi ui = new(1);
    readonly Canvas canvas;
    readonly RectTransform safe, orderRow, heroesRow, enemiesRow, skillRow, targetRow, worldMarks;
    readonly Image dock;
    readonly TMP_Text turnHeading, instruction, phase, feedback, encounterContext;
    readonly List<VitalCard> cards = new();
    readonly List<SkillCard> skills = new();
    readonly List<(Character actor, RectTransform pin, Image face, Button button)> markers = new();
    readonly List<Character> displayedOrder = new();
    Companion planner;
    Character resolvingActor;
    Skill selected;
    GameObject result;
    int rounds = -1;
    bool wasStarted, wasPlanning, showingTiming;
    float nextRefresh, clearFeedbackAt;

    public Transform SafeRoot => safe;
    internal Canvas Canvas => canvas;

    internal PortraitBattleHud(BattleManager battle, Camera camera)
    {
        this.battle = battle;
        arenaCamera = camera;
        var root = new GameObject("Portrait battle UI", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(battle.transform, false);
        canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(480, 854);
        scaler.matchWidthOrHeight = 0;

        var headerBackdrop = ui.HeaderBackdrop(root.transform);
        safe = RpgUi.Rect("Safe area", root.transform);
        safe.gameObject.AddComponent<RpgSafeWindow>().SetBounds(Vector2.zero, Vector2.one, headerBackdrop);
        var arena = RpgUi.Rect("Battlefield targets", safe);
        var tap = arena.gameObject.AddComponent<Image>();
        tap.color = Color.clear;
        arena.gameObject.AddComponent<BattlefieldTap>().Handler = TapBattlefield;
        worldMarks = RpgUi.Rect("Enemy markers", safe);

        var header = Surface("Encounter header", safe);
        Pin(header.rectTransform, true, 0, 72);
        var title = Label(header.rectTransform, battle.PortraitEncounterTitle, ui.Theme.headingSize, .035f, .35f, .72f, .94f, true);
        title.alignment = TextAlignmentOptions.MidlineLeft;
        encounterContext = Label(header.rectTransform, battle.PortraitEncounterContext, ui.Theme.secondarySize, .035f, .04f, .97f, .41f);
        encounterContext.alignment = TextAlignmentOptions.MidlineLeft;
        encounterContext.color = ui.Theme.muted;
        phase = Label(header.rectTransform, "", ui.Theme.secondarySize, .71f, .42f, .965f, .91f);
        phase.alignment = TextAlignmentOptions.MidlineRight;
        phase.color = ui.Theme.gold;

        enemiesRow = RpgUi.Rect("Enemy formation", safe);
        Pin(enemiesRow, true, 80, 70);
        orderRow = RpgUi.Rect("Action order", safe);
        Pin(orderRow, true, 155, 39);

        heroesRow = RpgUi.Rect("Hero formation", safe);
        Pin(heroesRow, false, 185, 79);
        dock = Surface("Battle controls", safe);
        Pin(dock.rectTransform, false, 6, 172);
        dock.raycastTarget = true;

        turnHeading = Label(dock.rectTransform, "", ui.Theme.headingSize, .035f, .72f, .97f, .97f);
        turnHeading.alignment = TextAlignmentOptions.MidlineLeft;
        instruction = Label(dock.rectTransform, "", ui.Theme.secondarySize, .035f, .52f, .97f, .75f);
        instruction.alignment = TextAlignmentOptions.MidlineLeft;
        instruction.color = ui.Theme.muted;

        skillRow = RpgUi.Rect("Skills", dock.transform);
        Place(skillRow, .03f, .06f, .97f, .52f);
        targetRow = RpgUi.Rect("Choose a target", dock.transform);
        Place(targetRow, .03f, .06f, .97f, .52f);
        feedback = Label(safe, "", ui.Theme.bodySize, 0, 0, 1, 1);
        Pin(feedback.rectTransform, false, 270, 33);
        feedback.color = ui.Theme.light;
        feedback.gameObject.SetActive(false);
        BuildFormation();
        RebuildActions();
        Tick(true);
    }

    void BuildFormation()
    {
        foreach (var actor in battle.enemies)
        {
            int index = cards.Count;
            var card = CreateVitals(enemiesRow, actor, index, battle.enemies.Count, true);
            if (battle.enemies.Count > 1)
            {
                var pin = RpgUi.Rect("Opponent " + Letter(index), worldMarks);
                pin.anchorMin = pin.anchorMax = new Vector2(.5f, .5f);
                pin.sizeDelta = new Vector2(50, 50);
                var hitArea = pin.gameObject.AddComponent<Image>();
                hitArea.color = Color.clear;
                var button = pin.gameObject.AddComponent<Button>();
                button.targetGraphic = hitArea;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => Target(actor));
                var face = Surface("Opponent letter", pin, true);
                Place(face.rectTransform, .17f, .20f, .83f, .80f);
                var label = Label(face.rectTransform, Letter(index), 20, 0, 0, 1, 1);
                label.color = ui.Theme.light;
                markers.Add((actor, pin, face, button));
            }
            cards.Add(card);
        }
        for (int i = 0; i < battle.playerParty.Count; i++)
            cards.Add(CreateVitals(heroesRow, battle.playerParty[i], i, battle.playerParty.Count, false));
    }

    internal void Tick(bool force = false)
    {
        if (result != null) return;
        var current = battle.CanPlanAction(battle.activePlayer) ? battle.activePlayer as Companion : null;
        bool planning = current != null;
        if (battle.isBattleStarted != wasStarted || current != planner || planning != wasPlanning)
        {
            wasStarted = battle.isBattleStarted;
            wasPlanning = planning;
            planner = current;
            selected = null;
            RebuildActions();
            if (battle.BattleCreature != null)
                encounterContext.text = battle.PortraitEncounterContext + "  ·  " + Display(battle.BattleCreature) + " assists";
            force = true;
        }
        var actor = battle.PortraitResolvingActor;
        if (resolvingActor != actor)
        {
            resolvingActor = actor;
            if (planner == null && actor != null)
            {
                turnHeading.text = battle.PortraitActorName(actor) + " acts";
                var target = actor.attackTarget != null ? actor.attackTarget.GetComponent<Character>() : null;
                instruction.text = target != null ? "Target: " + battle.PortraitActorName(target) : "Watch for the timing cue.";
            }
        }

        float now = Time.unscaledTime;
        if (force || now >= nextRefresh)
        {
            nextRefresh = now + .075f;
            if (force || rounds != battle.PortraitRound)
                phase.text = battle.isBattleStarted ? "Round " + Mathf.Max(1, battle.PortraitRound) : "";
            foreach (var card in cards) card.Refresh(battle, planner, selected != null);
            foreach (var (enemy, _, face, button) in markers)
            {
                bool targetable = planner != null && selected != null && enemy != null && enemy.health > 0;
                if (targetable == button.interactable) continue;
                button.interactable = targetable;
                button.targetGraphic.raycastTarget = targetable;
                ui.ApplyFrame(face, targetable ? ui.Surface : ui.Inset);
            }
            foreach (var skill in skills) skill.Refresh(planner);
            RefreshOrder(force);
            if (feedback.gameObject.activeSelf && now >= clearFeedbackAt) feedback.gameObject.SetActive(false);
        }
        if (markers.Count != 0) PositionMarkers();
    }

    void PositionMarkers()
    {
        if (arenaCamera == null) return;
        foreach (var (actor, pin, _, _) in markers)
        {
            bool visible = actor != null && actor.health > 0;
            if (visible)
            {
                Vector3 position = actor.transform.position;
                if (actor.spriteRenderer != null) position.y = actor.spriteRenderer.bounds.max.y + .14f;
                Vector3 view = arenaCamera.WorldToViewportPoint(position);
                Vector2 span = safe.anchorMax - safe.anchorMin;
                Vector2 local = ((Vector2)view - safe.anchorMin) / span;
                visible = view.z > 0 && local.x > 0 && local.x < 1 && local.y > 0 && local.y < 1;
                if (visible)
                {
                    pin.anchorMin = pin.anchorMax = local;
                    pin.anchoredPosition = Vector2.zero;
                }
            }
            if (pin.gameObject.activeSelf != visible) pin.gameObject.SetActive(visible);
        }
    }

    void RebuildActions()
    {
        Clear(skillRow);
        Clear(targetRow);
        skills.Clear();
        skillRow.gameObject.SetActive(true);
        targetRow.gameObject.SetActive(false);
        if (!wasStarted)
        {
            turnHeading.text = "Ready to battle";
            instruction.text = "Choose a skill, then select its target.";
            var start = Action(skillRow, "Start battle", battle.StartBattle, RpgButtonKind.Primary);
            Place((RectTransform)start.transform, 0, .05f, 1, .94f);
            return;
        }
        if (planner == null)
        {
            turnHeading.text = "Actions in motion";
            instruction.text = "Watch for a timing prompt.";
            return;
        }

        turnHeading.text = Display(planner) + "'s action";
        instruction.text = "Choose a skill";
        planner.InitializeSkillsBasedOnLevel();
        planner.ValidateEquippedSkills();
        var available = planner.characterData.equippedSkills.Select(planner.GetSkillInstance)
            .Where(skill => skill != null && skill.isActiveSkill).ToArray();
        for (int i = 0; i < available.Length; i++)
        {
            var skill = available[i];
            var button = Action(skillRow, skill.skillName, () => SelectSkill(skill));
            Split((RectTransform)button.transform, i, available.Length, 5);
            var image = button.GetComponent<Image>();
            var name = button.GetComponentInChildren<TMP_Text>();
            Place(name.rectTransform, .04f, .23f, .96f, .61f);
            name.fontSize = 16;
            name.enableAutoSizing = true;
            name.fontSizeMin = 13;
            name.fontSizeMax = 16;
            name.margin = Vector4.zero;
            name.overflowMode = TextOverflowModes.Ellipsis;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.alignment = TextAlignmentOptions.Center;
            if (skill.iconImage != null) Portrait(image.rectTransform, skill.iconImage, .36f, .59f, .64f, .97f);
            var mp = Label(image.rectTransform, "", 17, 0, .04f, 1, .26f);
            skills.Add(new SkillCard { button = button, cost = mp, skill = skill, ui = ui });
        }
    }

    void SelectSkill(Skill skill)
    {
        if (!battle.CanPlanAction(planner) || !planner.IsSkillReady(skill) || planner.energy < skill.energyCost) return;
        selected = skill;
        turnHeading.text = skill.skillName;
        var live = battle.enemies.Where(enemy => enemy != null && enemy.health > 0).ToArray();
        instruction.text = (live.Length == 1 ? "Use on " + Display(live[0]) : "Choose an enemy") +
            "   ·   " + skill.GetBattlePreviewText(planner).Split('\n').Last();
        skillRow.gameObject.SetActive(false);
        targetRow.gameObject.SetActive(true);
        Clear(targetRow);
        for (int i = 0; i < live.Length; i++)
        {
            var target = live[i];
            int slot = battle.enemies.IndexOf(target);
            string name = live.Length == 1 ? "Use skill" : Letter(slot) + "  " + Display(target);
            var button = Action(targetRow, name, () => Target(target), live.Length == 1 ? RpgButtonKind.Primary : RpgButtonKind.Secondary);
            Split((RectTransform)button.transform, i, live.Length + 1, 5);
        }
        var back = Action(targetRow, "Back", () =>
        {
            selected = null;
            RebuildActions();
            Tick(true);
        }, RpgButtonKind.Navigation);
        Split((RectTransform)back.transform, live.Length, live.Length + 1, 5);
        Tick(true);
    }

    internal void Target(Character enemy)
    {
        if (selected != null && battle.TryPlanPortraitAction(planner, selected, enemy))
        {
            selected = null;
            Tick(true);
        }
    }

    void TapBattlefield(PointerEventData data)
    {
        if (selected == null || arenaCamera == null || data.button != PointerEventData.InputButton.Left) return;
        var ray = arenaCamera.ScreenPointToRay(data.position);
        foreach (var hit in Physics2D.GetRayIntersectionAll(ray))
        {
            var enemy = hit.collider.GetComponentInParent<Enemy>();
            if (enemy != null && battle.enemies.Contains(enemy) && enemy.health > 0)
            {
                Target(enemy);
                return;
            }
        }
    }

    void RefreshOrder(bool force)
    {
        var current = battle.PortraitTurnOrder;
        int round = battle.PortraitRound;
        if (rounds == round && !force && displayedOrder.SequenceEqual(current)) return;
        rounds = round;
        displayedOrder.Clear();
        displayedOrder.AddRange(current);
        Clear(orderRow);
        if (current.Count == 0) return;
        for (int i = 0; i < current.Count; i++)
        {
            Character actor = current[i];
            if (actor == null) continue;
            var chip = Surface("Turn " + (i + 1) + " - " + Display(actor), orderRow, i != 0);
            Split(chip.rectTransform, i, current.Count, 4);
            Portrait(chip.rectTransform, ActorArt(actor), .14f, .08f, .55f, .94f);
            var number = Label(chip.rectTransform, (i + 1).ToString(), 15, .57f, 0, .91f, 1);
            number.color = actor is Enemy ? ui.Theme.hostile : ui.Theme.health;
        }
    }

    internal void SetTimingVisible(bool visible)
    {
        if (showingTiming == visible) return;
        showingTiming = visible;
        dock.gameObject.SetActive(!visible);
    }

    internal void Feedback(string text)
    {
        feedback.text = text;
        clearFeedbackAt = Time.unscaledTime + 1.15f;
        feedback.gameObject.SetActive(true);
    }

    internal void ResumeResult(string notice)
    {
        if (result == null) return;
        var text = result.GetComponentsInChildren<TMP_Text>().FirstOrDefault(label => label.name == "Result notice");
        if (text != null) { text.text = notice; text.gameObject.SetActive(true); }
    }

    internal void ShowResult(string title, string detail, string rewardLine, IEnumerable<string> rewards,
        string continueText, Action proceed, Action camp = null)
    {
        SetTimingVisible(false);
        dock.gameObject.SetActive(false);
        feedback.gameObject.SetActive(false);
        if (result != null) UnityEngine.Object.Destroy(result);
        var veil = RpgUi.Rect(title + " screen", safe);
        result = veil.gameObject;
        var shade = ui.Theme.ink;
        shade.a = .88f;
        veil.gameObject.AddComponent<Image>().color = shade;
        var sheet = Surface("Battle report", veil);
        Place(sheet.rectTransform, .055f, .185f, .945f, .815f);
        var scroll = RpgUi.Rect("Report viewport", sheet.transform);
        scroll.offsetMin = new Vector2(16, camp != null ? 128 : 76);
        scroll.offsetMax = new Vector2(-16, -15);
        scroll.gameObject.AddComponent<RectMask2D>();
        var hit = scroll.gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        var controller = scroll.gameObject.AddComponent<ScrollRect>();
        controller.viewport = scroll;
        controller.horizontal = false;
        controller.movementType = ScrollRect.MovementType.Clamped;
        var list = RpgUi.Rect("Report content", scroll);
        list.anchorMin = new Vector2(0, 1);
        list.anchorMax = Vector2.one;
        list.pivot = new Vector2(.5f, 1);
        list.sizeDelta = Vector2.zero;
        list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        ui.Stack(list, 5, 8);
        controller.content = list;
        var heading = ui.Text(list, title, ui.Theme.titleSize);
        ui.Height(heading, 53);
        heading.color = ui.Theme.gold;
        ui.Body(list, detail, ui.Theme.bodySize, ui.Theme.muted);
        if (!string.IsNullOrEmpty(rewardLine))
        {
            var rewardBanner = Surface("Reward totals", list, true);
            ui.Height(rewardBanner, 48);
            var line = Label(rewardBanner.rectTransform, rewardLine, 24, .03f, 0, .97f, 1);
            line.color = ui.Theme.light;
        }
        foreach (string line in rewards.Where(line => !string.IsNullOrWhiteSpace(line))) ui.Body(list, line, ui.Theme.secondarySize, ui.Theme.muted);
        if (!string.IsNullOrEmpty(rewardLine))
        {
            foreach (var hero in battle.playerParty.OfType<Companion>())
            {
                var row = ui.Panel(list, Display(hero) + " rank", true);
                ui.Height(row, 44);
                Portrait(row.rectTransform, ActorArt(hero), .025f, .11f, .17f, .89f);
                var rank = Label(row.rectTransform, Display(hero) + "   Lv " + hero.heroLevel, 18, .18f, 0, .98f, 1);
                rank.alignment = TextAlignmentOptions.MidlineLeft;
            }
        }
        var notice = ui.Body(list, "", 17, ui.Theme.warning);
        notice.name = "Result notice";
        notice.gameObject.SetActive(false);
        var primary = Action(sheet.rectTransform, continueText, proceed, RpgButtonKind.Primary);
        Pin((RectTransform)primary.transform, false, 9, 56);
        if (camp != null)
        {
            var secondary = Action(sheet.rectTransform, "Camp & supplies", camp, RpgButtonKind.Navigation);
            Pin((RectTransform)secondary.transform, false, 69, 46);
        }
    }

    internal static string Display(Character actor)
    {
        if (actor is Companion hero) return hero.heroID == Buffmage.HeroID ? "Buff Mage" : hero.heroID;
        if (actor is Enemy enemy && !string.IsNullOrWhiteSpace(enemy.enemyName)) return enemy.enemyName;
        if (actor is CreatureActor creature) return creature.Definition.displayName;
        return actor != null ? actor.name.Replace("(Clone)", "") : "";
    }

    static Sprite ActorArt(Character actor)
    {
        if (actor is Companion hero && hero.heroIcon != null) return hero.heroIcon;
        if (actor is Enemy enemy && enemy.enemyIcon != null) return enemy.enemyIcon;
        if (actor is CreatureActor creature) return creature.Portrait;
        return actor?.GetComponentInChildren<SpriteRenderer>()?.sprite;
    }

    static string Letter(int index) => ((char)('A' + index)).ToString();

    Image Surface(string name, Transform parent, bool inset = false)
    {
        var panel = ui.Panel(parent, name, inset);
        if (!inset) ui.ApplyFrame(panel, ui.Surface);
        panel.raycastTarget = false;
        return panel;
    }

    Button Action(Transform parent, string label, Action click, RpgButtonKind mode = RpgButtonKind.Secondary)
    {
        var button = ui.Button(parent, label, () => click(), mode);
        var text = button.GetComponentInChildren<TMP_Text>();
        text.margin = new Vector4(4, 2, 4, 2);
        return button;
    }

    TMP_Text Label(Transform parent, string value, float size, float x1, float y1, float x2, float y2, bool heading = false)
    {
        var text = heading ? ui.Text(parent, value, size) : ui.Body(parent, value, size);
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        Place(text.rectTransform, x1, y1, x2, y2);
        return text;
    }

    static void Portrait(Transform parent, Sprite sprite, float x1, float y1, float x2, float y2)
    {
        if (sprite == null) return;
        var rect = RpgUi.Rect("Portrait", parent);
        var icon = rect.gameObject.AddComponent<Image>();
        icon.sprite = sprite;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        Place(rect, x1, y1, x2, y2);
    }

    static void Pin(RectTransform rect, bool top, float offset, float height)
    {
        rect.anchorMin = new Vector2(.025f, top ? 1 : 0);
        rect.anchorMax = new Vector2(.975f, top ? 1 : 0);
        rect.offsetMin = new Vector2(0, top ? -offset - height : offset);
        rect.offsetMax = new Vector2(0, top ? -offset : offset + height);
    }

    static void Split(RectTransform rect, int index, int count, float gap)
    {
        Place(rect, (float)index / count, 0, (float)(index + 1) / count, 1);
        rect.offsetMin = new Vector2(index == 0 ? 0 : gap * .5f, 0);
        rect.offsetMax = new Vector2(index == count - 1 ? 0 : -gap * .5f, 0);
    }

    static void Place(RectTransform rect, float x1, float y1, float x2, float y2)
    {
        rect.anchorMin = new Vector2(x1, y1);
        rect.anchorMax = new Vector2(x2, y2);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    static void Clear(Transform root)
    {
        foreach (Transform child in root)
        {
            child.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(child.gameObject);
        }
    }

    public void Dispose()
    {
        if (canvas != null) UnityEngine.Object.Destroy(canvas.gameObject);
        ui.Dispose();
    }
}

public sealed class BattlefieldTap : MonoBehaviour, IPointerClickHandler
{
    internal Action<PointerEventData> Handler;
    public void OnPointerClick(PointerEventData eventData) => Handler?.Invoke(eventData);
}
