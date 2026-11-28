using System.Collections;
using UnityEngine;


public class TimingManager : MonoBehaviour
{
    public static TimingManager Instance; // Singleton instance
    
    public GameObject timingWindowVisualAid; // Reference to the timing window visual aid GameObject
    public bool isTimingAid; //Used to turn on and off for testing
    [SerializeField, Min(0.25f)] float animationEventTimeout = 2f;
    [SerializeField, Range(.15f, .4f)] float minimumPortraitReactionSeconds = .23f;
    BattleManager battle;

    private void Start() => battle = FindFirstObjectByType<BattleManager>();

    private void Awake()
    {
        // Ensure only one instance of TimingManager exists
        if (Instance == null)
        {
            Instance = this;


            // Find timingWindowVisualAid GameObject by name if it hasn’t been assigned in the Inspector
            if (timingWindowVisualAid == null )
            {
                timingWindowVisualAid = GameObject.Find("timingWindowVisualAid");
                if (timingWindowVisualAid == null)
                {
                    Debug.LogWarning("timingWindowVisualAid GameObject not found in the scene.");
                }
            }
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // Method to handle timing and damage application per window
    public IEnumerator HandleTimingWindow(Character user, Character target, int baseDamage, System.Action<TimingEventResult> onDamageApplied)
    {
        if (user == null || target == null) yield break;
        bool defending = user is Enemy;
        string detail = battle == null ? "" : defending
            ? "Block for " + battle.PortraitActorName(target)
            : battle.PortraitActorName(user) + " attacks " + battle.PortraitActorName(target);
        var prompt = battle?.PreparePortraitReaction(detail);
        float deadline = Time.time + animationEventTimeout;
        var result = TimingEventResult.Miss;
        try
        {
            while (user != null && !user.isWindowOpen && !user.isAnimationDone && Time.time < deadline)
                yield return null;
            if (user == null || target == null) yield break;

            if (user.isWindowOpen)
            {
                prompt = battle?.OpenPortraitTiming(defending ? "Block now" : "Strike now", detail);
                ShowTimingAid();
                deadline = Time.time + animationEventTimeout;
                double readableUntil = Time.unscaledTimeAsDouble + minimumPortraitReactionSeconds;
                while (user != null && Time.time < deadline && (user.isWindowOpen ||
                    prompt != null && Time.unscaledTimeAsDouble < readableUntil))
                {
                    if (prompt != null && prompt.Control.Cancelled) break;
                    if (prompt == null ? user.CheckPlayerInput() : prompt.Control.PressCount > 0)
                    {
                        result = TimingEventResult.Good;
                        break;
                    }
                    yield return null;
                }
            }
        }
        finally
        {
            HideTimingAid();
            battle?.ClosePortraitTiming(prompt);
        }

        if (user == null || target == null) yield break;
        // An interrupted animation still deals the ordinary missed-timing hit.
        onDamageApplied(result);
        while (user != null && user.isWindowOpen && !user.isAnimationDone && Time.time < deadline)
            yield return null;
        if (user != null) user.isWindowOpen = false;
    }

    public IEnumerator WaitForAnimationEnd(Character user)
    {
        float deadline = Time.time + animationEventTimeout;
        while (user != null && !user.isAnimationDone && Time.time < deadline)
            yield return null;
        if (user != null) user.isWindowOpen = false;
    }

    public void ShowTimingAid()
    {
        if (timingWindowVisualAid != null && isTimingAid)
        {
            timingWindowVisualAid.SetActive(true);
        }
    }

    public void HideTimingAid()
    {
        if (timingWindowVisualAid != null && isTimingAid)
        {
            timingWindowVisualAid.SetActive(false);
        }
    }
}
