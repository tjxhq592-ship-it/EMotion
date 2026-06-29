using UnityEngine;
using EMotion.Tracking;

namespace EMotion.Avatar
{
    /// <summary>
    /// PoseTrackingManager が受信した上半身ランドマーク(肩・腰)から向きを算出し、
    /// VRM の体幹(Spine/Chest)・肩(Left/Right Shoulder)へ反映する責務を持つ。
    /// 対象の VRM アバター(Animator を持つ humanoid)にアタッチして使用する。
    ///
    /// VRMHeadController と同思想で、中立基準からの相対量を用いるため正面付近では
    /// identity 近傍となる。追従は RotateTowards による速度制限 + ローパスで行い、
    /// 異常値があっても自己回復しフリーズしない。
    ///
    /// Phase1.5 Task13 の範囲。MVP として横傾き(roll)・肩すくめ(shrug)のみ反映する。
    /// ねじれ(yaw)は z 深度の精度が低く不安定なため本Taskでは扱わない(ADR-013 / Taskドキュメント参照)。
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class UpperBodyController : MonoBehaviour
    {
        [Header("横傾き(roll) ゲイン / 配分")]
        [Tooltip("肩線の傾きを体幹roll(度)へ変換する倍率")]
        [SerializeField] private float rollMultiplier = 1f;

        [Tooltip("roll の Spine への配分(0〜1)")]
        [Range(0f, 1f)]
        [SerializeField] private float spineRollShare = 0.5f;

        [Tooltip("roll の Chest への配分(0〜1)")]
        [Range(0f, 1f)]
        [SerializeField] private float chestRollShare = 0.5f;

        [Tooltip("体幹roll の最大角(度)")]
        [SerializeField] private float maxRollDegrees = 40f;

        [Tooltip("roll のデッドゾーン(度)。中立からこの角度未満の揺れは無視する。0で無効")]
        [SerializeField] private float rollDeadzoneDegrees = 2f;

        [Header("肩すくめ(shrug) ゲイン")]
        [Tooltip("肩-腰の縦距離(正規化)の差分を肩の回転(度)へ変換する倍率。正規化距離は小さいため大きめの値になる")]
        [SerializeField] private float shrugMultiplier = 300f;

        [Tooltip("肩すくめの最大角(度)")]
        [SerializeField] private float maxShrugDegrees = 25f;

        [Tooltip("肩すくめのデッドゾーン(度)。中立からこの角度未満の揺れは無視する。0で無効")]
        [SerializeField] private float shrugDeadzoneDegrees = 3f;

        [Tooltip("腰ランドマークの可視性(v)がこの値未満のときは肩すくめを中立へ戻す(着座等で腰が画角外のとき誤動作を防ぐ)")]
        [Range(0f, 1f)]
        [SerializeField] private float hipVisibilityThreshold = 0.5f;

        [Header("制限 / 平滑化")]
        [Tooltip("追従の最大角速度(度/秒)。速度制限により異常値でも自己回復する")]
        [Range(30f, 1080f)]
        [SerializeField] private float maxDegreesPerSecond = 360f;

        [Tooltip("追加の平滑化係数(Hz)。フレームレート非依存のローパス")]
        [Range(0f, 30f)]
        [SerializeField] private float smoothingHz = 10f;

        [Header("フォーム / キャリブレーション")]
        [Tooltip("左右を鏡像(自分から見た向き)にする")]
        [SerializeField] private bool mirror = true;

        [Tooltip("再生中にONにすると、その瞬間の姿勢を中立として取り直す(正面・自然姿勢でON)")]
        [SerializeField] private bool recalibrateNow = false;

        private Animator _animator;
        private PoseTrackingManager _poseTracking;

        private Transform _spineBone;
        private Transform _chestBone;
        private Transform _leftShoulderBone;
        private Transform _rightShoulderBone;

        // 各ボーンの初期ローカル回転(バインドポーズ)。反映はこの相対で行う。
        private Quaternion _spineInit;
        private Quaternion _chestInit;
        private Quaternion _leftShoulderInit;
        private Quaternion _rightShoulderInit;

        // 中立基準。最初の有効データで自動取得する。
        private bool _calibrated;
        private float _baseRollDegrees;
        private float _baseLeftShrug;   // 左: hip.y - shoulder.y(正規化)
        private float _baseRightShrug;  // 右: hip.y - shoulder.y(正規化)

        // 速度制限の途中状態(ボーンごと)。
        private Quaternion _spineSmoothed;
        private Quaternion _chestSmoothed;
        private Quaternion _leftShoulderSmoothed;
        private Quaternion _rightShoulderSmoothed;

        private void Start()
        {
            _animator = GetComponent<Animator>();

            // Chest / Shoulder はリグに存在しない場合がある。null は許容しスキップする。
            _spineBone = _animator.GetBoneTransform(HumanBodyBones.Spine);
            _chestBone = _animator.GetBoneTransform(HumanBodyBones.Chest);
            _leftShoulderBone = _animator.GetBoneTransform(HumanBodyBones.LeftShoulder);
            _rightShoulderBone = _animator.GetBoneTransform(HumanBodyBones.RightShoulder);

            if (_spineBone == null && _chestBone == null)
            {
                Debug.LogError("[UpperBodyController] Spine/Chest ボーンを取得できませんでした。humanoidのVRMにアタッチしてください。");
                enabled = false;
                return;
            }

            if (_spineBone != null) _spineInit = _spineBone.localRotation;
            if (_chestBone != null) _chestInit = _chestBone.localRotation;
            if (_leftShoulderBone != null) _leftShoulderInit = _leftShoulderBone.localRotation;
            if (_rightShoulderBone != null) _rightShoulderInit = _rightShoulderBone.localRotation;

            _spineSmoothed = _spineInit;
            _chestSmoothed = _chestInit;
            _leftShoulderSmoothed = _leftShoulderInit;
            _rightShoulderSmoothed = _rightShoulderInit;

            _poseTracking = FindFirstObjectByType<PoseTrackingManager>();
            if (_poseTracking == null)
            {
                Debug.LogError("[UpperBodyController] PoseTrackingManagerが見つかりません。シーンに配置してください。");
                enabled = false;
            }
        }

        private void LateUpdate()
        {
            if (!_poseTracking.HasData)
            {
                return;
            }

            PoseTrackingManager.PoseFrame pose = _poseTracking.Pose;

            // 肩線の傾き(度)。画像内正規化座標で atan2(Δy, Δx)。
            float dx = pose.rightShoulder.x - pose.leftShoulder.x;
            float dy = pose.rightShoulder.y - pose.leftShoulder.y;
            float rawRoll = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;

            // 肩-腰の縦距離(正規化)。肩すくめで肩が上がると距離が増える。
            float rawLeftShrug = pose.leftHip.y - pose.leftShoulder.y;
            float rawRightShrug = pose.rightHip.y - pose.rightShoulder.y;

            // 最初の有効データ、または recalibrateNow 指定時に中立基準を取り込む。
            if (!_calibrated || recalibrateNow)
            {
                _baseRollDegrees = rawRoll;
                _baseLeftShrug = rawLeftShrug;
                _baseRightShrug = rawRightShrug;
                ResetToInit();
                _calibrated = true;
                recalibrateNow = false;
                Debug.Log("[UpperBodyController] キャリブレーション完了(正面・自然姿勢を中立に設定)");
                return;
            }

            // --- 横傾き(roll) ---
            // 中立からの相対。肩は可視性が高く常時有効。
            float rollRel = NormalizeAngle(rawRoll - _baseRollDegrees) * rollMultiplier;
            rollRel = ApplyDeadzone(rollRel, rollDeadzoneDegrees);
            if (mirror)
            {
                rollRel = -rollRel;
            }
            rollRel = Mathf.Clamp(rollRel, -maxRollDegrees, maxRollDegrees);

            float spineRoll = Mathf.Clamp(rollRel * spineRollShare, -maxRollDegrees, maxRollDegrees);
            float chestRoll = Mathf.Clamp(rollRel * chestRollShare, -maxRollDegrees, maxRollDegrees);

            ApplyBone(_spineBone, ref _spineSmoothed, _spineInit, Quaternion.Euler(0f, 0f, spineRoll));
            ApplyBone(_chestBone, ref _chestSmoothed, _chestInit, Quaternion.Euler(0f, 0f, chestRoll));

            // --- 肩すくめ(shrug) ---
            // 腰の可視性が低い場合(着座等)は不安定なため中立へ戻す。
            bool hipsVisible =
                pose.leftHip.v >= hipVisibilityThreshold && pose.rightHip.v >= hipVisibilityThreshold;

            float leftShrugDeg = 0f;
            float rightShrugDeg = 0f;
            if (hipsVisible)
            {
                leftShrugDeg = ApplyDeadzone((rawLeftShrug - _baseLeftShrug) * shrugMultiplier, shrugDeadzoneDegrees);
                rightShrugDeg = ApplyDeadzone((rawRightShrug - _baseRightShrug) * shrugMultiplier, shrugDeadzoneDegrees);
                leftShrugDeg = Mathf.Clamp(leftShrugDeg, -maxShrugDegrees, maxShrugDegrees);
                rightShrugDeg = Mathf.Clamp(rightShrugDeg, -maxShrugDegrees, maxShrugDegrees);
            }

            // 左右の肩は逆符号で上げる。符号・軸はリグ依存のため mirror / multiplier で実機調整する。
            float leftSign = mirror ? -1f : 1f;
            float rightSign = -leftSign;
            ApplyBone(_leftShoulderBone, ref _leftShoulderSmoothed, _leftShoulderInit,
                Quaternion.Euler(0f, 0f, leftShrugDeg * leftSign));
            ApplyBone(_rightShoulderBone, ref _rightShoulderSmoothed, _rightShoulderInit,
                Quaternion.Euler(0f, 0f, rightShrugDeg * rightSign));
        }

        /// <summary>
        /// 1ボーンへ「初期回転 × delta」を速度制限 + ローパスで反映する。bone が null の場合は何もしない。
        /// </summary>
        private void ApplyBone(Transform bone, ref Quaternion smoothed, Quaternion init, Quaternion delta)
        {
            if (bone == null)
            {
                return;
            }

            Quaternion target = init * delta;
            float maxStep = maxDegreesPerSecond * Time.deltaTime;
            smoothed = Quaternion.RotateTowards(smoothed, target, maxStep);
            // smoothingHz=0 はローパス無効(素のマッピング)。t=0 だと更新が止まるため t=1 でバイパスする。
            float t = smoothingHz > 0f ? 1f - Mathf.Exp(-smoothingHz * Time.deltaTime) : 1f;
            bone.localRotation = Quaternion.Slerp(bone.localRotation, smoothed, t);
        }

        /// <summary>
        /// 中立付近の微小な揺れ(ノイズ)を切り捨てるデッドゾーン。
        /// |value| が threshold 未満なら 0、超える分のみを残す(減算式)ため境界で段差が出ない。
        /// threshold=0 で無効(素通し)。
        /// </summary>
        private static float ApplyDeadzone(float value, float threshold)
        {
            if (threshold <= 0f)
            {
                return value;
            }
            if (Mathf.Abs(value) <= threshold)
            {
                return 0f;
            }
            return value - Mathf.Sign(value) * threshold;
        }

        /// <summary>
        /// 全ボーンを初期回転へ戻し、平滑化途中状態も初期化する(キャリブレーション時)。
        /// </summary>
        private void ResetToInit()
        {
            if (_spineBone != null) { _spineBone.localRotation = _spineInit; _spineSmoothed = _spineInit; }
            if (_chestBone != null) { _chestBone.localRotation = _chestInit; _chestSmoothed = _chestInit; }
            if (_leftShoulderBone != null) { _leftShoulderBone.localRotation = _leftShoulderInit; _leftShoulderSmoothed = _leftShoulderInit; }
            if (_rightShoulderBone != null) { _rightShoulderBone.localRotation = _rightShoulderInit; _rightShoulderSmoothed = _rightShoulderInit; }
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
