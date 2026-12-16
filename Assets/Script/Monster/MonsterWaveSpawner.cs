using TMPro;
using UnityEngine;

public sealed class MonsterWaveSpawner : MonoBehaviour
{
    [SerializeField] private MonsterSpawner monsterSpawner;
    [SerializeField, Min(0.1f)] private float waveIntervalSeconds = 20f;
    [SerializeField, Min(1)] private int monstersPerWave = 5;
    [SerializeField] private TextMeshProUGUI warningText;
    [SerializeField, Min(0.1f)] private float warningDuration = 2.5f;
    [SerializeField, Min(0f)] private float warningBounceHeight = 24f;
    [SerializeField, Min(0.1f)] private float warningBounceDuration = 0.65f;

    private float waveTimer;
    private float warningHideTime;
    private float warningStartTime;
    private RectTransform warningRect;
    private Vector2 warningBasePosition;
    private Vector3 warningBaseScale;

    private void Awake()
    {
        if (monsterSpawner == null)
            monsterSpawner = GetComponent<MonsterSpawner>();

        if (monsterSpawner == null)
            Debug.LogError("MonsterWaveSpawner에 MonsterSpawner를 연결해야 합니다.", this);

        if (warningText == null)
            Debug.LogWarning("웨이브 경고 TMP 텍스트를 Inspector에서 연결하세요.", this);
        else
        {
            warningRect = warningText.rectTransform;
            warningBasePosition = warningRect.anchoredPosition;
            warningBaseScale = warningRect.localScale;
            warningText.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        UpdateWarningVisibility();

        if (monsterSpawner == null)
            return;

        waveTimer += Time.deltaTime;
        if (waveTimer < waveIntervalSeconds)
            return;

        waveTimer = 0f;
        ShowWaveWarning();
        int spawnedCount = monsterSpawner.SpawnWave(monstersPerWave);
        Debug.Log($"몬스터 웨이브 출현: {spawnedCount}/{monstersPerWave}마리");

        // 웨이브 생성 직후 일반 몬스터 한 마리도 바로 이어서 생성합니다.
        monsterSpawner.SpawnMonsterImmediately();
    }

    private void ShowWaveWarning()
    {
        if (warningText == null)
            return;

        warningText.gameObject.SetActive(true);
        warningText.alpha = 1f;
        warningRect = warningText.rectTransform;
        warningBasePosition = warningRect.anchoredPosition;
        warningBaseScale = warningRect.localScale;
        warningStartTime = Time.unscaledTime;
        warningHideTime = warningStartTime + Mathf.Max(0.1f, warningDuration);
    }

    private void UpdateWarningVisibility()
    {
        if (warningText != null && warningText.gameObject.activeSelf &&
            Time.unscaledTime >= warningHideTime)
        {
            warningText.gameObject.SetActive(false);
            ResetWarningTransform();
            return;
        }

        if (warningText != null && warningText.gameObject.activeSelf)
            UpdateWarningBounce();
    }

    private void UpdateWarningBounce()
    {
        if (warningRect == null)
            return;

        float elapsed = Time.unscaledTime - warningStartTime;
        if (elapsed >= warningBounceDuration)
        {
            warningRect.anchoredPosition = warningBasePosition;
            warningRect.localScale = warningBaseScale;
            return;
        }

        float bounceTime = elapsed;
        float damping = Mathf.Exp(-5f * bounceTime / Mathf.Max(0.1f, warningBounceDuration));
        float bounce = Mathf.Abs(Mathf.Sin(bounceTime * Mathf.PI * 3f)) * damping;
        warningRect.anchoredPosition = warningBasePosition + Vector2.up * (warningBounceHeight * bounce);
        warningRect.localScale = warningBaseScale * (1f + 0.16f * bounce);
    }

    private void ResetWarningTransform()
    {
        if (warningRect == null)
            return;

        warningRect.anchoredPosition = warningBasePosition;
        warningRect.localScale = warningBaseScale;
    }
}
