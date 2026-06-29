using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

namespace EMotion.Tracking
{
    /// <summary>
    /// Python側(MediaPipe FaceLandmarker)から送られる表情スコア(blendshapes)をUDPで受信する責務を持つ。
    /// 頭部回転を受信する FaceTrackingManager とはポート・責務を分離しており(ADR-011)、本コンポーネントは
    /// 表情のみを扱う。受信はバックグラウンドスレッドで行い、メインスレッドの Update で公開値を確定する。
    /// VRMへの反映は Task08(VRMExpressionController)で行う。
    /// </summary>
    public class ExpressionTrackingManager : MonoBehaviour
    {
        /// <summary>
        /// Python側が送る blendshape スコア(0.0〜1.0)。
        /// フィールド名は MediaPipe の category_name(ARKit系)と一致させる必要がある
        /// (JsonUtility がキー名でマッピングするため)。送信側に無いキーは 0 のままになる。
        /// Task08 のマッピングで必要な項目のみを保持する。
        /// </summary>
        [Serializable]
        public struct BlendshapeFrame
        {
            // 瞬き
            public float eyeBlinkLeft;
            public float eyeBlinkRight;

            // 口(母音・開閉)
            public float jawOpen;
            public float mouthSmileLeft;
            public float mouthSmileRight;
            public float mouthPucker;
            public float mouthFunnel;
            public float mouthStretchLeft;
            public float mouthStretchRight;

            // 感情系
            public float mouthFrownLeft;
            public float mouthFrownRight;
            public float browDownLeft;
            public float browDownRight;
            public float browInnerUp;
            public float eyeWideLeft;
            public float eyeWideRight;
        }

        [Header("UDP受信設定")]
        [Tooltip("Python側(face_tracker.py)の UDP_PORT_EXPRESSION と一致させるポート番号")]
        [SerializeField] private int port = 5006;

        [Header("デバッグ")]
        [Tooltip("ONにすると受信した主要blendshape値を一定間隔でConsoleへ出力する")]
        [SerializeField] private bool logReceived = false;

        // ログ出力のスロットル(秒)。毎フレーム出力するとConsoleが溢れるため間引く。
        private const float LogIntervalSeconds = 0.5f;
        private float _lastLogTime;

        // 受信した最新の表情スコア。Task08(VRMExpressionController)から参照する。
        public BlendshapeFrame Blendshapes { get; private set; }
        public bool HasData { get; private set; }

        private UdpClient _udpClient;
        private Thread _receiveThread;
        private volatile bool _isRunning;

        private readonly object _lock = new object();
        private BlendshapeFrame _pending;
        private bool _hasPending;

        private void Start()
        {
            StartReceiving();
        }

        /// <summary>
        /// UDP受信を開始する。受信は専用のバックグラウンドスレッドで行う。
        /// </summary>
        private void StartReceiving()
        {
            try
            {
                _udpClient = new UdpClient(port);
            }
            catch (Exception e)
            {
                Debug.LogError($"[ExpressionTrackingManager] ポート{port}のUDP受信開始に失敗: {e.Message}");
                return;
            }

            _isRunning = true;
            _receiveThread = new Thread(ReceiveLoop) { IsBackground = true };
            _receiveThread.Start();
            Debug.Log($"[ExpressionTrackingManager] UDP受信開始 (port={port})");
        }

        /// <summary>
        /// 別スレッドでUDPパケットを受信し続け、最新の表情スコアを保持する。
        /// </summary>
        private void ReceiveLoop()
        {
            var remoteEndPoint = new IPEndPoint(IPAddress.Any, port);
            while (_isRunning)
            {
                try
                {
                    byte[] data = _udpClient.Receive(ref remoteEndPoint);
                    string json = Encoding.UTF8.GetString(data);
                    BlendshapeFrame frame = JsonUtility.FromJson<BlendshapeFrame>(json);

                    lock (_lock)
                    {
                        _pending = frame;
                        _hasPending = true;
                    }
                }
                catch (SocketException)
                {
                    // Close()による受信中断時の例外は正常終了として扱う。
                    break;
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[ExpressionTrackingManager] 受信エラー: {e.Message}");
                }
            }
        }

        private void Update()
        {
            lock (_lock)
            {
                if (!_hasPending)
                {
                    return;
                }

                Blendshapes = _pending;
                _hasPending = false;
                HasData = true;
            }

            if (logReceived && Time.time - _lastLogTime >= LogIntervalSeconds)
            {
                _lastLogTime = Time.time;
                BlendshapeFrame b = Blendshapes;
                Debug.Log(
                    $"[ExpressionTrackingManager] jawOpen={b.jawOpen:F2} " +
                    $"blink(L/R)={b.eyeBlinkLeft:F2}/{b.eyeBlinkRight:F2} " +
                    $"smile(L/R)={b.mouthSmileLeft:F2}/{b.mouthSmileRight:F2}");
            }
        }

        private void OnDestroy()
        {
            _isRunning = false;

            if (_udpClient != null)
            {
                _udpClient.Close();
                _udpClient = null;
            }

            if (_receiveThread != null && _receiveThread.IsAlive)
            {
                _receiveThread.Join(200);
            }
        }
    }
}
