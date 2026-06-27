using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace EMotion.Tracking
{
    /// <summary>
    /// Webカメラ映像を取得し、画面に表示する責務を持つ。
    /// デバイス列挙 → 既定カメラ選択 → WebCamTexture 再生 → RawImage へ表示までを行う。
    /// 表示用の Canvas / RawImage は本スクリプトが起動時にコード生成する（手動UI配線は不要）。
    /// Phase0.5 Task03 の範囲。顔認識・アバター制御は含まない。
    /// </summary>
    public class CameraManager : MonoBehaviour
    {
        [Header("カメラ要求設定（Inspectorで調整可能）")]
        [Tooltip("要求する映像の横幅(px)")]
        [SerializeField] private int requestedWidth = 1280;

        [Tooltip("要求する映像の高さ(px)")]
        [SerializeField] private int requestedHeight = 720;

        [Tooltip("要求するフレームレート(fps)。Phase0.5要件は30以上")]
        [SerializeField] private int requestedFps = 30;

        [Tooltip("フロントカメラのように左右反転して表示したい場合にON")]
        [SerializeField] private bool mirrorHorizontally = false;

        // 表示倍率の基準値（RawImage を親いっぱいに広げるアンカー設定で使用）
        private static readonly Vector2 AnchorMin = Vector2.zero;
        private static readonly Vector2 AnchorMax = Vector2.one;

        private WebCamTexture _webCamTexture;
        private RawImage _rawImage;
        private AspectRatioFitter _aspectFitter;

        // 表示補正（回転・アスペクト）を1度だけ適用するためのフラグ
        private bool _displayAdjusted;

        private void Start()
        {
            if (!TrySelectDefaultDevice(out string deviceName))
            {
                Debug.LogWarning("[CameraManager] 利用可能なWebカメラが見つかりませんでした。接続とプライバシー設定を確認してください。");
                return;
            }

            CreateDisplayUI();
            StartCamera(deviceName);
        }

        /// <summary>
        /// 接続中のカメラデバイスを列挙してログ出力し、既定（先頭）のデバイス名を返す。
        /// </summary>
        /// <param name="deviceName">選択された既定デバイス名</param>
        /// <returns>利用可能なデバイスが1台以上あれば true</returns>
        private bool TrySelectDefaultDevice(out string deviceName)
        {
            deviceName = null;
            WebCamDevice[] devices = WebCamTexture.devices;

            if (devices == null || devices.Length == 0)
            {
                return false;
            }

            var builder = new StringBuilder();
            builder.AppendLine($"[CameraManager] 検出カメラ {devices.Length} 台:");
            for (int i = 0; i < devices.Length; i++)
            {
                builder.AppendLine($"  [{i}] {devices[i].name} (frontFacing={devices[i].isFrontFacing})");
            }
            Debug.Log(builder.ToString());

            // 既定は先頭デバイスを採用する（Task03の最小要件）。
            deviceName = devices[0].name;
            Debug.Log($"[CameraManager] 既定カメラを選択: {deviceName}");
            return true;
        }

        /// <summary>
        /// 映像表示用の Canvas / RawImage / AspectRatioFitter をコード生成する。
        /// </summary>
        private void CreateDisplayUI()
        {
            // ScreenSpace-Overlay の Canvas を生成
            var canvasObject = new GameObject("CameraCanvas");
            canvasObject.transform.SetParent(transform, false);

            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.AddComponent<CanvasScaler>();
            canvasObject.AddComponent<GraphicRaycaster>();

            // 映像を描画する RawImage を生成し、画面いっぱいに広げる
            var imageObject = new GameObject("CameraView");
            imageObject.transform.SetParent(canvasObject.transform, false);

            _rawImage = imageObject.AddComponent<RawImage>();
            _aspectFitter = imageObject.AddComponent<AspectRatioFitter>();
            _aspectFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

            var rect = _rawImage.rectTransform;
            rect.anchorMin = AnchorMin;
            rect.anchorMax = AnchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// 指定デバイスの WebCamTexture を生成・再生し、RawImage へ割り当てる。
        /// </summary>
        private void StartCamera(string deviceName)
        {
            _webCamTexture = new WebCamTexture(deviceName, requestedWidth, requestedHeight, requestedFps);
            _rawImage.texture = _webCamTexture;
            _webCamTexture.Play();
        }

        private void Update()
        {
            // 解像度・回転情報は再生開始後しばらくして確定するため、有効になった時点で1度だけ補正する。
            if (_displayAdjusted || _webCamTexture == null || !_webCamTexture.isPlaying)
            {
                return;
            }

            // width が初期値(16)のままの間はまだ映像が来ていないので待つ
            if (_webCamTexture.width <= 16)
            {
                return;
            }

            ApplyDisplayCorrection();
            _displayAdjusted = true;
        }

        /// <summary>
        /// カメラ映像のアスペクト比・回転・左右反転を表示へ反映する。
        /// </summary>
        private void ApplyDisplayCorrection()
        {
            // アスペクト比（横/縦）を設定して歪みを防ぐ
            _aspectFitter.aspectRatio = (float)_webCamTexture.width / _webCamTexture.height;

            // デバイスが報告する回転角を打ち消す
            float rotation = -_webCamTexture.videoRotationAngle;
            _rawImage.rectTransform.localEulerAngles = new Vector3(0f, 0f, rotation);

            // 上下反転の補正＋任意の左右反転
            float scaleY = _webCamTexture.videoVerticallyMirrored ? -1f : 1f;
            float scaleX = mirrorHorizontally ? -1f : 1f;
            _rawImage.rectTransform.localScale = new Vector3(scaleX, scaleY, 1f);

            Debug.Log($"[CameraManager] 映像開始: {_webCamTexture.width}x{_webCamTexture.height}, rotation={_webCamTexture.videoRotationAngle}, verticallyMirrored={_webCamTexture.videoVerticallyMirrored}");
        }

        private void OnDestroy()
        {
            if (_webCamTexture != null)
            {
                _webCamTexture.Stop();
                _webCamTexture = null;
            }
        }
    }
}
