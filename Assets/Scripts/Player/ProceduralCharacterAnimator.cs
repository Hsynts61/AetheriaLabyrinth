using UnityEngine;

namespace Aetheria.Player
{
    /// <summary>
    /// Her türlü 3D karakteri (eklemli 3D Lira VEYA Tripo3D/Meshy'den gelen iskeletsiz .glb/.fbx VEYA
    /// Mixamo/Mesh2Motion animasyonlu modeller) otomatik olarak akıcı yürüme, koşma, nefes alma ve Dash
    /// animasyonlarıyla canlandıran birleşik animasyon kontrolcüsü.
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

        [Header("Animasyon Ayarları")]
        public float walkCycleSpeed = 11.5f;
        public float legSwingAngle = 38f;
        public float armSwingAngle = 32f;
        public float strideBounceHeight = 0.095f;

        private float walkPhase;
        private Vector3 wholeBodyBaseLocalPos;
        private Vector3 wholeBodyBaseLocalScale = Vector3.one;
        private bool baseCaptured;

        private float currentSpeedNormalized;
        private bool isDashing;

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
            currentSpeedNormalized = Mathf.Clamp01(planarSpeed / Mathf.Max(0.1f, maxMoveSpeed));
            isDashing = dashing;

            if (unityAnimator != null && unityAnimator.runtimeAnimatorController != null)
            {
                foreach (AnimatorControllerParameter param in unityAnimator.parameters)
                {
                    if (param.type == AnimatorControllerParameterType.Float && param.name == "Speed")
                        unityAnimator.SetFloat("Speed", planarSpeed);
                    else if (param.type == AnimatorControllerParameterType.Bool && param.name == "IsDashing")
                        unityAnimator.SetBool("IsDashing", dashing);
                }
            }
        }

        private void LateUpdate()
        {
            // Eğer karakterde çalışan bir Unity AnimatorController varsa ona bırak
            if (unityAnimator != null && unityAnimator.runtimeAnimatorController != null)
            {
                return;
            }

            float dt = Time.deltaTime;
            float speedFactor = isDashing ? 1.45f : currentSpeedNormalized;

            if (speedFactor > 0.05f)
            {
                walkPhase += dt * walkCycleSpeed * Mathf.Lerp(0.65f, 1.35f, speedFactor);
            }

            if (leftLegPivot != null && rightLegPivot != null)
            {
                AnimateArticulatedLimbs(speedFactor);
            }
            else if (wholeBodyTarget != null)
            {
                AnimateWholeBodyCustom3D(speedFactor);
            }
        }

        private void AnimateArticulatedLimbs(float speedFactor)
        {
            float t = Time.time;
            float sin = Mathf.Sin(walkPhase);
            float absSin = Mathf.Abs(sin);

            // Bacaklar: ters fazda doğal yürüyüş adımı
            float legAngle = sin * legSwingAngle * speedFactor;
            leftLegPivot.localRotation = Quaternion.Euler(legAngle, 0f, 0f);
            rightLegPivot.localRotation = Quaternion.Euler(-legAngle, 0f, 0f);

            // Kollar: sol kol serbestçe sallanır, sağ kol (fenerli) dengeli şekilde hafif hareket eder
            if (leftArmPivot != null)
            {
                float idleSway = Mathf.Sin(t * 2.2f) * 3f;
                leftArmPivot.localRotation = Quaternion.Euler(-sin * armSwingAngle * speedFactor + idleSway, 0f, 0f);
            }

            if (rightArmPivot != null)
            {
                float lanternBob = Mathf.Sin(walkPhase * 2f) * 4.5f * speedFactor + Mathf.Sin(t * 2.4f) * 2.5f;
                rightArmPivot.localRotation = Quaternion.Euler(lanternBob, 0f, 0f);
            }

            // Pelerin: koşarken arkaya doğru dalgalanır, Dash'te açılır
            if (capePivot != null)
            {
                float capeLift = isDashing
                    ? 46f
                    : Mathf.Lerp(4f, 24f, speedFactor) + Mathf.Sin(t * 9f + walkPhase) * (3f + speedFactor * 6f);
                capePivot.localRotation = Quaternion.Euler(capeLift, 0f, 0f);
            }

            // Gövde: adım sekmesi + koşarken öne hafif eğilme
            if (torsoPivot != null)
            {
                float bounce = speedFactor > 0.05f
                    ? absSin * strideBounceHeight * speedFactor
                    : Mathf.Sin(t * 2.6f) * 0.018f;

                float leanX = isDashing ? 22f : speedFactor * 10f;
                float swayZ = speedFactor > 0.05f ? sin * 3.5f * speedFactor : 0f;

                torsoPivot.localPosition = new Vector3(0f, bounce, 0f);
                torsoPivot.localRotation = Quaternion.Euler(leanX, 0f, swayZ);
            }
        }

        private void AnimateWholeBodyCustom3D(float speedFactor)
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

            if (speedFactor > 0.05f)
            {
                // Canlı adım sekmesi + sağ-sol ağırlık aktarımı + koşu eğimi (Tripo3D .glb için!)
                float hopY = absSin * strideBounceHeight * 1.15f * speedFactor;
                float pitchX = isDashing ? 22f : speedFactor * 10.5f;
                float rollZ = sin * 7.5f * speedFactor;
                float yawY = sin * 5.5f * speedFactor;
                float stretchY = 1f + absSin * 0.045f * speedFactor;
                float squashXZ = 1f - absSin * 0.022f * speedFactor;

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
                // Dururken doğal nefes alma (Idle)
                float breath = Mathf.Sin(t * 2.5f);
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
