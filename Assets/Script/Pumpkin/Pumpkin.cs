using System;
using UnityEngine;

public class Pumpkin : MonoBehaviour
{
    [Header("State")]
    [SerializeField] private PumpkinState stats;

    [Header("Hit Effect")]
    [SerializeField] private GameObject hitEffectPrefab;
    [SerializeField] private Transform hitEffectPoint;

    [Header("Recovery Effect")]
    [SerializeField] private GameObject recoveryEffectPrefab;
    [SerializeField] private Transform recoveryEffectPoint;

    private bool warnedMissingHitEffectPrefab;
    private float currentHealth;
    private float recoveryTimeAccumulator;
    private bool isDead;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => stats != null ? stats.maxHealth : 0f;
    public bool IsDead => isDead;
    public event Action<float, float> HealthChanged;

    private void Awake()
    {
        if (hitEffectPoint == null)
            hitEffectPoint = transform.Find("HitEffectPoint");

        if (stats == null)
        {
            Debug.LogError("PumpkinStats가 연결되지 않았습니다.", this);
            return;
        }

        currentHealth = stats.maxHealth;
        isDead = false;
    }

    private void Update()
    {
        if (isDead || stats == null || stats.recovery <= 0f ||
            stats.recoveryIntervalSeconds <= 0f || currentHealth >= stats.maxHealth)
        {
            if (stats != null && currentHealth >= stats.maxHealth)
                recoveryTimeAccumulator = 0f;
            return;
        }

        recoveryTimeAccumulator += Time.deltaTime;
        while (recoveryTimeAccumulator >= stats.recoveryIntervalSeconds && currentHealth < stats.maxHealth)
        {
            recoveryTimeAccumulator -= stats.recoveryIntervalSeconds;
            Heal(stats.recovery);
        }

        if (currentHealth >= stats.maxHealth)
            recoveryTimeAccumulator = 0f;
    }

    public void TakeDamage(float damage)
    {
        if (isDead || stats == null || damage <= 0f)
            return;

        float finalDamage = Mathf.Max(0f, damage - stats.defense);
        currentHealth = Mathf.Max(0f, currentHealth - finalDamage);
        SpawnHitEffect();
        HealthChanged?.Invoke(currentHealth, MaxHealth);

        if (currentHealth <= 0f)
            Die();
    }

    public void Heal(float amount)
    {
        if (isDead || stats == null || amount <= 0f)
            return;

        float previousHealth = currentHealth;
        currentHealth = Mathf.Min(currentHealth + amount, stats.maxHealth);
        if (currentHealth <= previousHealth)
            return;

        SpawnRecoveryEffect();
        HealthChanged?.Invoke(currentHealth, MaxHealth);
    }

    private void SpawnHitEffect()
    {
        if (hitEffectPrefab == null)
        {
            if (!warnedMissingHitEffectPrefab)
            {
                Debug.LogWarning("Pumpkin 피격 이펙트가 지정되지 않았습니다. Inspector의 Hit Effect Prefab에 이펙트를 연결하세요.", this);
                warnedMissingHitEffectPrefab = true;
            }
            return;
        }

        if (hitEffectPoint == null)
            hitEffectPoint = transform.Find("HitEffectPoint");

        SpawnParticleEffect(hitEffectPrefab, hitEffectPoint);
    }

    private void SpawnRecoveryEffect()
    {
        if (recoveryEffectPrefab == null)
            return;

        if (recoveryEffectPoint == null)
            recoveryEffectPoint = transform.Find("RecoveryEffectPoint");

        SpawnParticleEffect(recoveryEffectPrefab, recoveryEffectPoint);
    }

    private void SpawnParticleEffect(GameObject prefab, Transform effectPoint)
    {
        Transform point = effectPoint != null ? effectPoint : transform;
        GameObject effect = Instantiate(prefab, point.position, point.rotation);
        ParticleSystem[] particleSystems = effect.GetComponentsInChildren<ParticleSystem>(true);
        float effectLifetime = 1f;

        foreach (ParticleSystem particleSystem in particleSystems)
        {
            ParticleSystem.MainModule main = particleSystem.main;
            float systemLifetime = main.startDelay.constantMax + main.duration + main.startLifetime.constantMax;
            effectLifetime = Mathf.Max(effectLifetime, systemLifetime);
            particleSystem.Play(true);
        }

        Destroy(effect, effectLifetime + 0.25f);
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;
        gameObject.SetActive(false);
        Debug.Log("호박 파괴!");
    }
}
