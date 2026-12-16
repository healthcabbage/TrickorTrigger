using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Places a temporary slow field at the player's current position.</summary>
public sealed class PlayerSlowFieldSkill : PlayerSkill
{
    [Header("둔화 장판 설정")]
    [SerializeField] private SlowFieldSkillData skillData;
    [SerializeField, Min(0.1f)] private float radius = 4f;
    [SerializeField, Range(0f, 1f), Tooltip("몬스터가 유지할 이동 속도 비율입니다. 0.5는 이동 속도 50% 감소입니다.")]
    private float movementSpeedMultiplier = 0.5f;
    [SerializeField] private Key activationKey = Key.Q;
    [SerializeField] private LayerMask monsterLayers = Physics.AllLayers;
    [SerializeField, Min(1)] private int colliderBufferSize = 128;

    [Header("장판 표시")]
    [SerializeField] private GameObject fieldVisualPrefab;
    [SerializeField] private Color fieldColor = new Color(0.35f, 0.7f, 1f, 0.8f);
    [SerializeField, Min(0.005f)] private float ringWidth = 0.05f;
    [SerializeField, Min(3)] private int ringSegments = 64;
    [SerializeField] private float visualHeight = 0.04f;

    private Collider[] colliderBuffer;
    private readonly HashSet<BaseMonster> affectedMonsters = new HashSet<BaseMonster>();
    private readonly HashSet<BaseMonster> currentMonsters = new HashSet<BaseMonster>();
    private GameObject fieldVisualInstance;
    private Material ringMaterial;
    private Vector3 fieldCenter;
    private float remainingDuration;
    private float cooldownRemaining;

    public bool IsFieldActive => remainingDuration > 0f;
    public float RemainingDuration => remainingDuration;
    public float CooldownRemaining => cooldownRemaining;
    public bool CanActivate => IsUnlocked && cooldownRemaining <= 0f && Time.timeScale > 0f;
    public float CooldownProgress => skillData == null || skillData.CooldownSeconds <= 0f
        ? 1f
        : 1f - Mathf.Clamp01(cooldownRemaining / skillData.CooldownSeconds);

    protected override void Awake()
    {
        base.Awake();
        colliderBuffer = new Collider[Mathf.Max(1, colliderBufferSize)];
    }

    private void Update()
    {
        if (!IsUnlocked)
            return;

        cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.deltaTime);

        if (WasActivationPressed())
            ActivateField();

        if (!IsFieldActive)
            return;

        remainingDuration -= Time.deltaTime;
        if (remainingDuration <= 0f)
            StopField();
    }

    private void FixedUpdate()
    {
        if (!IsFieldActive)
            return;

        int hitCount = Physics.OverlapSphereNonAlloc(
            fieldCenter,
            radius,
            colliderBuffer,
            monsterLayers,
            QueryTriggerInteraction.Collide);

        currentMonsters.Clear();
        for (int i = 0; i < hitCount; i++)
        {
            Collider hit = colliderBuffer[i];
            colliderBuffer[i] = null;
            if (hit == null)
                continue;

            BaseMonster monster = hit.GetComponentInParent<BaseMonster>();
            if (monster == null || monster.IsDead)
                continue;

            Vector3 offset = monster.transform.position - fieldCenter;
            offset.y = 0f;
            if (offset.sqrMagnitude > radius * radius)
                continue;

            monster.SetSkillMovementSpeedMultiplier(movementSpeedMultiplier);
            currentMonsters.Add(monster);
        }

        foreach (BaseMonster previousMonster in affectedMonsters)
        {
            if (previousMonster != null && !currentMonsters.Contains(previousMonster))
                previousMonster.SetSkillMovementSpeedMultiplier(1f);
        }

        affectedMonsters.Clear();
        foreach (BaseMonster monster in currentMonsters)
            affectedMonsters.Add(monster);
    }

    public void ActivateField()
    {
        if (!CanActivate || skillData == null || skillData.Duration <= 0f || skillData.CooldownSeconds <= 0f)
            return;

        ClearAffectedMonsters();
        fieldCenter = transform.position;
        remainingDuration = skillData.Duration;
        cooldownRemaining = skillData.CooldownSeconds;
        CreateFieldVisual();
    }

    private bool WasActivationPressed()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return false;

        return keyboard[activationKey].wasPressedThisFrame;
    }

    protected override bool ApplyUpgradeEffect(PlayerSkillUpgradeData upgradeData)
    {
        return false;
    }

    private void CreateFieldVisual()
    {
        DestroyFieldVisual();
        Vector3 visualPosition = fieldCenter + Vector3.up * visualHeight;

        if (fieldVisualPrefab != null)
        {
            fieldVisualInstance = Instantiate(fieldVisualPrefab, visualPosition, Quaternion.identity);
            fieldVisualInstance.name = "Slow Field Visual";
            fieldVisualInstance.transform.localScale = Vector3.one * (radius * 2f);
            return;
        }

        GameObject ringObject = new GameObject("Slow Field Radius");
        ringObject.transform.position = visualPosition;
        LineRenderer ring = ringObject.AddComponent<LineRenderer>();
        ring.useWorldSpace = false;
        ring.loop = true;
        ring.positionCount = Mathf.Max(3, ringSegments);
        ring.startColor = fieldColor;
        ring.endColor = fieldColor;
        ring.startWidth = ringWidth;
        ring.endWidth = ringWidth;
        ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ring.receiveShadows = false;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
            shader = Shader.Find("Unlit/Color");
        if (shader != null)
        {
            ringMaterial = new Material(shader);
            ringMaterial.color = fieldColor;
            ring.sharedMaterial = ringMaterial;
        }

        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / ring.positionCount;
            ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
        }

        fieldVisualInstance = ringObject;
    }

    private void StopField()
    {
        remainingDuration = 0f;
        ClearAffectedMonsters();
        DestroyFieldVisual();
    }

    private void ClearAffectedMonsters()
    {
        foreach (BaseMonster monster in affectedMonsters)
        {
            if (monster != null)
                monster.SetSkillMovementSpeedMultiplier(1f);
        }

        affectedMonsters.Clear();
        currentMonsters.Clear();
    }

    private void DestroyFieldVisual()
    {
        if (fieldVisualInstance != null)
            Destroy(fieldVisualInstance);
        fieldVisualInstance = null;

        if (ringMaterial != null)
            Destroy(ringMaterial);
        ringMaterial = null;
    }

    private void OnDisable()
    {
        StopField();
    }

    private void OnDestroy()
    {
        ClearAffectedMonsters();
        DestroyFieldVisual();
    }

    private void OnDrawGizmosSelected()
    {
        if (IsFieldActive)
            Gizmos.color = fieldColor;
        else
            Gizmos.color = new Color(fieldColor.r, fieldColor.g, fieldColor.b, 0.25f);

        Gizmos.DrawWireSphere(IsFieldActive ? fieldCenter : transform.position, radius);
    }
}
