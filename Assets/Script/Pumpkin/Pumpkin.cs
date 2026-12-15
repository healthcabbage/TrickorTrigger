using System;
using System.Collections;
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

    [Header("체력 숫자 위치")]
    [SerializeField, Min(0f)] private float healthNumberSideGap = 0.35f;

    [Header("피격 플래시")]
    [SerializeField, Min(0.01f)] private float hitFlashDuration = 0.14f;
    [SerializeField, Range(0f, 1f)] private float hitFlashRedStrength = 0.4f;

    private bool warnedMissingHitEffectPrefab;
    private float currentHealth;
    private float recoveryTimeAccumulator;
    private bool isDead;
    private Coroutine hitFlashCoroutine;
    private Renderer[] pumpkinRenderers;
    private MaterialPropertyBlock[] originalPropertyBlocks;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int LegacyColorId = Shader.PropertyToID("_Color");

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

        float previousHealth = currentHealth;
        float finalDamage = Mathf.Max(0f, damage - stats.defense);
        currentHealth = Mathf.Max(0f, currentHealth - finalDamage);
        PlayHitFlash();
        SpawnHitEffect();
        float appliedDamage = previousHealth - currentHealth;
        if (appliedDamage > 0f)
            DamageNumberPopup.ShowDamage(appliedDamage, GetPopupWorldPosition());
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
        float recoveredHealth = currentHealth - previousHealth;
        if (recoveredHealth <= 0f)
            return;

        SpawnRecoveryEffect();
        DamageNumberPopup.ShowRecovery(recoveredHealth, GetPopupWorldPosition());
        HealthChanged?.Invoke(currentHealth, MaxHealth);
    }

    private Vector3 GetPopupWorldPosition()
    {
        Collider[] colliders = GetComponentsInChildren<Collider>();
        float top = transform.position.y + 1.5f;
        Vector3 horizontalCenter = transform.position;
        float sideRadius = 0f;
        bool foundCollider = false;
        Camera popupCamera = Camera.main;
        Vector3 sideDirection = popupCamera != null
            ? Vector3.ProjectOnPlane(popupCamera.transform.right, Vector3.up)
            : Vector3.ProjectOnPlane(transform.right, Vector3.up);
        if (sideDirection.sqrMagnitude < 0.001f)
            sideDirection = Vector3.right;
        sideDirection.Normalize();

        foreach (Collider pumpkinCollider in colliders)
        {
            if (pumpkinCollider == null || !pumpkinCollider.enabled)
                continue;

            Bounds bounds = pumpkinCollider.bounds;
            float colliderSideRadius = Mathf.Abs(sideDirection.x) * bounds.extents.x +
                                       Mathf.Abs(sideDirection.z) * bounds.extents.z;
            sideRadius = Mathf.Max(sideRadius, colliderSideRadius);
            if (!foundCollider || bounds.max.y > top)
            {
                top = bounds.max.y;
                horizontalCenter = bounds.center;
                foundCollider = true;
            }
        }

        float side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
        Vector3 sideOffset = sideDirection * side * (sideRadius + healthNumberSideGap);
        return new Vector3(horizontalCenter.x + sideOffset.x, top + 0.25f, horizontalCenter.z + sideOffset.z);
    }

    private void PlayHitFlash()
    {
        if (hitFlashCoroutine != null)
        {
            StopCoroutine(hitFlashCoroutine);
            RestoreOriginalPropertyBlocks();
        }

        hitFlashCoroutine = StartCoroutine(HitFlashRoutine());
    }

    private IEnumerator HitFlashRoutine()
    {
        if (pumpkinRenderers == null)
            pumpkinRenderers = GetComponentsInChildren<Renderer>(true);

        originalPropertyBlocks = new MaterialPropertyBlock[pumpkinRenderers.Length];
        Color redTint = Color.Lerp(Color.white, Color.red, hitFlashRedStrength);

        for (int i = 0; i < pumpkinRenderers.Length; i++)
        {
            Renderer pumpkinRenderer = pumpkinRenderers[i];
            if (pumpkinRenderer == null)
                continue;

            MaterialPropertyBlock originalBlock = new MaterialPropertyBlock();
            pumpkinRenderer.GetPropertyBlock(originalBlock);
            originalPropertyBlocks[i] = originalBlock;

            MaterialPropertyBlock flashBlock = new MaterialPropertyBlock();
            pumpkinRenderer.GetPropertyBlock(flashBlock);
            flashBlock.SetColor(BaseColorId, redTint);
            flashBlock.SetColor(LegacyColorId, redTint);
            pumpkinRenderer.SetPropertyBlock(flashBlock);
        }

        yield return new WaitForSecondsRealtime(hitFlashDuration);
        RestoreOriginalPropertyBlocks();
        hitFlashCoroutine = null;
    }

    private void RestoreOriginalPropertyBlocks()
    {
        if (pumpkinRenderers == null || originalPropertyBlocks == null)
            return;

        int count = Mathf.Min(pumpkinRenderers.Length, originalPropertyBlocks.Length);
        for (int i = 0; i < count; i++)
        {
            if (pumpkinRenderers[i] != null && originalPropertyBlocks[i] != null)
                pumpkinRenderers[i].SetPropertyBlock(originalPropertyBlocks[i]);
        }

        originalPropertyBlocks = null;
    }

    private void OnDisable()
    {
        if (hitFlashCoroutine != null)
        {
            StopCoroutine(hitFlashCoroutine);
            hitFlashCoroutine = null;
        }

        RestoreOriginalPropertyBlocks();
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
