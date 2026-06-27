using UnityEngine;
using EMotion.Tracking;

namespace EMotion.Avatar
{
    /// <summary>
    /// FaceTrackingManager が受信した頭部回転(クォータニオン)を VRM の Head Bone へ反映する責務を持つ。
    /// 本コンポーネントは対象の VRM アバター(Animator を持つ humanoid)にアタッチして使用する。
    ///
    /// 中立基準(_baseRotation)からの相対回転を用いるため、正面付近では identity 近傍となり
    /// ジンバルロック/±180ラップ/PnPの軸入替の影響を受けない。追従は RotateTowards による
    /// 速度制限フィルタで行い、異常値があっても自己回復しフリーズしない。
    /// Phase0.5 Task05 の範囲。表情・他ボーンは扱わない。
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class VRMHeadController : MonoBehaviour
    {
        [Header("軸ゲイン（相対回転に乗算）")]
        [Tooltip("左右(Yaw)の倍率")]
        [SerializeField] private float yawMultiplier = 1f;

        [Tooltip("上下(Pitch)の倍率")]
        [SerializeField] private float pitchMultiplier = 1f;

        [Tooltip("傾き(Roll)の倍率")]
        [SerializeField] private float rollMultiplier = 1f;

        [Header("制限 / 平滑化")]
        [Tooltip("各軸の最大回転角(度)")]
        [SerializeField] private float maxAngleDegrees = 60f;

        [Tooltip("追従の最大角速度(度/秒)。速度制限により異常値でも自己回復する")]
        [Range(30f, 1080f)]
        [SerializeField] private float maxDegreesPerSecond = 540f;

        [Tooltip("追加の平滑化係数(Hz)。フレームレート非依存のローパス")]
        [Range(0f, 30f)]
        [SerializeField] private float smoothingHz = 12f;

        [Header("フォーム / キャリブレーション")]
        [Tooltip("左右を鏡像(自分から見た向き)にする")]
        [SerializeField] private bool mirror = true;

        [Tooltip("再生中にONにすると、その瞬間の頭部姿勢を中立として取り直す（正面を向いてON）")]
        [SerializeField] private bool recalibrateNow = false;

        private Animator _animator;
        private FaceTrackingManager _faceTracking;
        private Transform _headBone;

        // Head Bone の初期ローカル回転（バインドポーズ）。反映はこの相対で行う。
        private Quaternion _initialHeadLocalRotation;

        // 「正面=中立」とみなす基準回転。最初の有効データで自動取得する。
        private bool _calibrated;
        private Quaternion _baseRotation = Quaternion.identity;

        // 速度制限の途中状態。
        private Quaternion _smoothed = Quaternion.identity;

        private void Start()
        {
            _animator = GetComponent<Animator>();
            _headBone = _animator.GetBoneTransform(HumanBodyBones.Head);
            if (_headBone == null)
            {
                Debug.LogError("[VRMHeadController] Head Boneを取得できませんでした。humanoidのVRMにアタッチしてください。");
                enabled = false;
                return;
            }

            _initialHeadLocalRotation = _headBone.localRotation;

            _faceTracking = FindFirstObjectByType<FaceTrackingManager>();
            if (_faceTracking == null)
            {
                Debug.LogError("[VRMHeadController] FaceTrackingManagerが見つかりません。シーンに配置してください。");
                enabled = false;
            }
        }

        private void LateUpdate()
        {
            if (!_faceTracking.HasData)
            {
                return;
            }

            // Python側で Unity 空間へ変換済みの頭部回転。
            Quaternion raw = _faceTracking.Rotation;

            // 最初の有効データ、または recalibrateNow 指定時に中立基準を取り込む。
            if (!_calibrated || recalibrateNow)
            {
                _baseRotation = raw;
                _smoothed = _initialHeadLocalRotation;
                _headBone.localRotation = _initialHeadLocalRotation;
                _calibrated = true;
                recalibrateNow = false;
                Debug.Log("[VRMHeadController] キャリブレーション完了（正面を中立に設定）");
                return;
            }

            // 中立基準からの相対回転。正面付近では identity 近傍になる。
            Quaternion relative = Quaternion.Inverse(_baseRotation) * raw;

            // 相対回転は小角なので安全にオイラー分解し、軸ゲイン・クランプ・鏡像を適用する。
            Vector3 euler = NormalizeEuler(relative.eulerAngles);
            float pitch = Mathf.Clamp(euler.x * pitchMultiplier, -maxAngleDegrees, maxAngleDegrees);
            float yaw = Mathf.Clamp(euler.y * yawMultiplier, -maxAngleDegrees, maxAngleDegrees);
            float roll = Mathf.Clamp(euler.z * rollMultiplier, -maxAngleDegrees, maxAngleDegrees);
            if (mirror)
            {
                yaw = -yaw;
                roll = -roll;
            }

            Quaternion delta = Quaternion.Euler(pitch, yaw, roll);
            Quaternion target = _initialHeadLocalRotation * delta;

            // 速度制限(自己回復・フリーズしない) + フレームレート非依存ローパス。
            float maxStep = maxDegreesPerSecond * Time.deltaTime;
            _smoothed = Quaternion.RotateTowards(_smoothed, target, maxStep);
            float t = 1f - Mathf.Exp(-smoothingHz * Time.deltaTime);
            _headBone.localRotation = Quaternion.Slerp(_headBone.localRotation, _smoothed, t);
        }

        /// <summary>
        /// Unityの eulerAngles([0,360))を相対角として [-180,180] に正規化する。
        /// </summary>
        private static Vector3 NormalizeEuler(Vector3 euler)
        {
            return new Vector3(NormalizeAngle(euler.x), NormalizeAngle(euler.y), NormalizeAngle(euler.z));
        }

        private static float NormalizeAngle(float angle)
        {
            angle %= 360f;
            if (angle > 180f)
            {
                angle -= 360f;
            }
            else if (angle < -180f)
            {
                angle += 360f;
            }
            return angle;
        }
    }
}
