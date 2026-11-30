using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameProgressionManager : MonoBehaviour
{
    [Serializable]
    private class BossSpawnSchedule
    {
        [SerializeField] private string eventName = "중간 보스";
        [SerializeField, Min(0f), Tooltip("게임 진행 시간 기준 출현 시점(초)입니다.")]
        private float spawnAtSeconds = 180f;
        [SerializeField] private BossMonster boss;
        [SerializeField] private SpawnPoint spawnPoint;
        [SerializeField] private Pumpkin targetPumpkin;

        [NonSerialized] private bool hasSpawned;

        public bool IsDue(float elapsedSeconds) => !hasSpawned && elapsedSeconds >= spawnAtSeconds;
        public bool IsPending => !hasSpawned;
        public float SecondsUntilSpawn(float elapsedSeconds) => Mathf.Max(0f, spawnAtSeconds - elapsedSeconds);
        public string EventName => string.IsNullOrWhiteSpace(eventName) ? "중간 보스" : eventName;

        public BossMonster Spawn()
        {
            hasSpawned = true;
            if (boss == null)
            {
                Debug.LogError($"{eventName} 출현 일정에 BossMonster가 연결되지 않았습니다.");
                return null;
            }

            if (targetPumpkin == null)
                targetPumpkin = FindObjectOfType<Pumpkin>();

            if (targetPumpkin != null)
                boss.SetTarget(targetPumpkin);

            if (spawnPoint != null)
                boss.transform.position = spawnPoint.GetRandomSpawnPosition();

            boss.gameObject.SetActive(true);
            Debug.Log($"{eventName} 출현!");
            return boss;
        }

        public void KeepInactive()
        {
            if (boss != null)
                boss.gameObject.SetActive(false);
        }
    }

    [Header("진행 시간 (초)")]
    [SerializeField, Min(0f), Tooltip("주 무기로 플레이를 시작한 뒤 보조 무기 선택이 해금될 때까지의 시간(초)입니다.")]
    private float auxiliaryWeaponUnlockTimeSeconds = 60f;
    [SerializeField, Tooltip("보스별 출현 시각과 등장 위치를 등록합니다. 최종 보스 일정도 여기에 추가할 수 있습니다.")]
    private BossSpawnSchedule[] bossSpawnSchedules;
    [Header("게임 종료")]
    [SerializeField] private Pumpkin targetPumpkin;
    [SerializeField, Tooltip("이 보스를 처치하면 게임 클리어 처리됩니다. 비워 두면 보스 처치로 클리어되지 않습니다.")]
    private BossMonster bossRequiredForClear;

    private float gameplayElapsedSeconds;
    private bool auxiliaryWeaponsUnlocked;
    private bool gameOver;
    private bool gameCleared;
    private bool clearScreenQueued;
    [Header("Canvas UI 참조")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject bossHudPanel;
    [SerializeField] private TextMeshProUGUI bossHudName;
    [SerializeField] private TextMeshProUGUI bossHudHealthText;
    [SerializeField] private Image bossHealthFill;
    [SerializeField, Min(0f)] private float bossHealthBarHorizontalPadding = 4f;
    [SerializeField, Min(0f)] private float bossHealthBarVerticalPadding = 3f;
    private RectTransform bossHealthFillRect;
    private float bossHealthBarFullWidth;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button quitButton;
    private TextMeshProUGUI resultTitleText;
    private TextMeshProUGUI resultMessageText;
    [Header("중간 보스 출현 타이머")]
    [SerializeField, Min(12f)] private float bossSpawnTimerFontSize = 36f;
    [SerializeField] private Vector2 bossSpawnTimerTopOffset = new Vector2(0f, -36f);
    private TextMeshProUGUI bossSpawnTimerText;
    private BossMonster currentHudBoss;
    private float displayedBossHealth = 1f;
    private float targetBossHealth = 1f;

    [SerializeField, Min(0.1f)] private float bossHealthBarLerpSpeed = 12f;

    public event Action AuxiliaryWeaponsUnlocked;
    public event Action GameOver;
    public event Action GameCleared;
    public float GameplayElapsedSeconds => gameplayElapsedSeconds;
    public bool IsGameOver => gameOver;

    private void Awake()
    {
        Time.timeScale = 1f;

        if (targetPumpkin == null)
            targetPumpkin = FindObjectOfType<Pumpkin>();

        CreateBossHud();
        CreateBossSpawnTimer();
        CacheResultTexts();
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
            gameOverPanel.transform.SetAsLastSibling();
        }
        if (restartButton != null)
            restartButton.onClick.AddListener(RestartGame);
        if (quitButton != null)
            quitButton.onClick.AddListener(QuitGame);

        if (bossSpawnSchedules == null)
            return;

        foreach (BossSpawnSchedule schedule in bossSpawnSchedules)
        {
            if (schedule != null)
                schedule.KeepInactive();
        }
    }

    private void Update()
    {
        if (!gameOver && !gameCleared && targetPumpkin != null && targetPumpkin.IsDead)
            HandleGameOver();

        if (gameOver || gameCleared)
            return;

        if (bossRequiredForClear != null && bossRequiredForClear.IsDead)
        {
            HandleGameClear(bossRequiredForClear.BossDisplayName);
            return;
        }

        UpdateBossHud();
        UpdateBossSpawnTimer();

        if (Time.timeScale <= 0f)
            return;

        gameplayElapsedSeconds += Time.deltaTime;

        if (!auxiliaryWeaponsUnlocked && gameplayElapsedSeconds >= auxiliaryWeaponUnlockTimeSeconds)
        {
            auxiliaryWeaponsUnlocked = true;
            AuxiliaryWeaponsUnlocked?.Invoke();
        }

        if (bossSpawnSchedules == null)
            return;

        foreach (BossSpawnSchedule schedule in bossSpawnSchedules)
        {
            if (schedule != null && schedule.IsDue(gameplayElapsedSeconds))
            {
                BossMonster spawnedBoss = schedule.Spawn();
                if (spawnedBoss != null)
                    ShowBossHud(spawnedBoss);
            }
        }
    }

    private void HandleGameOver()
    {
        if (gameOver)
            return;

        gameOver = true;
        Time.timeScale = 0f;
        ShowEndUI("게임 오버", "호박이 파괴되었습니다.");
        GameOver?.Invoke();
        Debug.Log("게임 오버: 수호 호박이 파괴되었습니다.", this);
    }

    private void HandleGameClear(string defeatedBossName)
    {
        if (gameOver || gameCleared)
            return;

        gameCleared = true;
        Time.timeScale = 0f;
        string bossName = string.IsNullOrWhiteSpace(defeatedBossName) ? "보스" : defeatedBossName;
        ShowEndUI("게임 클리어!", $"{bossName} 처치!");
        GameCleared?.Invoke();
        Debug.Log($"게임 클리어: {bossName} 처치", this);
    }

    private void ShowEndUI(string title, string message)
    {
        if (resultTitleText != null)
            resultTitleText.text = title;
        if (resultMessageText != null)
            resultMessageText.text = message;
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            gameOverPanel.transform.SetAsLastSibling();
        }
        if (bossHudPanel != null)
            bossHudPanel.SetActive(false);
        if (bossSpawnTimerText != null)
            bossSpawnTimerText.gameObject.SetActive(false);
    }

    private void CacheResultTexts()
    {
        if (gameOverPanel == null)
            return;

        Transform title = gameOverPanel.transform.Find("Game Over Panel/Game Over Title");
        Transform message = gameOverPanel.transform.Find("Game Over Panel/Game Over Message");
        resultTitleText = title != null ? title.GetComponent<TextMeshProUGUI>() : null;
        resultMessageText = message != null ? message.GetComponent<TextMeshProUGUI>() : null;

        foreach (TextMeshProUGUI text in gameOverPanel.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (resultTitleText == null && text.gameObject.name == "Game Over Title")
                resultTitleText = text;
            else if (resultMessageText == null && text.gameObject.name == "Game Over Message")
                resultMessageText = text;
        }

        if (resultTitleText == null || resultMessageText == null)
            Debug.LogWarning("결과 UI의 제목 또는 안내 문구 TextMeshPro를 찾지 못했습니다.", this);
    }

    private void CreateBossHud()
    {
        if (bossHudPanel != null)
            bossHudPanel.SetActive(false);
    }

    private void CreateBossSpawnTimer()
    {
        Canvas canvas = bossHudName != null ? bossHudName.canvas : FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("보스 출현 타이머를 표시할 Canvas를 찾지 못했습니다.", this);
            return;
        }

        GameObject timerObject = new GameObject(
            "Boss Spawn Timer",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        timerObject.transform.SetParent(canvas.transform, false);

        RectTransform rect = timerObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = bossSpawnTimerTopOffset;
        rect.sizeDelta = new Vector2(900f, 64f);

        bossSpawnTimerText = timerObject.GetComponent<TextMeshProUGUI>();
        if (bossHudName != null)
        {
            bossSpawnTimerText.font = bossHudName.font;
            bossSpawnTimerText.fontSharedMaterial = bossHudName.fontSharedMaterial;
        }
        bossSpawnTimerText.fontSize = bossSpawnTimerFontSize;
        bossSpawnTimerText.alignment = TextAlignmentOptions.Center;
        bossSpawnTimerText.textWrappingMode = TextWrappingModes.NoWrap;
        bossSpawnTimerText.color = Color.white;
        bossSpawnTimerText.raycastTarget = false;
    }

    private void UpdateBossSpawnTimer()
    {
        if (bossSpawnTimerText == null)
            return;

        BossSpawnSchedule nextSchedule = null;
        float nextTime = float.MaxValue;
        if (bossSpawnSchedules != null)
        {
            foreach (BossSpawnSchedule schedule in bossSpawnSchedules)
            {
                if (schedule == null || !schedule.IsPending)
                    continue;

                float remaining = schedule.SecondsUntilSpawn(gameplayElapsedSeconds);
                if (remaining < nextTime)
                {
                    nextTime = remaining;
                    nextSchedule = schedule;
                }
            }
        }

        if (nextSchedule == null)
        {
            bossSpawnTimerText.gameObject.SetActive(false);
            return;
        }

        bossSpawnTimerText.gameObject.SetActive(true);
        int seconds = Mathf.CeilToInt(nextTime);
        bossSpawnTimerText.text = $"다음 출현까지  {seconds / 60:00}:{seconds % 60:00}";
    }

    private void ShowBossHud(BossMonster boss)
    {
        if (currentHudBoss != null)
            currentHudBoss.HealthChanged -= OnBossHealthChanged;

        currentHudBoss = boss;
        currentHudBoss.HealthChanged += OnBossHealthChanged;
        if (boss == bossRequiredForClear)
            currentHudBoss.HealthChanged += OnRequiredBossHealthChanged;
        bossHudName.text = $"중간 보스 - {boss.BossDisplayName}";
        PrepareBossHealthBar();
        targetBossHealth = boss.HealthNormalized;
        displayedBossHealth = targetBossHealth;
        SetBossHealthBarValue(displayedBossHealth);
        UpdateBossHealthText();
        bossHudPanel.SetActive(true);
    }

    private void OnBossHealthChanged(float remainingHealth)
    {
        if (currentHudBoss != null)
            targetBossHealth = Mathf.Clamp01(
                remainingHealth / Mathf.Max(1f, currentHudBoss.MaxHealth));
    }

    private void OnRequiredBossHealthChanged(float remainingHealth)
    {
        if (remainingHealth > 0f || clearScreenQueued || bossRequiredForClear == null)
            return;

        clearScreenQueued = true;
        StartCoroutine(ShowGameClearNextFrame(bossRequiredForClear.BossDisplayName));
    }

    private System.Collections.IEnumerator ShowGameClearNextFrame(string defeatedBossName)
    {
        // BaseMonster raises HealthChanged immediately before setting its dead state.
        // Wait one frame so the lethal-hit and death-animation setup can finish first.
        yield return null;
        if (!gameOver && !gameCleared)
            HandleGameClear(defeatedBossName);
    }

    private void UpdateBossHud()
    {
        if (currentHudBoss == null)
            return;

        if (currentHudBoss.IsDead)
        {
            currentHudBoss.HealthChanged -= OnBossHealthChanged;
            currentHudBoss = null;
            bossHudPanel.SetActive(false);
            return;
        }

        // Read the live value every frame as well as listening for damage events,
        // so the HUD cannot become stale if another damage path changes health.
        targetBossHealth = currentHudBoss.HealthNormalized;
        float lerpFactor = 1f - Mathf.Exp(-Mathf.Max(12f, bossHealthBarLerpSpeed) * Time.unscaledDeltaTime);
        displayedBossHealth = Mathf.Lerp(displayedBossHealth, targetBossHealth, lerpFactor);
        SetBossHealthBarValue(displayedBossHealth);
        UpdateBossHealthText();
    }

    private void PrepareBossHealthBar()
    {
        if (bossHealthFill == null)
            return;

        bossHealthFillRect = bossHealthFill.rectTransform;
        RectTransform backgroundRect = bossHealthFillRect.parent as RectTransform;
        if (backgroundRect == null)
        {
            Debug.LogWarning("보스 체력바 Fill의 부모 RectTransform을 찾지 못했습니다.", this);
            return;
        }

        float backgroundWidth = backgroundRect.rect.width;
        float backgroundHeight = backgroundRect.rect.height;
        if (backgroundWidth <= 0f)
            backgroundWidth = backgroundRect.sizeDelta.x;
        if (backgroundHeight <= 0f)
            backgroundHeight = backgroundRect.sizeDelta.y;

        bossHealthBarFullWidth = Mathf.Max(0f, backgroundWidth - bossHealthBarHorizontalPadding * 2f);
        float fillHeight = Mathf.Max(0f, backgroundHeight - bossHealthBarVerticalPadding * 2f);

        // Sliced Images ignore Image.fillAmount. Keep the sliced sprite and resize its
        // RectTransform from the left edge according to the current health ratio.
        bossHealthFillRect.anchorMin = new Vector2(0f, 0.5f);
        bossHealthFillRect.anchorMax = new Vector2(0f, 0.5f);
        bossHealthFillRect.pivot = new Vector2(0f, 0.5f);
        bossHealthFillRect.anchoredPosition = new Vector2(bossHealthBarHorizontalPadding, 0f);
        bossHealthFillRect.sizeDelta = new Vector2(bossHealthBarFullWidth, fillHeight);
    }

    private void SetBossHealthBarValue(float normalizedHealth)
    {
        if (bossHealthFill == null)
            return;

        float value = Mathf.Clamp01(normalizedHealth);
        if (bossHealthFill.type == Image.Type.Filled)
        {
            bossHealthFill.fillAmount = value;
            return;
        }

        if (bossHealthFillRect == null || bossHealthBarFullWidth <= 0f)
            PrepareBossHealthBar();

        if (bossHealthFillRect != null)
            bossHealthFillRect.SetSizeWithCurrentAnchors(
                RectTransform.Axis.Horizontal,
                bossHealthBarFullWidth * value);
    }

    private void UpdateBossHealthText()
    {
        if (currentHudBoss == null || bossHudHealthText == null)
            return;

        int shownHealth = Mathf.RoundToInt(currentHudBoss.CurrentHealth);
        int maxHealth = Mathf.RoundToInt(currentHudBoss.MaxHealth);
        bossHudHealthText.text = $"{shownHealth} / {maxHealth}";
    }

    private void RestartGame()
    {
        Time.timeScale = 1f;
        Scene activeScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(activeScene.name);
    }

    private void QuitGame()
    {
        Time.timeScale = 1f;
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
