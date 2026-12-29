using System.Collections;
using UnityEngine;
using Aetheria.Audio;
using Aetheria.CameraSystem;
using Aetheria.Core;
using Aetheria.Juice;
using Aetheria.UI;

namespace Aetheria.Player
{
    /// <summary>
    /// Assassin's Creed II (ac2-movement-and-feel) standardına göre tasarlanmış Lira kontrolcüsü:
    /// - 3 Kademeli Ağırlıklı Hareket: Low-Profile Yürüyüş (Ctrl), Normal Koşu (WASD), High-Profile Sprint (Shift)
    /// - Akrobatik Takla / Vault Dodge (Space) — girdi tamponlamalı ve hasarsız
    /// - Kartal Görüşü (E veya V) kısayolu
    /// - Düşman algılama mesafesini dinamik etkileyen Gizlilik/Gürültü katsayısı
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(CapsuleCollider))]
    public class PlayerController : MonoBehaviour
    {
        [Header("AC II 3 Kademeli Hareket")]
        public float walkSpeed = 2.5f;        // Low-Profile (Ctrl) — sessiz, gizli
        public float moveSpeed = 5.4f;        // Standart Koşu (WASD)
        public float sprintSpeed = 8.0f;      // High-Profile Sprint (Shift)
        public float acceleration = 32f;      // Ağırlıklı ivmelenme
        public float deceleration = 38f;      // Ağırlıklı duruş
        public float rotationSpeed = 13f;

        [Header("Akrobatik Vault / Takla Dodge (Space)")]
        public float dashSpeed = 14.2f;
        public float dashDuration = 0.22f;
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
        private Vector3 currentVelocity;
        private Vector3 lastMoveDir = Vector3.forward;
        private Vector2 externalMoveInput;
        private bool externalDashQueued;

        private bool inputEnabled = true;
        private bool isDashing;
        private bool isSprinting;
        private bool isLowProfile;
        private float dashTimer;
        private float dashCooldownTimer;
        private float dashBufferTimer;

        private bool isInvulnerable;
        private float stepTimer;
        private float baseLanternIntensity = 1.75f;
        private Renderer[] cachedRenderers;

        public float DashCooldownNormalized =>
            dashCooldown <= 0f ? 1f : 1f - Mathf.Clamp01(dashCooldownTimer / dashCooldown);

        public bool IsDashing => isDashing;
        public bool IsSprinting => isSprinting && moveInput.sqrMagnitude > 0.05f;
        public bool IsLowProfile => isLowProfile;

        /// <summary>
        /// AC II Gizlilik Katsayısı: Low-Profile (-40% algılanma), Normal (1.0), Sprint (+30% algılanma).
        /// </summary>
        public float DetectionNoiseMultiplier
        {
            get
            {
                if (isDashing || IsSprinting) return 1.30f;
                if (isLowProfile) return 0.60f;
                return 1.0f;
            }
        }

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
                currentVelocity = Vector3.zero;
                externalMoveInput = Vector2.zero;
                externalDashQueued = false;
                isSprinting = false;
                isLowProfile = false;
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
                dashCooldownTimer = Mathf.Max(0f, dashCooldownTimer - Time.deltaTime);

            if (dashBufferTimer > 0f)
                dashBufferTimer = Mathf.Max(0f, dashBufferTimer - Time.deltaTime);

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

            // AC II Low-Profile (Ctrl) & High-Profile Sprint (Shift)
            isLowProfile = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            isSprinting = !isLowProfile && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));

            // Kartal Görüşü (Eagle Vision) — E veya V
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.V))
            {
                EagleVisionController.Instance?.ToggleEagleVision();
            }

            // Akrobatik Vault / Roll-Dodge — Space (veya mobil Dash butonu)
            if (Input.GetKeyDown(KeyCode.Space) || externalDashQueued)
            {
                dashBufferTimer = dashBufferTime;
                externalDashQueued = false;
            }

            if (dashBufferTimer > 0f && !isDashing && dashCooldownTimer <= 0f)
            {
                StartVaultDodge();
            }

            // Dinamik Kamera FOV & Stance güncelle
            if (GameManager.Instance != null && GameManager.Instance.cameraRig != null)
            {
                bool eagleActive = EagleVisionController.Instance != null && EagleVisionController.Instance.IsActive;
                GameManager.Instance.cameraRig.SetStanceState(IsSprinting || isDashing, isLowProfile, eagleActive);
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
                currentVelocity = lastMoveDir * dashSpeed;
                rb.linearVelocity = currentVelocity;

                if (dashTimer <= 0f)
                {
                    isDashing = false;
                }
                return;
            }

            float targetSpeed = isLowProfile ? walkSpeed : (isSprinting ? sprintSpeed : moveSpeed);
            Vector3 targetVelocity = moveInput * targetSpeed;
            float rate = moveInput.sqrMagnitude > 0.01f ? acceleration : deceleration;

            currentVelocity = Vector3.MoveTowards(currentVelocity, targetVelocity, rate * Time.fixedDeltaTime);
            rb.linearVelocity = currentVelocity;

            // Kademeye göre adım sesi ritmi
            float planarSpd = new Vector2(currentVelocity.x, currentVelocity.z).magnitude;
            if (planarSpd > 0.4f)
            {
                stepTimer -= Time.fixedDeltaTime;
                if (stepTimer <= 0f)
                {
                    if (!isLowProfile) ProceduralSFX.Instance?.PlayFootstep();
                    stepTimer = isSprinting ? 0.24f : (isLowProfile ? 0.48f : 0.34f);
                }
            }
        }

        private void StartVaultDodge()
        {
            isDashing = true;
            dashTimer = dashDuration;
            dashCooldownTimer = dashCooldown;
            dashBufferTimer = 0f;

            ProceduralSFX.Instance?.PlayDash();
            GameJuiceManager.Instance?.SpawnBurst(transform.position + Vector3.up * 0.45f, new Color(1f, 0.80f, 0.35f), 14);
        }

        private void UpdateVisualAnimation()
        {
            if (spriteBillboard != null)
            {
                spriteBillboard.SetMotion(rb != null ? rb.linearVelocity : Vector3.zero, sprintSpeed);
                return;
            }

            if (visualRoot == null) return;

            if (lastMoveDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(lastMoveDir, Vector3.up);
                visualRoot.rotation = Quaternion.Slerp(visualRoot.rotation, targetRot, Time.deltaTime * rotationSpeed);
            }

            float planarSpeed = rb != null ? new Vector2(rb.linearVelocity.x, rb.linearVelocity.z).magnitude : 0f;

            if (proceduralAnimator != null)
            {
                proceduralAnimator.SetMotionAC2(planarSpeed, moveSpeed, sprintSpeed, IsSprinting, isLowProfile, isDashing, dashDuration);
                return;
            }

            bool hasActiveAnimator = characterAnimator != null && characterAnimator.runtimeAnimatorController != null;
            if (hasActiveAnimator)
            {
                foreach (AnimatorControllerParameter param in characterAnimator.parameters)
                {
                    if (param.type == AnimatorControllerParameterType.Float && param.name == "Speed")
                        characterAnimator.SetFloat("Speed", planarSpeed);
                    else if (param.type == AnimatorControllerParameterType.Bool && param.name == "IsDashing")
                        characterAnimator.SetBool("IsDashing", isDashing);
                }
            }
        }

        private void UpdateLanternFlicker()
        {
            if (lanternLight == null) return;
            float noise = Mathf.PerlinNoise(Time.time * 6.5f, 1.7f);
            lanternLight.intensity = baseLanternIntensity + (noise - 0.5f) * 0.35f;
        }

        public void TakeDamage(Vector3 sourcePos)
        {
            if (isInvulnerable || isDashing) return;

            GameManager.Instance?.DamagePlayer(transform.position + Vector3.up * 0.8f);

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
