using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

namespace EMotion.Tracking
{
    /// <summary>
    /// Python側(MediaPipe)から送られる頭部回転クォータニオンをUDPで受信する責務を持つ。
    /// 受信はバックグラウンドスレッドで行い、メインスレッドのUpdateで公開値を確定する。
    /// 反映はTask05(VRMHeadController)で行う。
    /// </summary>
    public class FaceTrackingManager : MonoBehaviour
    {
        // Python側の送信JSON {"qx":..,"qy":..,"qz":..,"qw":..} に対応する受信用構造体。
        [Serializable]
        private struct QuatMessage
        {
            public float qx;
            public float qy;
            public float qz;
            public float qw;
        }

        [Header("UDP受信設定")]
        [Tooltip("Python側(face_tracker.py)の UDP_PORT と一致させるポート番号")]
        [SerializeField] private int port = 5005;

        // 受信した最新の頭部回転(Unity空間)。Task05(VRMHeadController)から参照する。
        public Quaternion Rotation { get; private set; } = Quaternion.identity;
        public bool HasData { get; private set; }

        private UdpClient _udpClient;
        private Thread _receiveThread;
        private volatile bool _isRunning;

        private readonly object _lock = new object();
        private Quaternion _pendingRotation = Quaternion.identity;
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
                Debug.LogError($"[FaceTrackingManager] ポート{port}のUDP受信開始に失敗: {e.Message}");
                return;
            }

            _isRunning = true;
            _receiveThread = new Thread(ReceiveLoop) { IsBackground = true };
            _receiveThread.Start();
            Debug.Log($"[FaceTrackingManager] UDP受信開始 (port={port})");
        }

        /// <summary>
        /// 別スレッドでUDPパケットを受信し続け、最新の回転を保持する。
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
                    QuatMessage msg = JsonUtility.FromJson<QuatMessage>(json);

                    var rotation = new Quaternion(msg.qx, msg.qy, msg.qz, msg.qw);
                    rotation.Normalize();

                    lock (_lock)
                    {
                        _pendingRotation = rotation;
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
                    Debug.LogWarning($"[FaceTrackingManager] 受信エラー: {e.Message}");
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

                Rotation = _pendingRotation;
                _hasPending = false;
                HasData = true;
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
