using UnityEngine;
using Aetheria.Core;
using Aetheria.Juice;
using Aetheria.Maze;
using Aetheria.Player;

namespace Aetheria.Enemies
{
    public enum GuardAlertState
    {
        Patrol,     // Habersiz devriye
        Suspicious, // Sarı (AC II): Şüpheleniyor, son görülen konuma yöneliyor
        Alert       // Kızıl (AC II): Tespit etti, agresif takip!
    }

    /// <summary>
    /// Assassin's Creed II Sarı → Kızıl farkındalık (Awareness) sistemine sahip 3 Gölge Bekçisi yapay zekası.
    /// Oyuncu Low-Profile yürürken algılama mesafesi %40 azalır, High-Profile Sprint yaparken %30 artar.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(CapsuleCollider))]
    public class EnemyAI : MonoBehaviour
    {
        public EnemyArchetype archetype = EnemyArchetype.AshWisp;
        public float patrolSpeed = 2.6f;
        public float chaseSpeed = 4.1f;
        public float detectionRange = 6.5f;

        [Header("Görsel Referanslar")]
        public Transform visualRoot;
        public Transform rotatingHalo;
        public Aetheria.Maze.SpriteBillboard spriteBillboard;
        public Animator characterAnimator;

        private Rigidbody rb;
        private PlayerController playerController;
        private Transform playerTransform;
        private Vector3 patrolDirection;
        private Vector3 lastKnownPlayerPos;
        private float directionTimer;
        private float surgeCooldown;
        private float surgeActiveTimer;

        // AC II Farkındalık (0 = habersiz, 0.15..0.99 = Sarı Şüpheli, 1.0 = Kızıl Alarm)
        private float awareness;
        private GuardAlertState alertState = GuardAlertState.Patrol;
        private Renderer awarenessDiamondRenderer;
        private Material yellowAlertMat;
        private Material redAlertMat;

        private static readonly Vector3[] CardinalDirections =
        {
            Vector3.forward,
            Vector3.back,
            Vector3.left,
            Vector3.right
        };

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        private void Start()
        {
            PickNewPatrolDirection();
            ApplyArchetypeTuning();
            CreateAwarenessIndicator();
        }

        public void Configure(EnemyArchetype type, float basePatrol, float baseChase, float baseRange)
        {
            archetype = type;
            patrolSpeed = basePatrol;
            chaseSpeed = baseChase;
            detectionRange = baseRange;
            ApplyArchetypeTuning();
        }

        private void CreateAwarenessIndicator()
        {
            yellowAlertMat = CharacterVisualBuilder.CreateStylizedMaterial(new Color(1f, 0.82f, 0.12f), 0f, 0.9f, new Color(1f, 0.78f, 0.1f), 2.8f);
            redAlertMat = CharacterVisualBuilder.CreateStylizedMaterial(new Color(1f, 0.14f, 0.24f), 0f, 0.9f, new Color(1f, 0.12f, 0.24f), 3.4f);

            GameObject diamond = GameObject.CreatePrimitive(PrimitiveType.Cube);
            diamond.name = "AwarenessIndicator";
            diamond.transform.SetParent(transform, false);
            diamond.transform.localPosition = new Vector3(0f, 2.75f, 0f);
            diamond.transform.localRotation = Quaternion.Euler(45f, 45f, 45f);
            diamond.transform.localScale = Vector3.one * 0.28f;
            Destroy(diamond.GetComponent<Collider>());

            awarenessDiamondRenderer = diamond.GetComponent<Renderer>();
            awarenessDiamondRenderer.enabled = false;
        }

        private void ApplyArchetypeTuning()
        {
            switch (archetype)
            {
                case EnemyArchetype.AshWisp:
                    break;
                case EnemyArchetype.ThornStalker:
                    detectionRange *= 1.18f;
                    chaseSpeed *= 1.05f;
                    break;
                case EnemyArchetype.VoidArbiter:
                    detectionRange *= 1.32f;
                    chaseSpeed *= 1.12f;
                    surgeCooldown = 3.5f;
                    break;
            }
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
                return;

            if (playerTransform == null)
            {
                playerController = FindFirstObjectByType<PlayerController>();
                if (playerController != null) playerTransform = playerController.transform;
            }

            UpdateAwarenessMeter();
            UpdateVisualAnimation();

            if (archetype == EnemyArchetype.VoidArbiter)
            {
                if (surgeActiveTimer > 0f) surgeActiveTimer -= Time.deltaTime;
                if (surgeCooldown > 0f) surgeCooldown -= Time.deltaTime;
            }
        }

        private void UpdateAwarenessMeter()
        {
            bool seesPlayer = CanSeePlayer(out float distToPlayer);

            if (seesPlayer && playerTransform != null)
            {
                lastKnownPlayerPos = playerTransform.position;
                float noiseMult = playerController != null ? playerController.DetectionNoiseMultiplier : 1f;
                float closeBoost = distToPlayer < 2.8f ? 2.2f : 1.0f;
                awareness = Mathf.Clamp01(awareness + Time.deltaTime * 0.95f * noiseMult * closeBoost);
            }
            else
            {
                awareness = Mathf.Clamp01(awareness - Time.deltaTime * 0.34f);
            }

            if (awareness >= 0.98f)
                alertState = GuardAlertState.Alert;
            else if (awareness >= 0.16f)
                alertState = GuardAlertState.Suspicious;
            else
                alertState = GuardAlertState.Patrol;

            if (awarenessDiamondRenderer != null)
            {
                if (alertState == GuardAlertState.Patrol)
                {
                    awarenessDiamondRenderer.enabled = false;
                }
                else
                {
                    awarenessDiamondRenderer.enabled = true;
                    awarenessDiamondRenderer.sharedMaterial = alertState == GuardAlertState.Alert ? redAlertMat : yellowAlertMat;
                    awarenessDiamondRenderer.transform.Rotate(Vector3.up, (alertState == GuardAlertState.Alert ? 220f : 90f) * Time.deltaTime, Space.World);
                }
            }
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
            {
                rb.linearVelocity = Vector3.zero;
                return;
            }

            if (alertState == GuardAlertState.Alert && playerTransform != null)
            {
                Vector3 toPlayer = playerTransform.position - transform.position;
                toPlayer.y = 0f;
                Vector3 dir = toPlayer.normalized;
                float currentSpeed = chaseSpeed;

                if (archetype == EnemyArchetype.VoidArbiter && surgeCooldown <= 0f && toPlayer.magnitude < 5.5f)
                {
                    surgeActiveTimer = 0.45f;
                    surgeCooldown = 4.2f;
                    GameJuiceManager.Instance?.SpawnBurst(transform.position + Vector3.up * 0.9f, new Color(0.85f, 0.15f, 0.45f), 14);
                }

                if (surgeActiveTimer > 0f) currentSpeed *= 1.65f;

                rb.linearVelocity = dir * currentSpeed;
                FaceDirection(dir);
            }
            else if (alertState == GuardAlertState.Suspicious)
            {
                Vector3 toLast = lastKnownPlayerPos - transform.position;
                toLast.y = 0f;
                if (toLast.magnitude > 0.5f)
                {
                    Vector3 dir = toLast.normalized;
                    rb.linearVelocity = dir * (patrolSpeed * 1.1f);
                    FaceDirection(dir);
                }
                else
                {
                    rb.linearVelocity = Vector3.zero;
                }
            }
            else
            {
                PatrolFixedUpdate();
            }
        }

        private bool CanSeePlayer(out float dist)
        {
            dist = float.MaxValue;
            if (playerTransform == null) return false;

            float effectiveRange = detectionRange * (playerController != null ? playerController.DetectionNoiseMultiplier : 1f);
            Vector3 origin = transform.position + Vector3.up * 0.6f;
            Vector3 target = playerTransform.position + Vector3.up * 0.6f;
            Vector3 diff = target - origin;
            dist = diff.magnitude;

            if (dist > effectiveRange) return false;

            if (Physics.Raycast(origin, diff.normalized, out RaycastHit hit, dist))
            {
                return hit.collider.GetComponentInParent<PlayerController>() != null;
            }
            return true;
        }

        private void PatrolFixedUpdate()
        {
            directionTimer -= Time.fixedDeltaTime;
            Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;
            bool wallAhead = Physics.Raycast(rayOrigin, patrolDirection, 1.15f);

            if (wallAhead || directionTimer <= 0f)
            {
                PickNewPatrolDirection();
            }

            rb.linearVelocity = patrolDirection * patrolSpeed;
            FaceDirection(patrolDirection);
        }

        private void PickNewPatrolDirection()
        {
            Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;
            int startIdx = Random.Range(0, CardinalDirections.Length);

            for (int i = 0; i < CardinalDirections.Length; i++)
            {
                Vector3 candidate = CardinalDirections[(startIdx + i) % CardinalDirections.Length];
                if (!Physics.Raycast(rayOrigin, candidate, 1.3f))
                {
                    patrolDirection = candidate;
                    directionTimer = Random.Range(1.8f, 3.6f);
                    return;
                }
            }

            patrolDirection = -patrolDirection;
            directionTimer = 1.0f;
        }

        private void FaceDirection(Vector3 dir)
        {
            if (spriteBillboard != null)
            {
                spriteBillboard.SetMotion(rb != null ? rb.linearVelocity : dir * patrolSpeed, chaseSpeed);
                return;
            }

            if (visualRoot == null || dir.sqrMagnitude < 0.01f) return;
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            visualRoot.rotation = Quaternion.Slerp(visualRoot.rotation, targetRot, Time.fixedDeltaTime * 9f);
        }

        private void UpdateVisualAnimation()
        {
            if (visualRoot == null) return;

            bool hasActiveAnimator = characterAnimator != null && characterAnimator.runtimeAnimatorController != null;
            if (hasActiveAnimator)
            {
                float planarSpeed = rb != null ? new Vector2(rb.linearVelocity.x, rb.linearVelocity.z).magnitude : 0f;
                foreach (AnimatorControllerParameter param in characterAnimator.parameters)
                {
                    if (param.type == AnimatorControllerParameterType.Float && param.name == "Speed")
                        characterAnimator.SetFloat("Speed", planarSpeed);
                    else if (param.type == AnimatorControllerParameterType.Bool && param.name == "IsChasing")
                        characterAnimator.SetBool("IsChasing", alertState == GuardAlertState.Alert);
                }
            }
            else
            {
                float hoverAmp = archetype == EnemyArchetype.ThornStalker ? 0.04f : 0.13f;
                float hoverSpeed = archetype == EnemyArchetype.ThornStalker ? 5f : 3.2f;
                Vector3 pos = visualRoot.localPosition;
                pos.y = Mathf.Sin(Time.time * hoverSpeed + transform.position.x) * hoverAmp;
                visualRoot.localPosition = pos;
            }

            if (rotatingHalo != null)
            {
                rotatingHalo.Rotate(Vector3.up, 75f * Time.deltaTime, Space.Self);
            }
        }

        private void OnCollisionStay(Collision collision)
        {
            PlayerController player = collision.collider.GetComponentInParent<PlayerController>();
            if (player != null) player.TakeDamage(transform.position);
        }

        private void OnTriggerStay(Collider other)
        {
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player != null) player.TakeDamage(transform.position);
        }
    }
}
