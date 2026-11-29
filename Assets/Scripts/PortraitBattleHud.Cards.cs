using TMPro;
using UnityEngine;
using UnityEngine.UI;
using StepQuest.Adventure;

public sealed partial class PortraitBattleHud
{
    VitalCard CreateVitals(Transform parent, Character actor, int index, int count, bool enemy)
    {
        var face = Surface(Display(actor) + " vitals", parent, true);
        Split(face.rectTransform, index, count, 5);
        var portrait = RpgUi.Rect("Portrait frame", face.transform);
        Place(portrait, .05f, .18f, count == 1 ? .16f : .34f, .89f);
        Portrait(portrait, ActorArt(actor), .03f, .03f, .97f, .98f);
        float left = count == 1 ? .19f : .37f;
        var title = Label(face.rectTransform, Display(actor), 20, left, .64f, .98f, .96f);
        title.alignment = TextAlignmentOptions.MidlineLeft;
        var health = Label(face.rectTransform, "", 17, left, .38f, .94f, .66f);
        health.alignment = TextAlignmentOptions.MidlineLeft;
        var healthFill = Meter(face.transform, left, .37f, .93f, .43f);
        var energy = Label(face.rectTransform, "", 17, left, .085f, .94f, .37f);
        energy.alignment = TextAlignmentOptions.MidlineLeft;
        var energyFill = Meter(face.transform, left, .065f, .93f, .12f);
        Button target = null;
        if (enemy)
        {
            target = face.gameObject.AddComponent<Button>();
            target.targetGraphic = face;
            target.transition = Selectable.Transition.None;
            target.onClick.AddListener(() => Target(actor));
            face.raycastTarget = true;
            if (count > 1)
            {
                var letter = Label(face.rectTransform, Letter(index), 18, .07f, .05f, .28f, .30f);
                letter.color = ui.Theme.hostile;
                energyFill.gameObject.SetActive(false);
            }
        }

        return new VitalCard
        {
            actor = actor, face = face, art = portrait, health = health, healthFill = healthFill,
            energy = energy, energyFill = energyFill, target = target, enemy = enemy, ui = ui
        };
    }

    Image Meter(Transform parent, float left, float bottom, float right, float top)
    {
        var track = RpgUi.Rect("Meter", parent);
        Place(track, left, bottom, right, top);
        var background = track.gameObject.AddComponent<Image>();
        background.color = ui.Theme.window;
        background.raycastTarget = false;
        var fill = RpgUi.Rect("Meter fill", track).gameObject.AddComponent<Image>();
        fill.raycastTarget = false;
        return fill;
    }

    sealed class VitalCard
    {
        public Character actor;
        public Image face, healthFill, energyFill;
        public RectTransform art;
        public TMP_Text health, energy;
        public bool enemy;
        public Button target;
        public RpgUi ui;
        int lastHealth = -1, lastMaxHealth = -1, lastEnergy = -1, lastMaxEnergy = -1, lastState = -1;
        int lastPlans = -1;

        public void Refresh(BattleManager battle, Companion planner, bool targeting)
        {
            if (actor == null) return;
            bool alive = actor.health > 0;
            int state = !alive ? 0 : actor == planner || actor == battle.PortraitResolvingActor ? 2 :
                enemy && targeting ? 3 : 1;
            if (state != lastState)
            {
                lastState = state;
                ui.ApplyFrame(face, state >= 2 ? ui.Surface : ui.Inset);
                face.color = state == 0 ? new Color(.62f, .62f, .62f, 1) :
                    state == 3 ? new Color(1, .88f, .76f, 1) : Color.white;
                art.gameObject.SetActive(alive);
                if (target != null) target.interactable = state == 3;
            }
            if (lastHealth != actor.health || lastMaxHealth != actor.maxHealth)
            {
                lastHealth = actor.health;
                lastMaxHealth = actor.maxHealth;
                health.text = alive ? "HP " + actor.health + "/" + actor.maxHealth : "Down";
                health.color = alive ? ui.Theme.light : ui.Theme.muted;
                bool danger = enemy || actor.health * 3 <= actor.maxHealth;
                Fill(healthFill, actor.health, actor.maxHealth, danger ? ui.EnemyHealthFill : ui.HealthFill,
                    danger ? ui.Theme.hostile : ui.Theme.health);
            }
            if ((lastEnergy != actor.energy || lastMaxEnergy != actor.maxEnergy) && energyFill.gameObject.activeSelf)
            {
                lastEnergy = actor.energy;
                lastMaxEnergy = actor.maxEnergy;
                energy.text = "MP " + actor.energy + "/" + actor.maxEnergy;
                energy.color = ui.Theme.energy;
                Fill(energyFill, actor.energy, actor.maxEnergy, ui.EnergyFill, ui.Theme.energy);
            }
            if (enemy && !energyFill.gameObject.activeSelf)
            {
                int plans = battle.PortraitPlansAgainst(actor);
                if (plans == lastPlans) return;
                lastPlans = plans;
                energy.text = plans > 0 ? plans + " queued" : "Lv " + actor.level;
                energy.color = plans > 0 ? ui.Theme.gold : ui.Theme.muted;
            }
        }

        static void Fill(Image meter, int value, int maximum, Sprite sprite, Color fallback)
        {
            meter.sprite = sprite;
            meter.color = sprite == null ? fallback : Color.white;
            meter.rectTransform.anchorMax = new Vector2(maximum <= 0 ? 0 : Mathf.Clamp01((float)value / maximum), 1);
        }
    }

    sealed class SkillCard
    {
        public Button button;
        public TMP_Text cost;
        public Skill skill;
        public RpgUi ui;
        int lastCostState = int.MinValue;

        public void Refresh(Companion hero)
        {
            if (hero == null) return;
            int remaining = hero.SkillCooldownRemaining(skill.Type);
            int state = remaining > 0 ? remaining : hero.energy < skill.energyCost ? -1 : 0;
            if (state == lastCostState) return;
            lastCostState = state;
            button.interactable = state == 0;
            cost.text = state > 0 ? "Ready in " + remaining : state < 0 ? "Low MP" :
                skill.energyCost > 0 ? skill.energyCost + " MP" : "Free";
            cost.color = state == 0 ? ui.Theme.light : ui.Theme.warning;
        }
    }
}
