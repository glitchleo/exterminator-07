using System.Collections;
using UnityEngine;

public class HitstopManager : MonoBehaviour
{
    public static HitstopManager Instance { get; private set; }

    public bool IsFrozen { get; private set; }

    private float _stopEndTime;
    private float _preFreezeTimeScale = 1f;
    private Coroutine _hitstopRoutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDisable()
    {
        RestoreTimeScale();
    }

    private void OnDestroy()
    {
        RestoreTimeScale();
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void TriggerHitstop(float duration)
    {
        if (duration <= 0f)
            return;

        // Do not interfere if a Pause menu or cutscene already froze time
        if (!IsFrozen && Mathf.Approximately(Time.timeScale, 0f))
            return;

        float targetEndTime = Time.unscaledTime + duration;
        _stopEndTime = Mathf.Max(_stopEndTime, targetEndTime);

        if (!IsFrozen)
        {
            _preFreezeTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            IsFrozen = true;
            _hitstopRoutine = StartCoroutine(HitstopRoutine());
        }
    }

    private IEnumerator HitstopRoutine()
    {
        while (Time.unscaledTime < _stopEndTime)
        {
            yield return null;
        }

        RestoreTimeScale();
    }

    private void RestoreTimeScale()
    {
        if (_hitstopRoutine != null)
        {
            StopCoroutine(_hitstopRoutine);
            _hitstopRoutine = null;
        }

        if (IsFrozen)
        {
            Time.timeScale = _preFreezeTimeScale;
            IsFrozen = false;
        }
    }
}