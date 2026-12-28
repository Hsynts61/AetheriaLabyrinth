using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Aetheria.Core;

namespace Aetheria.UI
{
    /// <summary>
    /// Güvenli kenar boşluklarına (safe margins) sahip modern HUD ve menü yöneticisi.
    /// Başlangıç, Duraklatma, Bölüm Tamamlandı, Zafer ve Oyun Bitti ekranlarını yönetir.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("HUD Elemanları")]
        public GameObject hudPanel;
        public Text levelTitleText;
        public Text healthText;
        public Text keysText;
        public Text shardsText;
        public Text scoreText;
        public Text timerText;
        public Image dashFillImage;
        public Text toastText;
        public Image damageFlashOverlay;

        [Header("Menü Panelleri")]
        public GameObject titlePanel;
        public GameObject pausePanel;
        public GameObject levelCompletePanel;
        public Text levelCompleteStatsText;
        public GameObject victoryPanel;
        public Text victoryStatsText;
        public GameObject gameOverPanel;

        private Coroutine toastRoutine;
        private Coroutine flashRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStatsChanged += RefreshStats;
                RefreshStats();
            }

            if (toastText != null) toastText.text = "";
            if (damageFlashOverlay != null)
            {
                Color c = damageFlashOverlay.color;
                c.a = 0f;
                damageFlashOverlay.color = c;
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStatsChanged -= RefreshStats;
            }
        }

        public void SetLevelInfo(LevelDataSO data)
        {
            if (levelTitleText != null && data != null)
            {
                levelTitleText.text = $"{data.levelName.ToUpper()}  •  BÖLÜM {data.levelIndex}/3";
            }
        }

        public void RefreshStats()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            if (healthText != null)
            {
                string hearts = "";
                for (int i = 0; i < gm.maxHealth; i++)
                {
                    hearts += i < gm.CurrentHealth ? "♥ " : "♡ ";
                }
                healthText.text = $"CAN: {hearts.Trim()}";
            }

            if (keysText != null)
                keysText.text = $"ANAHTAR: {gm.CollectedKeys} / {gm.TotalKeysInLevel}";

            if (shardsText != null)
                shardsText.text = $"AETHER: {gm.CollectedShards} / {gm.TotalShardsInLevel}";

            if (scoreText != null)
                scoreText.text = $"SKOR: {gm.TotalScore}";
        }

        public void UpdateTimer(float elapsedSeconds)
        {
            if (timerText == null) return;
            int mins = Mathf.FloorToInt(elapsedSeconds / 60f);
            int secs = Mathf.FloorToInt(elapsedSeconds % 60f);
            timerText.text = $"{mins:00}:{secs:00}";
        }

        public void UpdateDashBar(float normalized)
        {
            if (dashFillImage != null)
            {
                dashFillImage.fillAmount = Mathf.Clamp01(normalized);
            }
        }

        public void OnGameStateChanged(GameState state)
        {
            if (hudPanel != null) hudPanel.SetActive(state == GameState.Playing || state == GameState.Paused);
            if (titlePanel != null) titlePanel.SetActive(state == GameState.Title);
            if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
            if (levelCompletePanel != null) levelCompletePanel.SetActive(state == GameState.LevelComplete);
            if (victoryPanel != null) victoryPanel.SetActive(state == GameState.Victory);
            if (gameOverPanel != null) gameOverPanel.SetActive(state == GameState.GameOver);

            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            if (state == GameState.LevelComplete && levelCompleteStatsText != null)
            {
                levelCompleteStatsText.text =
                    $"Toplanan Aether: {gm.CollectedShards}/{gm.TotalShardsInLevel}\n" +
                    $"Süre: {Mathf.FloorToInt(gm.LevelElapsedTime)} sn\n" +
                    $"Toplam Skor: {gm.TotalScore}";
            }

            if (state == GameState.Victory && victoryStatsText != null)
            {
                victoryStatsText.text =
                    $"3 Bölümün Tamamı Fethedildi!\n\n" +
                    $"Final Skoru: {gm.TotalScore}\n" +
                    $"Lira, Aetheria'nın Kayıp Fenerlerini Uyandırdı.";
            }
        }

        public void ShowToast(string message)
        {
            if (toastText == null) return;
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ToastCoroutine(message));
        }

        private IEnumerator ToastCoroutine(string message)
        {
            toastText.text = message;
            yield return new WaitForSecondsRealtime(2.8f);
            toastText.text = "";
            toastRoutine = null;
        }

        public void FlashDamage()
        {
            if (damageFlashOverlay == null) return;
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(DamageFlashCoroutine());
        }

        private IEnumerator DamageFlashCoroutine()
        {
            Color c = new Color(0.88f, 0.12f, 0.22f, 0.42f);
            damageFlashOverlay.color = c;

            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.unscaledDeltaTime;
                c.a = Mathf.Lerp(0.42f, 0f, t / 0.35f);
                damageFlashOverlay.color = c;
                yield return null;
            }

            c.a = 0f;
            damageFlashOverlay.color = c;
            flashRoutine = null;
        }
    }
}
