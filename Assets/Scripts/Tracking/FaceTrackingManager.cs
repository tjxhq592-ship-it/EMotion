using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

namespace EMotion.Tracking
{
    /// <summary>
    /// Python側(MediaPipe)から送られる顔向き(Yaw/Pitch/Roll)をUDPで受信する責務を持つ。
    /// 受信はバックグラウンドスレッドで行い、メインスレッドのUpdateでConsoleへ出力する。
    /// Phase0.5 Task04の範囲。VRMへの反映はTask05(VRMHeadController)で行う。
    /// </summary>
    public class FaceTrackingManager : MonoBehaviour
    {
        // Python側の送信JSON {"yaw":..,"pitch":..,"roll":..} に対応する受信用構造体。
        [Serializable]
        private struct HeadPose
        {
            public float yaw;
            public float pitch;
            public float roll;
        }

        [Header("UDP受信設定")]
        [Tooltip("Python側(face_tracker.py)の UDP_PORT と一致させるポート番号")]
        [SerializeField] private int port = 5005;

        // 受信した最新の顔向き。Task05(VRMHeadController)から参照できるよう公開する。
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public float Roll { get; private set; }
        public bool HasData { get; private set; }

        private UdpClient _udpClient;
        private Thread _receiveThread;
        private volatile bool _isRunning;

        private readonly object _lock = new object();
        private HeadPose _latestPose;
        private bool _poseUpdated;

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
        /// 別スレッドでUDPパケットを受信し続け、最新の顔向きを保持する。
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
                    HeadPose pose = JsonUtility.FromJson<HeadPose>(json);

                    lock (_lock)
                    {
                        _latestPose = pose;
                        _poseUpdated = true;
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
            HeadPose pose;
            bool updated;
            lock (_lock)
            {
                pose = _latestPose;
                updated = _poseUpdated;
                _poseUpdated = false;
            }

            if (!updated)
            {
                return;
            }

            Yaw = pose.yaw;
            Pitch = pose.pitch;
            Roll = pose.roll;
            HasData = true;

            Debug.Log($"[FaceTracking] Yaw: {Yaw:F1}  Pitch: {Pitch:F1}  Roll: {Roll:F1}");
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
