"""
EMotion 顔トラッキング送信スクリプト (Phase0.5 Task05 / ADR-010)

Webカメラ映像から MediaPipe FaceLandmarker(Tasks API) の
facial_transformation_matrixes(頭部姿勢の4x4行列) を取得し、
Unity(左手系)用の頭部回転クォータニオンへ変換して UDP で送信する。

solvePnP を用いない理由:
  顔のほぼ平面な少数点による solvePnP は解の曖昧性(反転解)があり、
  反転解が交互/持続して発生すると頭部回転が破綻するため。
  facial_transformation_matrixes は曖昧性が無く安定。

実行:   python face_tracker.py
終了:   プレビューウィンドウで q キー、またはコンソールで Ctrl+C

送信先ポートは Unity 側 FaceTrackingManager.port と一致させること。
モデル face_landmarker.task は本スクリプトと同じフォルダに配置する(README参照)。
"""

import json
import os
import socket
import time

import cv2
import numpy as np
import mediapipe as mp
from mediapipe.tasks.python import BaseOptions, vision

# ===== 設定 =====
UDP_IP = "127.0.0.1"
UDP_PORT = 5005          # Unity 側 FaceTrackingManager.port と一致させる
CAMERA_INDEX = 0         # 既定カメラ
SHOW_PREVIEW = True      # 動作確認用のプレビュー表示
MODEL_PATH = os.path.join(os.path.dirname(__file__), "face_landmarker.task")


def rotation_matrix_to_quaternion(rotation):
    """3x3 回転行列 -> クォータニオン (x, y, z, w)。Shepperd 法で数値的に安定。"""
    m00, m01, m02 = rotation[0, 0], rotation[0, 1], rotation[0, 2]
    m10, m11, m12 = rotation[1, 0], rotation[1, 1], rotation[1, 2]
    m20, m21, m22 = rotation[2, 0], rotation[2, 1], rotation[2, 2]
    trace = m00 + m11 + m22

    if trace > 0.0:
        s = 0.5 / np.sqrt(trace + 1.0)
        w = 0.25 / s
        x = (m21 - m12) * s
        y = (m02 - m20) * s
        z = (m10 - m01) * s
    elif m00 > m11 and m00 > m22:
        s = 2.0 * np.sqrt(1.0 + m00 - m11 - m22)
        w = (m21 - m12) / s
        x = 0.25 * s
        y = (m01 + m10) / s
        z = (m02 + m20) / s
    elif m11 > m22:
        s = 2.0 * np.sqrt(1.0 + m11 - m00 - m22)
        w = (m02 - m20) / s
        x = (m01 + m10) / s
        y = 0.25 * s
        z = (m12 + m21) / s
    else:
        s = 2.0 * np.sqrt(1.0 + m22 - m00 - m11)
        w = (m10 - m01) / s
        x = (m02 + m20) / s
        y = (m12 + m21) / s
        z = 0.25 * s

    quat = np.array([x, y, z, w], dtype=np.float64)
    return quat / np.linalg.norm(quat)


def mediapipe_matrix_to_unity_quaternion(matrix):
    """
    MediaPipe facial_transformation_matrix(4x4, 右手系/カメラは -Z を向く)から
    Unity(左手系)用の頭部回転クォータニオン (x, y, z, w) を返す。

    座標変換:
      右手系->左手系は Z軸反転 S=diag(1,1,-1) による R_unity = S R S。
      これはクォータニオンでは (x, y, z, w) -> (-x, -y, z, w) に相当する。
    並進(matrix[:3,3])は頭部"向き"のみ使うため未使用。
    """
    rotation = np.asarray(matrix, dtype=np.float64)[:3, :3]
    qx, qy, qz, qw = rotation_matrix_to_quaternion(rotation)
    return (-qx, -qy, qz, qw)


def create_landmarker():
    """FaceLandmarker を VIDEO モードで生成する(頭部姿勢行列の出力を有効化)。"""
    if not os.path.exists(MODEL_PATH):
        raise FileNotFoundError(
            f"モデルが見つかりません: {MODEL_PATH}\nREADME に従い face_landmarker.task を配置してください。"
        )
    options = vision.FaceLandmarkerOptions(
        base_options=BaseOptions(model_asset_path=MODEL_PATH),
        running_mode=vision.RunningMode.VIDEO,
        num_faces=1,
        output_facial_transformation_matrixes=True,  # 必須: 無いと行列が返らない
    )
    return vision.FaceLandmarker.create_from_options(options)


def main():
    sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    cap = cv2.VideoCapture(CAMERA_INDEX)
    if not cap.isOpened():
        print(f"カメラを開けませんでした (index={CAMERA_INDEX})")
        return

    landmarker = create_landmarker()
    start_time = time.monotonic()

    print(f"顔トラッキング開始 -> UDP {UDP_IP}:{UDP_PORT} (q または Ctrl+C で終了)")
    try:
        while True:
            ok, frame = cap.read()
            if not ok:
                continue

            rgb = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)
            mp_image = mp.Image(image_format=mp.ImageFormat.SRGB, data=rgb)
            timestamp_ms = int((time.monotonic() - start_time) * 1000)

            result = landmarker.detect_for_video(mp_image, timestamp_ms)
            matrices = result.facial_transformation_matrixes
            if matrices:
                qx, qy, qz, qw = mediapipe_matrix_to_unity_quaternion(matrices[0])
                message = json.dumps({"qx": qx, "qy": qy, "qz": qz, "qw": qw})
                sock.sendto(message.encode("utf-8"), (UDP_IP, UDP_PORT))
                print(f"q = ({qx:6.3f}, {qy:6.3f}, {qz:6.3f}, {qw:6.3f})")

            if SHOW_PREVIEW:
                cv2.imshow("EMotion FaceTracking", frame)
                if cv2.waitKey(1) & 0xFF == ord("q"):
                    break
    except KeyboardInterrupt:
        pass
    finally:
        landmarker.close()
        cap.release()
        cv2.destroyAllWindows()
        sock.close()
        print("顔トラッキング終了")


if __name__ == "__main__":
    main()
