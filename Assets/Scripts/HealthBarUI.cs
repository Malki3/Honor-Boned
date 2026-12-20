using UnityEngine;
using UnityEngine.UI;

// Health bar with a delayed damage trail. Listens to PlayerHealth.OnHealthChanged || 피해 잔상이 있는 체력바. PlayerHealth.OnHealthChanged 알림을 받아서 표시만 함
// fill = current health (drops at once), trail = light bar that waits, then follows || fill = 현재 체력 (바로 줄어듦), trail = 잠깐 기다렸다 따라 줄어드는 밝은 막대
public class HealthBarUI : MonoBehaviour
{
    public PlayerHealth health;
    public Image fill;
    public Image trail;

    [Tooltip("Seconds the trail waits after a hit || 맞은 뒤 잔상이 기다리는 시간(초)")]
    public float trailDelay = 0.4f;

    [Tooltip("How fast the trail catches up (bar fraction per second) || 잔상이 따라 줄어드는 속도 (초당 막대 비율)")]
    public float trailSpeed = 0.8f;

    private float target = 1f;
    private float holdUntil;

    void Start()
    {
        if (health == null)
        {
            return;
        }
        health.OnHealthChanged += OnHealthChanged;
        SetValue(health.CurrentHealth, health.maxHealth, true);
    }

    void OnDestroy()
    {
        if (health != null)
        {
            health.OnHealthChanged -= OnHealthChanged;
        }
    }

    void OnHealthChanged(int current, int max)
    {
        SetValue(current, max, false);
    }

    void SetValue(int current, int max, bool instant)
    {
        target = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
        fill.fillAmount = target;

        // Reset or heal: no trail || 리셋/회복: 잔상 없음
        if (instant || target >= trail.fillAmount)
        {
            trail.fillAmount = target;
            return;
        }

        // Each new hit restarts the wait, so combos keep the trail || 새로 맞을 때마다 대기 시간을 다시 시작해서 연타 동안 잔상이 유지됨
        holdUntil = Time.time + trailDelay;
    }

    void Update()
    {
        if (trail.fillAmount > target && Time.time >= holdUntil)
        {
            trail.fillAmount = Mathf.MoveTowards(trail.fillAmount, target, trailSpeed * Time.deltaTime);
        }
    }
}
