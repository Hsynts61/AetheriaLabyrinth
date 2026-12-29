using UnityEngine;

namespace Aetheria.Player
{
    /// <summary>
    /// Assassin's Creed II (ac2-movement-and-feel) animasyon eğrilerini uygulayan birleşik karakter animatörü.
    /// Hem eklemli 3D Lira'yı hem Tripo3D/Meshy iskeletsiz .glb/.fbx modellerini hem de Mixamo Animator'ları
    /// 3 kademeli hareket (Low-Profile Walk / Run / High-Profile Sprint) + Akrobatik Vault Taklası ile canlandırır.
    /// </summary>
    public class ProceduralCharacterAnimator : MonoBehaviour
    {
        [Header("Eklemli 3D Parçalar (Dahili Lira İçin)")]
        public Transform torsoPivot;
        public Transform leftLegPivot;
        public Transform rightLegPivot;
        public Transform leftArmPivot;
        public Transform rightArmPivot;
        public Transform capePivot;

        [Header("Tek Parça Custom3D (.glb / .fbx) Hedefi")]
        public Transform wholeBodyTarget;

        [Header("Varsa Unity Animator (Mixamo / Mesh2Motion)")]
        public Animator unityAnimator;

        [Header("AC II Animasyon Eğrileri")]
        public float walkCycleSpeed = 10.5f;
        public float strideBounceHeight = 0.095f;

        private float walkPhase;
        private float vaultProgress;
        private bool wasVaulting;
        private Vector3 wholeBodyBaseLocalPos;
        private Vector3 wholeBodyBaseLocalScale = Vector3.one;
        private bool baseCaptured;

        private float currentSpeed;
        private float maxRunSpeed = 5.4f;
        private float maxSprintSpeed = 8.0f;
        private bool isSprinting;
        private bool isLowProfile;
        private bool isVaulting;
        private float vaultDuration = 0.22f;

        public void InitializeWholeBody(Transform target)
        {
            wholeBodyTarget = target;
            if (wholeBodyTarget != null)
            {
                wholeBodyBaseLocalPos = wholeBodyTarget.localPosition;
                wholeBodyBaseLocalScale = wholeBodyTarget.localScale;
                baseCaptured = true;
            }
        }

        public void SetMotion(float planarSpeed, float maxMoveSpeed, bool dashing)
        {
            SetMotionAC2(planarSpeed, maxMoveSpeed, maxMoveSpeed * 1.45f, false, false, dashing, 0.22f);
        }

        public void SetMotionAC2(float planarSpeed, float runSpd, float sprintSpd, bool sprinting, bool lowProfile, bool vaulting, float vaultDur)
        {
            currentSpeed = planarSpeed;
            maxRunSpeed = Mathf.Max(0.1f, runSpd);
            maxSprintSpeed = Mathf.Max(maxRunSpeed, sprintSpd);
            isSprinting = sprinting;
            isLowProfile = lowProfile;
            vaultDuration = Mathf.Max(0.08f, vaultDur);

            if (vaulting && !wasVaulting)
            {
                vaultProgress = 0f;
            }
            isVaulting = vaulting;
            wasVaulting = vaulting;

            if (unityAnimator != null && unityAnimator.runtimeAnimatorController != null)
            {
                foreach (AnimatorControllerParameter param in unityAnimator.parameters)
                {
                    if (param.type == AnimatorControllerParameterType.Float && param.name == "Speed")
                        unityAnimator.SetFloat("Speed", planarSpeed);
                    else if (param.type == AnimatorControllerParameterType.Bool && param.name == "IsDashing")
                        unityAnimator.SetBool("IsDashing", vaulting);
                    else if (param.type == AnimatorControllerParameterType.Bool && param.name == "IsSprinting")
                        unityAnimator.SetBool("IsSprinting", sprinting);
                }
            }
        }

        private void LateUpdate()
        {
            if (unityAnimator != null && unityAnimator.runtimeAnimatorController != null)
                return;

            float dt = Time.deltaTime;
            float runNorm = Mathf.Clamp01(currentSpeed / maxRunSpeed);
            float sprintNorm = Mathf.Clamp01(currentSpeed / maxSprintSpeed);

            if (isVaulting)
            {
                vaultProgress = Mathf.Clamp01(vaultProgress + dt / vaultDuration);
            }

            if (currentSpeed > 0.2f)
            {
                float cadenceMult = isSprinting ? 1.45f : (isLowProfile ? 0.68f : 1.0f);
                walkPhase += dt * walkCycleSpeed * cadenceMult * Mathf.Lerp(0.65f, 1.25f, sprintNorm);
            }

            if (leftLegPivot != null && rightLegPivot != null)
            {
                AnimateArticulatedAC2(runNorm, sprintNorm);
            }
            else if (wholeBodyTarget != null)
            {
                AnimateWholeBodyAC2(runNorm, sprintNorm);
            }
        }

        private void AnimateArticulatedAC2(float runNorm, float sprintNorm)
        {
            float t = Time.time;
            float sin = Mathf.Sin(walkPhase);
            float absSin = Mathf.Abs(sin);

            // AC II 3 kademeli adım açısı: Walk (±22°), Run (±38°), High-Profile Sprint (±52°)
            float maxLegAngle = isSprinting ? 52f : (isLowProfile ? 22f : 38f);
            float maxArmAngle = isSprinting ? 46f : (isLowProfile ? 16f : 32f);
            float activeFactor = currentSpeed > 0.2f ? Mathf.Clamp01(runNorm) : 0f;

            if (isVaulting)
            {
                // Akrobatik Takla / Vault pozu
                leftLegPivot.localRotation = Quaternion.Euler(48f, 0f, 0f);
                rightLegPivot.localRotation = Quaternion.Euler(-38f, 0f, 0f);
                if (leftArmPivot != null) leftArmPivot.localRotation = Quaternion.Euler(-55f, 0f, 0f);
                if (rightArmPivot != null) rightArmPivot.localRotation = Quaternion.Euler(20f, 0f, 0f);
                if (capePivot != null) capePivot.localRotation = Quaternion.Euler(54f, 0f, 0f);

                if (torsoPivot != null)
                {
                    float arcY = Mathf.Sin(vaultProgress * Mathf.PI) * 0.42f;
                    float pitch = vaultProgress * 360f; // Tam akrobatik ileri takla
                    torsoPivot.localPosition = new Vector3(0f, arcY, 0f);
                    torsoPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                }
                return;
            }

            float legAngle = sin * maxLegAngle * activeFactor;
            leftLegPivot.localRotation = Quaternion.Euler(legAngle, 0f, 0f);
            rightLegPivot.localRotation = Quaternion.Euler(-legAngle, 0f, 0f);

            if (leftArmPivot != null)
            {
                float idleSway = Mathf.Sin(t * 2.0f) * 2.5f;
                leftArmPivot.localRotation = Quaternion.Euler(-sin * maxArmAngle * activeFactor + idleSway, 0f, 0f);
            }

            if (rightArmPivot != null)
            {
                float lanternBob = Mathf.Sin(walkPhase * 2f) * (isSprinting ? 7f : 4f) * activeFactor + Mathf.Sin(t * 2.2f) * 2f;
                rightArmPivot.localRotation = Quaternion.Euler(lanternBob, 0f, 0f);
            }

            // Ezio tarzı akıcı pelerin fiziği: Idle 6°, Run 22°, Sprint 38° + rüzgar dalgası
            if (capePivot != null)
            {
                float baseCape = isSprinting ? 38f : (isLowProfile ? 9f : Mathf.Lerp(6f, 22f, activeFactor));
                float flutter = Mathf.Sin(t * 10f + walkPhase) * (2.5f + sprintNorm * 7f);
                capePivot.localRotation = Quaternion.Euler(baseCape + flutter, 0f, 0f);
            }

            if (torsoPivot != null)
            {
                float bounce = activeFactor > 0.05f
                    ? absSin * strideBounceHeight * (isSprinting ? 1.25f : (isLowProfile ? 0.45f : 1f)) * activeFactor
                    : Mathf.Sin(t * 2.4f) * 0.016f;

                float leanX = isSprinting ? 18f : (isLowProfile ? 2.5f : activeFactor * 9.5f);
                float swayZ = activeFactor > 0.05f ? sin * (isSprinting ? 4.8f : 2.8f) * activeFactor : 0f;

                torsoPivot.localPosition = new Vector3(0f, bounce, 0f);
                torsoPivot.localRotation = Quaternion.Euler(leanX, 0f, swayZ);
            }
        }

        private void AnimateWholeBodyAC2(float runNorm, float sprintNorm)
        {
            if (!baseCaptured)
            {
                wholeBodyBaseLocalPos = wholeBodyTarget.localPosition;
                wholeBodyBaseLocalScale = wholeBodyTarget.localScale;
                baseCaptured = true;
            }

            float t = Time.time;
            float sin = Mathf.Sin(walkPhase);
            float absSin = Mathf.Abs(sin);

            if (isVaulting)
            {
                float arcY = Mathf.Sin(vaultProgress * Mathf.PI) * 0.45f;
                float lungePitch = Mathf.Sin(vaultProgress * Mathf.PI) * 32f;
                wholeBodyTarget.localPosition = wholeBodyBaseLocalPos + new Vector3(0f, arcY, 0f);
                wholeBodyTarget.localRotation = Quaternion.Euler(lungePitch, 0f, 0f);
                wholeBodyTarget.localScale = new Vector3(
                    wholeBodyBaseLocalScale.x * 0.94f,
                    wholeBodyBaseLocalScale.y * 1.08f,
                    wholeBodyBaseLocalScale.z * 0.94f
                );
                return;
            }

            if (currentSpeed > 0.2f)
            {
                float hopScale = isSprinting ? 1.35f : (isLowProfile ? 0.45f : 1.0f);
                float hopY = absSin * strideBounceHeight * hopScale * runNorm;
                float pitchX = isSprinting ? 17.5f : (isLowProfile ? 3f : runNorm * 9.5f);
                float rollZ = sin * (isSprinting ? 8.5f : (isLowProfile ? 3.5f : 6.5f)) * runNorm;
                float yawY = sin * (isSprinting ? 6.5f : 4.5f) * runNorm;
                float stretchY = 1f + absSin * 0.045f * sprintNorm;
                float squashXZ = 1f - absSin * 0.022f * sprintNorm;

                wholeBodyTarget.localPosition = wholeBodyBaseLocalPos + new Vector3(0f, hopY, 0f);
                wholeBodyTarget.localRotation = Quaternion.Euler(pitchX, yawY, rollZ);
                wholeBodyTarget.localScale = new Vector3(
                    wholeBodyBaseLocalScale.x * squashXZ,
                    wholeBodyBaseLocalScale.y * stretchY,
                    wholeBodyBaseLocalScale.z * squashXZ
                );
            }
            else
            {
                float breath = Mathf.Sin(t * 2.4f);
                wholeBodyTarget.localPosition = Vector3.Lerp(wholeBodyTarget.localPosition, wholeBodyBaseLocalPos, Time.deltaTime * 10f);
                wholeBodyTarget.localRotation = Quaternion.Slerp(wholeBodyTarget.localRotation, Quaternion.Euler(0f, 0f, breath * 1.2f), Time.deltaTime * 10f);
                wholeBodyTarget.localScale = new Vector3(
                    wholeBodyBaseLocalScale.x * (1f - breath * 0.012f),
                    wholeBodyBaseLocalScale.y * (1f + breath * 0.022f),
                    wholeBodyBaseLocalScale.z * (1f - breath * 0.012f)
                );
            }
        }
    }
}
