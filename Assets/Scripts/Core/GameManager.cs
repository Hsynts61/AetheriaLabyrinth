using System;
using UnityEngine;
using Aetheria.Audio;
using Aetheria.CameraSystem;
using Aetheria.Juice;
using Aetheria.Maze;
using Aetheria.Player;
using Aetheria.UI;

namespace Aetheria.Core
{
    public enum GameState
    {
        Title,
        Playing,
        Paused,
        LevelComplete,
        Victory,
        GameOver
    }

    /// <summary>
    /// Oyunun ana durum makinesini, 3 bölüm arasındaki geçişleri, can/anahtar/skor verilerini
    /// ve yeniden başlatma akışını yöneten merkezi kontrolcü.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Bölümler (Sırasıyla 3 Bölüm)")]
        public LevelDataSO[] levels;

        [Header("Sahne Referansları")]
        public MazeGenerator mazeGenerator;
        public CameraRig cameraRig;
        public UIManager uiManager;
        public MinimapController minimapController;
        public MobileTouchControls mobileTouchControls;

        [Header("Oyuncu Ayarları")]
        public int maxHealth = 3;

        public GameState CurrentState { get; private set; } = GameState.Title;
        public int CurrentLevelIndex { get; private set; } = 0;
        public int CurrentHealth { get; private set; }
        public int CollectedKeys { get; private set; }
        public int TotalKeysInLevel { get; private set; }
        public int CollectedShards { get; private set; }
        public int TotalShardsInLevel { get; private set; }
        public int TotalScore { get; private set; }
        public float LevelElapsedTime { get; private set; }

        private PlayerController activePlayer;

        public event Action OnStatsChanged;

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
            CurrentHealth = maxHealth;
            SetState(GameState.Title);
            if (levels != null && levels.Length > 0 && mazeGenerator != null)
            {
                // Başlangıç ekranının arkasında 1. bölümü canlı arka plan olarak göster
                LoadLevel(0, startPlayingImmediately: false);
            }
        }

        private void Update()
        {
            if (CurrentState == GameState.Playing)
            {
                LevelElapsedTime += Time.deltaTime;
                uiManager?.UpdateTimer(LevelElapsedTime);

                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
                {
                    TogglePause();
                }
            }
            else if (CurrentState == GameState.Paused)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
                {
                    TogglePause();
                }
            }
        }

        public void StartNewGame()
        {
            ProceduralSFX.Instance?.PlayUIClick();
            TotalScore = 0;
            CurrentHealth = maxHealth;
            CurrentLevelIndex = 0;
            LoadLevel(0, startPlayingImmediately: true);
        }

        public void LoadNextLevel()
        {
            ProceduralSFX.Instance?.PlayUIClick();
            if (CurrentLevelIndex + 1 < levels.Length)
            {
                CurrentLevelIndex++;
                CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + 1); // Bölüm geçişinde +1 can ödülü
                LoadLevel(CurrentLevelIndex, startPlayingImmediately: true);
            }
            else
            {
                SetState(GameState.Victory);
            }
        }

        public void RestartCurrentLevel()
        {
            ProceduralSFX.Instance?.PlayUIClick();
            CurrentHealth = maxHealth;
            LoadLevel(CurrentLevelIndex, startPlayingImmediately: true);
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.Playing)
            {
                ProceduralSFX.Instance?.PlayUIClick();
                SetState(GameState.Paused);
            }
            else if (CurrentState == GameState.Paused)
            {
                ProceduralSFX.Instance?.PlayUIClick();
                SetState(GameState.Playing);
            }
        }

        public void ReturnToTitle()
        {
            ProceduralSFX.Instance?.PlayUIClick();
            Time.timeScale = 1f;
            SetState(GameState.Title);
        }

        private void LoadLevel(int index, bool startPlayingImmediately)
        {
            Time.timeScale = 1f;
            EagleVisionController.Instance?.ForceOff();
            if (levels == null || index < 0 || index >= levels.Length)
            {
                Debug.LogError("[GameManager] Geçersiz bölüm indeksi: " + index);
                return;
            }

            LevelDataSO levelData = levels[index];
            CollectedKeys = 0;
            CollectedShards = 0;
            LevelElapsedTime = 0f;

            if (mazeGenerator != null && minimapController != null)
            {
                mazeGenerator.minimapController = minimapController;
            }

            // Labirenti inşa et
            MazeBuildResult result = mazeGenerator.BuildLevel(levelData);
            TotalKeysInLevel = result.TotalKeys;
            TotalShardsInLevel = result.TotalShards;
            activePlayer = result.Player;

            if (cameraRig != null && activePlayer != null)
            {
                cameraRig.SetTarget(activePlayer.transform, snapImmediately: true);
            }

            MobileTouchControls touchCtrl = mobileTouchControls != null ? mobileTouchControls : MobileTouchControls.Instance;
            if (touchCtrl != null)
            {
                touchCtrl.SetTargetPlayer(activePlayer);
            }

            uiManager?.SetLevelInfo(levelData);
            OnStatsChanged?.Invoke();

            SetState(startPlayingImmediately ? GameState.Playing : GameState.Title);
        }

        public void CollectShard(Vector3 worldPos)
        {
            CollectedShards++;
            TotalScore += 100;
            ProceduralSFX.Instance?.PlayShardPickup();
            GameJuiceManager.Instance?.SpawnBurst(worldPos, new Color(0.25f, 0.92f, 1f), 14);
            OnStatsChanged?.Invoke();
        }

        public void CollectKey(Vector3 worldPos)
        {
            CollectedKeys++;
            TotalScore += 250;
            ProceduralSFX.Instance?.PlayKeyPickup();
            GameJuiceManager.Instance?.SpawnBurst(worldPos, new Color(1f, 0.82f, 0.22f), 22);
            cameraRig?.AddShake(0.22f);

            if (CollectedKeys >= TotalKeysInLevel)
            {
                mazeGenerator?.UnlockAllGates();
                uiManager?.ShowToast("Tüm Rün Anahtarları Bulundu! Çıkış Kapısı Açıldı!");
            }
            else
            {
                uiManager?.ShowToast($"Rün Anahtarı Alındı ({CollectedKeys}/{TotalKeysInLevel})");
            }

            OnStatsChanged?.Invoke();
        }

        public void DamagePlayer(Vector3 hitPosition)
        {
            if (CurrentState != GameState.Playing) return;

            CurrentHealth = Mathf.Max(0, CurrentHealth - 1);
            ProceduralSFX.Instance?.PlayPlayerHit();
            GameJuiceManager.Instance?.TriggerHitstop(0.07f);
            GameJuiceManager.Instance?.SpawnBurst(hitPosition, new Color(1f, 0.25f, 0.35f), 26);
            cameraRig?.AddShake(0.65f);
            uiManager?.FlashDamage();
            OnStatsChanged?.Invoke();

            if (CurrentHealth <= 0)
            {
                SetState(GameState.GameOver);
            }
        }

        public void ReachExitPortal(Vector3 portalPos)
        {
            if (CurrentState != GameState.Playing) return;

            if (CollectedKeys < TotalKeysInLevel)
            {
                ProceduralSFX.Instance?.PlayLockedFeedback();
                uiManager?.ShowToast($"Portal Mühürlü! Kalan Anahtar: {TotalKeysInLevel - CollectedKeys}");
                cameraRig?.AddShake(0.15f);
                return;
            }

            // Süre bonusu
            LevelDataSO current = levels[CurrentLevelIndex];
            int timeBonus = Mathf.Max(0, Mathf.RoundToInt((current.parTimeSeconds - LevelElapsedTime) * 15f));
            TotalScore += 500 + timeBonus;

            GameJuiceManager.Instance?.SpawnBurst(portalPos, new Color(1f, 0.85f, 0.3f), 36);
            cameraRig?.AddShake(0.35f);

            if (CurrentLevelIndex + 1 >= levels.Length)
            {
                ProceduralSFX.Instance?.PlayVictoryFanfare();
                SetState(GameState.Victory);
            }
            else
            {
                ProceduralSFX.Instance?.PlayPortalWarp();
                SetState(GameState.LevelComplete);
            }

            OnStatsChanged?.Invoke();
        }

        private void SetState(GameState newState)
        {
            CurrentState = newState;
            Time.timeScale = (newState == GameState.Paused) ? 0f : 1f;
            if (activePlayer != null)
            {
                activePlayer.SetInputEnabled(newState == GameState.Playing);
            }
            uiManager?.OnGameStateChanged(newState);
        }
    }
}
