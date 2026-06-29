using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UniVRM10;
using EMotion.Tracking;

namespace EMotion.Avatar
{
    /// <summary>
    /// ExpressionTrackingManager が受信した blendshapes(ARKit系) を VRM1.0 の Expression へ反映する責務を持つ。
    /// 本コンポーネントは対象の VRM アバター(Vrm10Instance を持つ root)にアタッチして使用する。
    ///
    /// マッピングは ADR-012 に準拠する。Vrm10Instance の既定更新は LateUpdate のため、
    /// 本クラスは Update() で重みを設定し同フレームで反映させる。
    /// Task09 で 瞬き/口/感情 のカテゴリ単位に ゲイン・しきい値・平滑化 を調整可能にした。
    /// Phase1 Task08/Task09 の範囲。頭部回転は VRMHeadController(Task05) が別途担当する。
    /// </summary>
    [RequireComponent(typeof(Vrm10Instance))]
    public class VRMExpressionController : MonoBehaviour
    {
        /// <summary>
        /// カテゴリ単位の調整パラメータ。
        /// gain で弱い入力を増幅し、threshold 以下をデッドゾーン化して threshold..1 を 0..1 へ再マップ、
        /// smoothingHz でフレームレート非依存のローパスをかける(0 で平滑化なし=即時反映)。
        /// </summary>
        [Serializable]
        public struct ExpressionTuning
        {
            [Tooltip("入力スコアの倍率。実測ピーク(〜0.9)を 1.0 へ引き上げる等")]
            public float gain;

            [Range(0f, 0.9f)]
            [Tooltip("この値以下を 0 とみなすデッドゾーン。微小ノイズの誤反応を抑える")]
            public float threshold;

            [Range(0f, 30f)]
            [Tooltip("平滑化(ローパス)のカットオフ。大きいほど応答的、0 で平滑化なし")]
            public float smoothingHz;
        }

        [Header("瞬き")]
        [Tooltip("ONで左右の瞬きを鏡像対応にする(自分の右目→アバター左目)。頭部のmirrorと整合")]
        [SerializeField] private bool mirrorBlink = true;

        [Tooltip("瞬きの調整。応答性を優先し平滑化は控えめが目安")]
        [SerializeField]
        private ExpressionTuning blinkTuning = new ExpressionTuning { gain = 1.2f, threshold = 0.10f, smoothingHz = 0f };

        [Header("口(母音 / 開閉)")]
        [SerializeField]
        private ExpressionTuning mouthTuning = new ExpressionTuning { gain = 1.2f, threshold = 0.10f, smoothingHz = 12f };

        [Header("感情")]
        [Tooltip("感情表情の調整。ちらつき防止のため平滑化を強めが目安")]
        [SerializeField]
        private ExpressionTuning emotionTuning = new ExpressionTuning { gain = 1.3f, threshold = 0.12f, smoothingHz = 6f };

        private Vrm10Instance _vrm;
        private ExpressionTrackingManager _expressionTracking;

        // モデルが BlinkLeft/BlinkRight を持つか。持てばウインク(左右独立)、無ければ統合Blinkへフォールバック。
        private bool _hasSeparateBlink;

        // 平滑化の前値を表情キーごとに保持する。
        private readonly Dictionary<ExpressionKey, float> _smoothed =
            new Dictionary<ExpressionKey, float>(ExpressionKey.Comparer);

        private void Start()
        {
            _vrm = GetComponent<Vrm10Instance>();

            _expressionTracking = FindFirstObjectByType<ExpressionTrackingManager>();
            if (_expressionTracking == null)
            {
                Debug.LogError("[VRMExpressionController] ExpressionTrackingManagerが見つかりません。シーンに配置してください。");
                enabled = false;
                return;
            }

            var keys = _vrm.Runtime.Expression.ExpressionKeys;
            _hasSeparateBlink = keys.Contains(ExpressionKey.BlinkLeft) && keys.Contains(ExpressionKey.BlinkRight);
        }

        private void Update()
        {
            if (!_expressionTracking.HasData)
            {
                return;
            }

            ExpressionTrackingManager.BlendshapeFrame bs = _expressionTracking.Blendshapes;
            Vrm10RuntimeExpression expression = _vrm.Runtime.Expression;

            // 瞬き。モデルがL/Rを持てばウインク(左右独立)、無ければ統合Blinkへフォールバック。
            if (_hasSeparateBlink)
            {
                // 鏡像時は自分の右目→アバター左目になるよう左右を入れ替える(頭部のmirrorと整合)。
                float left = mirrorBlink ? bs.eyeBlinkRight : bs.eyeBlinkLeft;
                float right = mirrorBlink ? bs.eyeBlinkLeft : bs.eyeBlinkRight;
                Apply(expression, ExpressionKey.BlinkLeft, left, blinkTuning);
                Apply(expression, ExpressionKey.BlinkRight, right, blinkTuning);
            }
            else
            {
                Apply(expression, ExpressionKey.Blink, Mathf.Max(bs.eyeBlinkLeft, bs.eyeBlinkRight), blinkTuning);
            }

            // 口(母音 / 開閉)。
            Apply(expression, ExpressionKey.Aa, bs.jawOpen, mouthTuning);
            Apply(expression, ExpressionKey.Ih, Average(bs.mouthStretchLeft, bs.mouthStretchRight), mouthTuning);
            Apply(expression, ExpressionKey.Ou, bs.mouthPucker, mouthTuning);
            Apply(expression, ExpressionKey.Ee, Average(bs.mouthSmileLeft, bs.mouthSmileRight), mouthTuning);
            Apply(expression, ExpressionKey.Oh, bs.mouthFunnel, mouthTuning);

            // 感情。mouthSmile は Ee と共用(ADR-012 の既知の重複)。
            Apply(expression, ExpressionKey.Happy, Average(bs.mouthSmileLeft, bs.mouthSmileRight), emotionTuning);
            Apply(expression, ExpressionKey.Angry, Average(bs.browDownLeft, bs.browDownRight), emotionTuning);
            Apply(expression, ExpressionKey.Sad, Average(bs.mouthFrownLeft, bs.mouthFrownRight), emotionTuning);
            Apply(expression, ExpressionKey.Surprised, Average(bs.eyeWideLeft, bs.eyeWideRight), emotionTuning);
            // Relaxed は入力源が未定のため設定しない(ADR-012 / Task09 で検討)。
        }

        /// <summary>
        /// 入力スコアに デッドゾーン/再マップ → gain → クランプ → 平滑化 を適用して Expression へ設定する。
        /// </summary>
        private void Apply(Vrm10RuntimeExpression expression, ExpressionKey key, float raw, ExpressionTuning t)
        {
            // しきい値以下は 0。threshold..1 を 0..1 へ線形再マップ。
            float v = 0f;
            if (raw > t.threshold)
            {
                float denom = Mathf.Max(1f - t.threshold, 1e-4f);
                v = (raw - t.threshold) / denom;
            }
            v = Mathf.Clamp01(v * t.gain);

            // フレームレート非依存ローパス。smoothingHz<=0 は即時反映。
            float prev = _smoothed.TryGetValue(key, out float p) ? p : v;
            float a = t.smoothingHz <= 0f ? 1f : 1f - Mathf.Exp(-t.smoothingHz * Time.deltaTime);
            float smoothed = Mathf.Lerp(prev, v, a);
            _smoothed[key] = smoothed;

            expression.SetWeight(key, smoothed);
        }

        private static float Average(float a, float b)
        {
            return (a + b) * 0.5f;
        }
    }
}
