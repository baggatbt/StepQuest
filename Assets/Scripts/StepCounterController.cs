using System;
using UnityEngine;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

public enum WalkingStatus { Unavailable, PermissionNeeded, WaitingForReading, Counting }

public class StepCounterController : MonoBehaviour
{
    public static StepCounterController Instance { get; private set; }

#if UNITY_ANDROID
    private const string ActivityPermission = "android.permission.ACTIVITY_RECOGNITION";
    private AndroidJavaClass reader;
    private int boot = -1;
    private bool initializationFailed;
    private bool? hasCounter;
#endif

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) Destroy(this);
    }

#if UNITY_ANDROID
    private void Start()
    {
        if (Instance != this || Application.isEditor) return;
        if (Permission.HasUserAuthorizedPermission(ActivityPermission))
            StartCounting();
    }

    private void StartCounting()
    {
        if (reader != null || initializationFailed) return;
        try
        {
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            reader = new AndroidJavaClass("com.stepquest.steps.WalkingSensor");
            boot = reader.CallStatic<int>("start", activity);
        }
        catch (AndroidJavaException exception)
        {
            Debug.LogError("Could not start the Android step counter: " + exception.Message);
            reader?.Dispose();
            reader = null;
            initializationFailed = true;
        }
    }
#endif

    public WalkingStatus Status
    {
        get
        {
#if UNITY_ANDROID
            if (Application.isEditor || initializationFailed) return WalkingStatus.Unavailable;
            if (!Permission.HasUserAuthorizedPermission(ActivityPermission)) return WalkingStatus.PermissionNeeded;
            if (!HasCounter()) return WalkingStatus.Unavailable;
            return TryRead(out _, out _) ? WalkingStatus.Counting : WalkingStatus.WaitingForReading;
#else
            return WalkingStatus.Unavailable;
#endif
        }
    }

    public void RequestWalkingPermission(Action refresh)
    {
#if UNITY_ANDROID
        if (Status == WalkingStatus.PermissionNeeded)
        {
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => refresh?.Invoke();
            callbacks.PermissionDenied += _ => refresh?.Invoke();
            Permission.RequestUserPermission(ActivityPermission, callbacks);
        }
#endif
    }

    public void OpenWalkingSettings()
    {
#if UNITY_ANDROID
        if (Application.isEditor) return;
        try
        {
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            using var uriClass = new AndroidJavaClass("android.net.Uri");
            using var uri = uriClass.CallStatic<AndroidJavaObject>("parse", "package:" + activity.Call<string>("getPackageName"));
            using var intent = new AndroidJavaObject("android.content.Intent", "android.settings.APPLICATION_DETAILS_SETTINGS", uri);
            activity.Call("startActivity", intent);
        }
        catch (AndroidJavaException exception)
        {
            Debug.LogWarning("Could not open Android app settings: " + exception.Message);
        }
#endif
    }

#if UNITY_ANDROID
    private bool HasCounter()
    {
        if (hasCounter.HasValue) return hasCounter.Value;
        try
        {
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            using var sensor = new AndroidJavaClass("com.stepquest.steps.WalkingSensor");
            hasCounter = sensor.CallStatic<bool>("hasCounter", activity);
        }
        catch (AndroidJavaException exception)
        {
            Debug.LogWarning("Could not check Android step counter support: " + exception.Message);
            hasCounter = false;
        }
        return hasCounter.Value;
    }
#endif

    public bool TryRead(out int total, out int bootCount)
    {
        total = -1;
        bootCount = -1;
#if UNITY_ANDROID
        if (Application.isEditor || !Permission.HasUserAuthorizedPermission(ActivityPermission)) return false;
        // The permission dialog completes asynchronously, including when returning from Settings.
        StartCounting();
        if (reader == null) return false;
        total = reader.CallStatic<int>("read");
        bootCount = boot;
#endif
        return total >= 0;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
#if UNITY_ANDROID
        if (reader != null)
        {
            reader.CallStatic("stop");
            reader.Dispose();
        }
#endif
        Instance = null;
    }

    public void DebugAddSteps(int amount)
    {
#if UNITY_EDITOR
        PlayerData.Instance?.DebugAddSteps(amount);
#endif
    }
}
