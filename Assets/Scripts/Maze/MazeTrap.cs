using UnityEngine;
using Aetheria.Core;
using Aetheria.Player;

namespace Aetheria.Maze
{
    public enum TrapState
    {
        Safe,
        Telegraph,
        Active
    }

    /// <summary>
    /// Ritmik zemin tuzağı: Güvenli (Safe) -> Uyarı Parıltısı (Telegraph) -> Aktif Diken/Alev (Active)
    /// döngüsüyle çalışır. Oyuncu Dash yapmıyorsa aktif fazda hasar verir.
    /// </summary>
    public class MazeTrap : MonoBehaviour
    {
        [Header("Zamanlama (Saniye)")]
        public float safeDuration = 1.9f;
        public float telegraphDuration = 0.85f;
        public float activeDuration = 1.05f;
        public float phaseOffset = 0f;

        [Header("Görsel Referanslar")]
        public Renderer plateRenderer;
        public Transform spikesRoot;
        public Light warningLight;

        [Header("Diken Yüksekliği")]
        public float retractedY = -0.32f;
        public float raisedY = 0.24f;
        public float spikeMoveSpeed = 14f;

        public TrapState CurrentState { get; private set; } = TrapState.Safe;

        private float cycleTimer;
        private Material plateMaterialInstance;
        private PlayerController playerInside;

        private static readonly Color SafeBaseColor = new Color(0.18f, 0.19f, 0.23f);
        private static readonly Color SafeEmissionColor = new Color(0.04f, 0.05f, 0.07f);
        private static readonly Color TelegraphBaseColor = new Color(0.75f, 0.44f, 0.10f);
        private static readonly Color TelegraphEmissionColor = new Color(1.0f, 0.56f, 0.12f);
        private static readonly Color ActiveBaseColor = new Color(0.85f, 0.14f, 0.20f);
        private static readonly Color ActiveEmissionColor = new Color(1.0f, 0.16f, 0.24f);

        private void Start()
        {
            float totalCycle = Mathf.Max(0.1f, safeDuration + telegraphDuration + activeDuration);
            cycleTimer = Mathf.Repeat(phaseOffset, totalCycle);

            if (plateRenderer != null)
            {
                plateMaterialInstance = new Material(plateRenderer.sharedMaterial);
                plateMaterialInstance.EnableKeyword("_EMISSION");
                plateRenderer.material = plateMaterialInstance;
            }

            EvaluateState(immediateVisuals: true);
        }

        private void OnDestroy()
        {
            if (plateMaterialInstance != null)
            {
                Destroy(plateMaterialInstance);
            }
        }

        private void Update()
        {
            float totalCycle = Mathf.Max(0.1f, safeDuration + telegraphDuration + activeDuration);
            cycleTimer = (cycleTimer + Time.deltaTime) % totalCycle;

            EvaluateState(immediateVisuals: false);
            UpdateSpikesVisual();
            TryDamagePlayerInside();
        }

        private void EvaluateState(bool immediateVisuals)
        {
            TrapState nextState;
            float telegraphProgress = 0f;

            if (cycleTimer < safeDuration)
            {
                nextState = TrapState.Safe;
            }
            else if (cycleTimer < safeDuration + telegraphDuration)
            {
                nextState = TrapState.Telegraph;
                telegraphProgress = (cycleTimer - safeDuration) / Mathf.Max(0.01f, telegraphDuration);
            }
            else
            {
                nextState = TrapState.Active;
            }

            CurrentState = nextState;
            UpdatePlateAndLight(telegraphProgress);

            if (immediateVisuals && spikesRoot != null)
            {
                Vector3 pos = spikesRoot.localPosition;
                pos.y = CurrentState == TrapState.Active ? raisedY : retractedY;
                spikesRoot.localPosition = pos;
            }
        }

        private void UpdatePlateAndLight(float telegraphProgress)
        {
            Color baseColor;
            Color emissionColor;
            float lightIntensity;
            Color lightColor;

            switch (CurrentState)
            {
                case TrapState.Telegraph:
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 18f);
                    baseColor = Color.Lerp(TelegraphBaseColor, ActiveBaseColor, telegraphProgress * 0.65f);
                    emissionColor = Color.Lerp(TelegraphEmissionColor, ActiveEmissionColor, telegraphProgress) * (1.2f + pulse * 1.1f);
                    lightColor = Color.Lerp(new Color(1f, 0.62f, 0.14f), new Color(1f, 0.22f, 0.24f), telegraphProgress);
                    lightIntensity = 1.4f + pulse * 1.4f;
                    break;

                case TrapState.Active:
                    baseColor = ActiveBaseColor;
                    emissionColor = ActiveEmissionColor * 2.5f;
                    lightColor = new Color(1f, 0.18f, 0.22f);
                    lightIntensity = 2.8f;
                    break;

                default:
                    baseColor = SafeBaseColor;
                    emissionColor = SafeEmissionColor;
                    lightColor = Color.black;
                    lightIntensity = 0f;
                    break;
            }

            if (plateMaterialInstance != null)
            {
                plateMaterialInstance.color = baseColor;
                if (plateMaterialInstance.HasProperty("_BaseColor"))
                {
                    plateMaterialInstance.SetColor("_BaseColor", baseColor);
                }
                if (plateMaterialInstance.HasProperty("_EmissionColor"))
                {
                    plateMaterialInstance.SetColor("_EmissionColor", emissionColor);
                }
            }

            if (warningLight != null)
            {
                warningLight.enabled = lightIntensity > 0.05f;
                warningLight.color = lightColor;
                warningLight.intensity = lightIntensity;
            }
        }

        private void UpdateSpikesVisual()
        {
            if (spikesRoot == null) return;

            float targetY = CurrentState == TrapState.Active
                ? raisedY
                : (CurrentState == TrapState.Telegraph ? Mathf.Lerp(retractedY, raisedY, 0.18f) : retractedY);

            Vector3 localPos = spikesRoot.localPosition;
            localPos.y = Mathf.MoveTowards(localPos.y, targetY, spikeMoveSpeed * Time.deltaTime);
            spikesRoot.localPosition = localPos;
        }

        private void TryDamagePlayerInside()
        {
            if (CurrentState != TrapState.Active || playerInside == null) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;
            if (playerInside.IsDashing) return;

            playerInside.TakeDamage(transform.position);
        }

        private void OnTriggerEnter(Collider other)
        {
            PlayerController pc = other.GetComponentInParent<PlayerController>();
            if (pc == null) return;

            playerInside = pc;
            TryDamagePlayerInside();
        }

        private void OnTriggerExit(Collider other)
        {
            PlayerController pc = other.GetComponentInParent<PlayerController>();
            if (pc != null && pc == playerInside)
            {
                playerInside = null;
            }
        }
    }
}
