"""
EMotion 顔トラッキング送信スクリプト (Phase0.5 Task04 / ADR-010)

Webカメラ映像から MediaPipe FaceLandmarker(Tasks API) で顔ランドマークを取得し、
頭部の Yaw / Pitch / Roll を solvePnP で推定して UDP で Unity へ送信する。

実行:   python face_tracker.py
終了:   プレビューウィンドウで q キー、またはコンソールで Ctrl+C

送信先ポートは Unity 側 FaceTrackingManager.port と一致させること。
モデル face_landmarker.task は本スクリプトと同じフォルダに配置する（README参照）。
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

# solvePnP 用の汎用3D顔モデル座標(mm)と、対応する FaceLandmarker ランドマーク索引。
LANDMARK_IDS = [1, 199, 33, 263, 61, 291]
MODEL_POINTS = np.array(
    [
        (0.0, 0.0, 0.0),        # 1  : 鼻先
        (0.0, -63.6, -12.5),    # 199: あご
        (-43.3, 32.7, -26.0),   # 33 : 左目 左端
        (43.3, 32.7, -26.0),    # 263: 右目 右端
        (-28.9, -28.9, -24.1),  # 61 : 口 左端
        (28.9, -28.9, -24.1),   # 291: 口 右端
    ],
    dtype=np.float64,
)


def estimate_head_pose(landmarks, width, height):
    """顔ランドマークから Yaw / Pitch / Roll(度) を推定して返す。失敗時 None。"""
    image_points = np.array(
        [(landmarks[i].x * width, landmarks[i].y * height) for i in LANDMARK_IDS],
        dtype=np.float64,
    )

    focal_length = width
    camera_matrix = np.array(
        [
            [focal_length, 0, width / 2],
            [0, focal_length, height / 2],
            [0, 0, 1],
        ],
        dtype=np.float64,
    )
    dist_coeffs = np.zeros((4, 1))

    success, rotation_vec, _ = cv2.solvePnP(
        MODEL_POINTS, image_points, camera_matrix, dist_coeffs,
        flags=cv2.SOLVEPNP_ITERATIVE,
    )
    if not success:
        return None

    rotation_mat, _ = cv2.Rodrigues(rotation_vec)
    euler_angles = cv2.RQDecomp3x3(rotation_mat)[0]  # (pitch, yaw, roll)
    pitch, yaw, roll = euler_angles[0], euler_angles[1], euler_angles[2]
    return yaw, pitch, roll


def create_landmarker():
    """FaceLandmarker を VIDEO モードで生成する。"""
    if not os.path.exists(MODEL_PATH):
        raise FileNotFoundError(
            f"モデルが見つかりません: {MODEL_PATH}\nREADME に従い face_landmarker.task を配置してください。"
        )
    options = vision.FaceLandmarkerOptions(
        base_options=BaseOptions(model_asset_path=MODEL_PATH),
        running_mode=vision.RunningMode.VIDEO,
        num_faces=1,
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

            height, width = frame.shape[:2]
            rgb = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)
            mp_image = mp.Image(image_format=mp.ImageFormat.SRGB, data=rgb)
            timestamp_ms = int((time.monotonic() - start_time) * 1000)

            result = landmarker.detect_for_video(mp_image, timestamp_ms)
            if result.face_landmarks:
                landmarks = result.face_landmarks[0]
                pose = estimate_head_pose(landmarks, width, height)
                if pose is not None:
                    yaw, pitch, roll = pose
                    message = json.dumps({"yaw": yaw, "pitch": pitch, "roll": roll})
                    sock.sendto(message.encode("utf-8"), (UDP_IP, UDP_PORT))
                    print(f"Yaw: {yaw:6.1f}  Pitch: {pitch:6.1f}  Roll: {roll:6.1f}")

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
