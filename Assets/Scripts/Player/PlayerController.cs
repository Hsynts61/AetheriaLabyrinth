using System.Collections;
using UnityEngine;
using Aetheria.Audio;
using Aetheria.Core;
using Aetheria.Juice;
using Aetheria.UI;

namespace Aetheria.Player
{
    /// <summary>
    /// Lira (Fener Muhafızı) karakter kontrolcüsü.
    /// Sabit zaman adımlı (FixedUpdate) fizik hareketi, Dash (Atılma) mekaniği,
    /// girdi tamponlama (input buffering), fener ışığı titreşimi ve hasar sonrası kısa dokunulmazlık içerir.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(CapsuleCollider))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Hareket")]
        public float moveSpeed = 6.2f;
        public float rotationSpeed = 14f;

        [Header("Fener Atılması (Dash)")]
        public float dashSpeed = 15.5f;
        public float dashDuration = 0.16f;
        public float dashCooldown = 1.35f;
        public float dashBufferTime = 0.14f;

        [Header("Hasar ve Dokunulmazlık")]
        public float invulnerabilityDuration = 1.4f;

        [Header("Görsel Referanslar")]
        public Transform visualRoot;
        public Light lanternLight;
        public Aetheria.Maze.SpriteBillboard spriteBillboard;
        public Animator characterAnimator;
        public ProceduralCharacterAnimator proceduralAnimator;

        private Rigidbody rb;
        private Vector3 moveInput;
        private Vector3 lastMoveDir = Vector3.forward;
        private Vector2 externalMoveInput;
        private bool externalDashQueued;

        private bool inputEnabled = true;
        private bool isDashing;
        private float dashTimer;
        private float dashCooldownTimer;
        private float dashBufferTimer;

        private bool isInvulnerable;
        private float stepTimer;
        private float baseLanternIntensity = 3.2f;
        private Renderer[] cachedRenderers;

        public float DashCooldownNormalized =>
            dashCooldown <= 0f ? 1f : 1f - Mathf.Clamp01(dashCooldownTimer / dashCooldown);

        public bool IsDashing => isDashing;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        }

        private void Start()
        {
            cachedRenderers = GetComponentsInChildren<Renderer>();
            if (lanternLight != null)
            {
                baseLanternIntensity = lanternLight.intensity;
            }
        }

        public void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;
            if (!enabled)
            {
                moveInput = Vector3.zero;
                externalMoveInput = Vector2.zero;
                externalDashQueued = false;
                if (rb != null) rb.linearVelocity = Vector3.zero;
            }
        }

        public void SetExternalInput(Vector2 move, bool dashPressed)
        {
            externalMoveInput = Vector2.ClampMagnitude(move, 1f);
            if (dashPressed)
            {
                externalDashQueued = true;
            }
        }

        private void Update()
        {
            UpdateLanternFlicker();

            if (dashCooldownTimer > 0f)
            {
                dashCooldownTimer = Mathf.Max(0f, dashCooldownTimer - Time.deltaTime);
            }

            if (dashBufferTimer > 0f)
            {
                dashBufferTimer = Mathf.Max(0f, dashBufferTimer - Time.deltaTime);
            }

            // HUD'daki Dash barını güncelle
            UIManager.Instance?.UpdateDashBar(DashCooldownNormalized);

            if (!inputEnabled) return;

            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            Vector3 raw = new Vector3(h + externalMoveInput.x, 0f, v + externalMoveInput.y);
            moveInput = raw.sqrMagnitude > 1f ? raw.normalized : raw;

            if (moveInput.sqrMagnitude > 0.01f)
            {
                lastMoveDir = moveInput.normalized;
            }

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftShift) || externalDashQueued)
            {
                dashBufferTimer = dashBufferTime;
                externalDashQueued = false;
            }

            if (dashBufferTimer > 0f && !isDashing && dashCooldownTimer <= 0f)
            {
                StartDash();
            }

            UpdateVisualAnimation();
        }

        private void FixedUpdate()
        {
            if (!inputEnabled)
            {
                rb.linearVelocity = Vector3.zero;
                return;
            }

            if (isDashing)
            {
                dashTimer -= Time.fixedDeltaTime;
                rb.linearVelocity = lastMoveDir * dashSpeed;

                if (dashTimer <= 0f)
                {
                    isDashing = false;
                }
                return;
            }

            rb.linearVelocity = moveInput * moveSpeed;

            // Adım sesi
            if (moveInput.sqrMagnitude > 0.1f)
            {
                stepTimer -= Time.fixedDeltaTime;
                if (stepTimer <= 0f)
                {
                    ProceduralSFX.Instance?.PlayFootstep();
                    stepTimer = 0.34f;
                }
            }
        }

        private void StartDash()
        {
            isDashing = true;
            dashTimer = dashDuration;
            dashCooldownTimer = dashCooldown;
            dashBufferTimer = 0f;

            ProceduralSFX.Instance?.PlayDash();
            GameJuiceManager.Instance?.SpawnBurst(transform.position + Vector3.up * 0.6f, new Color(1f, 0.78f, 0.3f), 12);
        }

        private void UpdateVisualAnimation()
        {
            if (spriteBillboard != null)
            {
                spriteBillboard.SetMotion(rb != null ? rb.linearVelocity : Vector3.zero, moveSpeed);
                return;
            }

            if (visualRoot == null) return;

            if (lastMoveDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(lastMoveDir, Vector3.up);
                visualRoot.rotation = Quaternion.Slerp(visualRoot.rotation, targetRot, Time.deltaTime * rotationSpeed);
            }

            if (proceduralAnimator != null)
            {
                float planarSpeed = rb != null ? new Vector2(rb.linearVelocity.x, rb.linearVelocity.z).magnitude : 0f;
                proceduralAnimator.SetMotion(planarSpeed, moveSpeed, isDashing);
                return;
            }

            // Mixamo / Custom3D Animator varsa Speed ve IsDashing parametrelerini güvenle sür
            bool hasActiveAnimator = characterAnimator != null && characterAnimator.runtimeAnimatorController != null;
            if (hasActiveAnimator)
            {
                float planarSpeed = rb != null ? new Vector2(rb.linearVelocity.x, rb.linearVelocity.z).magnitude : 0f;
                foreach (AnimatorControllerParameter param in characterAnimator.parameters)
                {
                    if (param.type == AnimatorControllerParameterType.Float && param.name == "Speed")
                        characterAnimator.SetFloat("Speed", planarSpeed);
                    else if (param.type == AnimatorControllerParameterType.Bool && param.name == "IsDashing")
                        characterAnimator.SetBool("IsDashing", isDashing);
                }
                return;
            }

            // Animator yoksa zarif prosedürel yürüyüş / nefes alma hareketi
            float speedFactor = moveInput.magnitude;
            float bob = speedFactor > 0.05f
                ? Mathf.Abs(Mathf.Sin(Time.time * 11f)) * 0.08f
                : Mathf.Sin(Time.time * 2.5f) * 0.025f;

            Vector3 localPos = visualRoot.localPosition;
            localPos.y = bob;
            visualRoot.localPosition = localPos;
        }

        private void UpdateLanternFlicker()
        {
            if (lanternLight == null) return;
            float noise = Mathf.PerlinNoise(Time.time * 6.5f, 1.7f);
            lanternLight.intensity = baseLanternIntensity + (noise - 0.5f) * 0.45f;
        }

        public void TakeDamage(Vector3 sourcePos)
        {
            if (isInvulnerable || isDashing) return;

            GameManager.Instance?.DamagePlayer(transform.position + Vector3.up * 0.8f);

            // Hafif geri itme (knockback)
            Vector3 pushDir = (transform.position - sourcePos);
            pushDir.y = 0f;
            if (pushDir.sqrMagnitude > 0.001f)
            {
                rb.AddForce(pushDir.normalized * 6f, ForceMode.Impulse);
            }

            StartCoroutine(InvulnerabilityFlashRoutine());
        }

        private IEnumerator InvulnerabilityFlashRoutine()
        {
            isInvulnerable = true;
            float elapsed = 0f;
            bool visible = true;

            while (elapsed < invulnerabilityDuration)
            {
                visible = !visible;
                SetRenderersEnabled(visible);
                yield return new WaitForSeconds(0.08f);
                elapsed += 0.08f;
            }

            SetRenderersEnabled(true);
            isInvulnerable = false;
        }

        private void SetRenderersEnabled(bool state)
        {
            if (cachedRenderers == null) return;
            foreach (Renderer r in cachedRenderers)
            {
                if (r != null) r.enabled = state;
            }
        }
    }
}
