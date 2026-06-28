using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

namespace EMotion.Tracking
{
    /// <summary>
    /// Python側(MediaPipe PoseLandmarker)から送られる上半身ランドマーク(肩・腰)をUDPで受信する責務を持つ。
    /// 頭部回転(FaceTrackingManager)・表情(ExpressionTrackingManager)とはポート・責務を分離しており(ADR-013)、
    /// 本コンポーネントは上半身のみを扱う。受信はバックグラウンドスレッドで行い、メインスレッドの Update で公開値を確定する。
    /// VRMへの反映は Task13(上半身向き反映)で行う。
    /// </summary>
    public class PoseTrackingManager : MonoBehaviour
    {
        /// <summary>
        /// 1ランドマークの正規化座標と可視性。
        /// フィールド名は送信側(face_tracker.py)の x/y/z/v と一致させる必要がある(JsonUtilityがキー名でマッピングするため)。
        /// x,y は画像内正規化[0,1]、z は相対深度、v は可視性(visibility)。
        /// </summary>
        [Serializable]
        public struct PoseLandmark
        {
            public float x;
            public float y;
            public float z;
            public float v;
        }

        /// <summary>
        /// Python側が送る上半身ランドマーク一式。フィールド名は送信側JSONのキー名と一致させる。
        /// JsonUtility はネストした [Serializable] 構造体をキー名でマッピングする。
        /// </summary>
        [Serializable]
        public struct PoseFrame
        {
            public PoseLandmark leftShoulder;
            public PoseLandmark rightShoulder;
            public PoseLandmark leftHip;
            public PoseLandmark rightHip;
        }

        [Header("UDP受信設定")]
        [Tooltip("Python側(face_tracker.py)の UDP_PORT_POSE と一致させるポート番号")]
        [SerializeField] private int port = 5007;

        [Header("デバッグ")]
        [Tooltip("ONにすると受信した主要ランドマーク値を一定間隔でConsoleへ出力する")]
        [SerializeField] private bool logReceived = false;

        // ログ出力のスロットル(秒)。毎フレーム出力するとConsoleが溢れるため間引く。
        private const float LogIntervalSeconds = 0.5f;
        private float _lastLogTime;

        // 受信した最新の上半身ランドマーク。Task13(上半身向き反映)から参照する。
        public PoseFrame Pose { get; private set; }
        public bool HasData { get; private set; }

        private UdpClient _udpClient;
        private Thread _receiveThread;
        private volatile bool _isRunning;

        private readonly object _lock = new object();
        private PoseFrame _pending;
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
                Debug.LogError($"[PoseTrackingManager] ポート{port}のUDP受信開始に失敗: {e.Message}");
                return;
            }

            _isRunning = true;
            _receiveThread = new Thread(ReceiveLoop) { IsBackground = true };
            _receiveThread.Start();
            Debug.Log($"[PoseTrackingManager] UDP受信開始 (port={port})");
        }

        /// <summary>
        /// 別スレッドでUDPパケットを受信し続け、最新の上半身ランドマークを保持する。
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
                    PoseFrame frame = JsonUtility.FromJson<PoseFrame>(json);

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
                    Debug.LogWarning($"[PoseTrackingManager] 受信エラー: {e.Message}");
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

                Pose = _pending;
                _hasPending = false;
                HasData = true;
            }

            if (logReceived && Time.time - _lastLogTime >= LogIntervalSeconds)
            {
                _lastLogTime = Time.time;
                PoseFrame p = Pose;
                Debug.Log(
                    $"[PoseTrackingManager] " +
                    $"shoulder L(y={p.leftShoulder.y:F2},v={p.leftShoulder.v:F2}) " +
                    $"R(y={p.rightShoulder.y:F2},v={p.rightShoulder.v:F2}) " +
                    $"tilt={p.leftShoulder.y - p.rightShoulder.y:+0.00;-0.00}");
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
