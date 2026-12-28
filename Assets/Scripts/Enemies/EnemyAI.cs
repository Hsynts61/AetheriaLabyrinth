using UnityEngine;
using Aetheria.Core;
using Aetheria.Juice;
using Aetheria.Player;

namespace Aetheria.Enemies
{
    /// <summary>
    /// 3 farklı Gölge Bekçisi arketipini yöneten yapay zeka:
    /// - AshWisp (Bölüm 1): Kül Gezgini — koridorlarda süzülen devriye, feneri görünce takip eder.
    /// - ThornStalker (Bölüm 2): Dikenli Golem — geniş algılama menzili, ağır ama kararlı takip.
    /// - VoidArbiter (Bölüm 3): Hiçlik Mühürcüsü — hız patlaması / gölge sıçraması yapan elit bekçi.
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
        public Transform rotatingHalo; // VoidArbiter için dönen altın hale
        public Aetheria.Maze.SpriteBillboard spriteBillboard;
        public Animator characterAnimator;

        private Rigidbody rb;
        private Transform playerTransform;
        private Vector3 patrolDirection;
        private float directionTimer;
        private float surgeCooldown;
        private float surgeActiveTimer;
        private bool isChasing;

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
        }

        public void Configure(EnemyArchetype type, float basePatrol, float baseChase, float baseRange)
        {
            archetype = type;
            patrolSpeed = basePatrol;
            chaseSpeed = baseChase;
            detectionRange = baseRange;
            ApplyArchetypeTuning();
        }

        private void ApplyArchetypeTuning()
        {
            switch (archetype)
            {
                case EnemyArchetype.AshWisp:
                    // Hızlı devriye, orta takip
                    break;
                case EnemyArchetype.ThornStalker:
                    // Daha geniş görüş, kararlı takip
                    detectionRange *= 1.18f;
                    chaseSpeed *= 1.05f;
                    break;
                case EnemyArchetype.VoidArbiter:
                    // Elit bekçi: daha geniş görüş ve periyodik gölge hızlanması
                    detectionRange *= 1.32f;
                    chaseSpeed *= 1.12f;
                    surgeCooldown = 3.5f;
                    break;
            }
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            if (playerTransform == null)
            {
                PlayerController p = FindFirstObjectByType<PlayerController>();
                if (p != null) playerTransform = p.transform;
            }

            UpdateVisualAnimation();

            if (archetype == EnemyArchetype.VoidArbiter)
            {
                if (surgeActiveTimer > 0f) surgeActiveTimer -= Time.deltaTime;
                if (surgeCooldown > 0f) surgeCooldown -= Time.deltaTime;
            }
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
            {
                rb.linearVelocity = Vector3.zero;
                return;
            }

            isChasing = CanSeePlayer();

            if (isChasing && playerTransform != null)
            {
                Vector3 toPlayer = playerTransform.position - transform.position;
                toPlayer.y = 0f;
                Vector3 dir = toPlayer.normalized;

                float currentSpeed = chaseSpeed;

                // VoidArbiter özel yeteneği: Gölge Atılımı
                if (archetype == EnemyArchetype.VoidArbiter && surgeCooldown <= 0f && toPlayer.magnitude < 5.5f)
                {
                    surgeActiveTimer = 0.45f;
                    surgeCooldown = 4.2f;
                    GameJuiceManager.Instance?.SpawnBurst(transform.position + Vector3.up * 0.9f, new Color(0.85f, 0.15f, 0.45f), 14);
                }

                if (surgeActiveTimer > 0f)
                {
                    currentSpeed *= 1.65f;
                }

                rb.linearVelocity = dir * currentSpeed;
                FaceDirection(dir);
            }
            else
            {
                PatrolFixedUpdate();
            }
        }

        private bool CanSeePlayer()
        {
            if (playerTransform == null) return false;

            Vector3 origin = transform.position + Vector3.up * 0.6f;
            Vector3 target = playerTransform.position + Vector3.up * 0.6f;
            Vector3 diff = target - origin;
            float dist = diff.magnitude;

            if (dist > detectionRange) return false;

            if (Physics.Raycast(origin, diff.normalized, out RaycastHit hit, dist))
            {
                return hit.collider.GetComponentInParent<PlayerController>() != null;
            }
            return true;
        }

        private void PatrolFixedUpdate()
        {
            directionTimer -= Time.fixedDeltaTime;

            // Önünde duvar var mı kontrol et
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
                        characterAnimator.SetBool("IsChasing", isChasing);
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
            if (player != null)
            {
                player.TakeDamage(transform.position);
            }
        }

        private void OnTriggerStay(Collider other)
        {
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player != null)
            {
                player.TakeDamage(transform.position);
            }
        }
    }
}
