"""
EMotion トラッキング送信スクリプト (Phase1.5 Task11 / ADR-010, ADR-011, ADR-013)

Webカメラ映像から MediaPipe FaceLandmarker(Tasks API) の
facial_transformation_matrixes(頭部姿勢の4x4行列) を取得し、
Unity(左手系)用の頭部回転クォータニオンへ変換して UDP で送信する。
さらに Phase1(Task06)で face_blendshapes(52種の表情スコア)を取得する。
Phase1.5(Task11)で PoseLandmarker により上半身ランドマーク(肩・腰)も取得する。

頭部回転・表情・上半身は独立させ、別ポートへ別パケットで送信する。
  - 頭部回転 -> UDP_PORT(既定5005, Unity FaceTrackingManager)
  - 表情     -> UDP_PORT_EXPRESSION(既定5006, Unity ExpressionTrackingManager)
  - 上半身   -> UDP_PORT_POSE(既定5007, Unity PoseTrackingManager)

solvePnP を用いない理由:
  顔のほぼ平面な少数点による solvePnP は解の曖昧性(反転解)があり、
  反転解が交互/持続して発生すると頭部回転が破綻するため。
  facial_transformation_matrixes は曖昧性が無く安定。

実行:   python face_tracker.py
終了:   プレビューウィンドウで q キー、またはコンソールで Ctrl+C

送信先ポートは Unity 側の各 Manager.port とそれぞれ一致させること。
モデル face_landmarker.task / pose_landmarker_lite.task は本スクリプトと
同じフォルダに配置する(README参照)。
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
UDP_PORT = 5005             # 頭部回転: Unity 側 FaceTrackingManager.port と一致させる
UDP_PORT_EXPRESSION = 5006  # 表情: Unity 側 ExpressionTrackingManager.port と一致させる
UDP_PORT_POSE = 5007        # 上半身: Unity 側 PoseTrackingManager.port と一致させる
CAMERA_INDEX = 0         # 既定カメラ
SHOW_PREVIEW = False     # 動作確認用のプレビュー表示。負荷削減のため既定OFF(必要時Trueに)
# Pose は顔より処理が重く、毎フレーム実行すると顔+Pose同時で30fps前後に張り付く(ADR-013)。
# N フレームに1回だけ Pose を実行し、未実行フレームは Unity 側が直前値を保持する。
# 上半身は顔より動きが遅いため間引きの体感劣化は小さい。1で間引き無効。
POSE_DECIMATION = 2
MODEL_PATH = os.path.join(os.path.dirname(__file__), "face_landmarker.task")
POSE_MODEL_PATH = os.path.join(os.path.dirname(__file__), "pose_landmarker_lite.task")

# Pose の上半身ランドマークindex(MediaPipe Pose 33点)。肩・腰のみ使用する。
POSE_INDICES = {
    "leftShoulder": 11,
    "rightShoulder": 12,
    "leftHip": 23,
    "rightHip": 24,
}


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
    """FaceLandmarker を VIDEO モードで生成する(頭部姿勢行列と表情スコアの出力を有効化)。"""
    if not os.path.exists(MODEL_PATH):
        raise FileNotFoundError(
            f"モデルが見つかりません: {MODEL_PATH}\nREADME に従い face_landmarker.task を配置してください。"
        )
    options = vision.FaceLandmarkerOptions(
        base_options=BaseOptions(model_asset_path=MODEL_PATH),
        running_mode=vision.RunningMode.VIDEO,
        num_faces=1,
        output_facial_transformation_matrixes=True,  # 必須: 無いと行列が返らない
        output_face_blendshapes=True,  # Task06: 無いと表情スコアが返らない
    )
    return vision.FaceLandmarker.create_from_options(options)


def blendshapes_to_dict(blendshapes):
    """
    FaceLandmarker の face_blendshapes(1顔分の Category リスト)を
    {カテゴリ名: スコア(0.0〜1.0)} の辞書へ変換する。
    キー名は MediaPipe の category_name(ARKit系, 例: jawOpen, eyeBlinkLeft)。
    送信量削減のため小数4桁へ丸める。
    """
    return {c.category_name: round(float(c.score), 4) for c in blendshapes}


def create_pose_landmarker():
    """PoseLandmarker を VIDEO モードで生成する(上半身ランドマーク取得用)。"""
    if not os.path.exists(POSE_MODEL_PATH):
        raise FileNotFoundError(
            f"モデルが見つかりません: {POSE_MODEL_PATH}\nREADME に従い pose_landmarker_lite.task を配置してください。"
        )
    options = vision.PoseLandmarkerOptions(
        base_options=BaseOptions(model_asset_path=POSE_MODEL_PATH),
        running_mode=vision.RunningMode.VIDEO,
        num_poses=1,
    )
    return vision.PoseLandmarker.create_from_options(options)


def pose_landmarks_to_dict(landmarks):
    """
    PoseLandmarker の pose_landmarks(1人分, 正規化座標)から
    肩・腰のみを {名前: {x,y,z,v}} の辞書へ変換する。
    x,y は[0,1]の画像内正規化、z は相対深度、v は可視性。
    """
    out = {}
    for name, i in POSE_INDICES.items():
        lm = landmarks[i]
        out[name] = {
            "x": round(float(lm.x), 4),
            "y": round(float(lm.y), 4),
            "z": round(float(lm.z), 4),
            "v": round(float(lm.visibility), 3),
        }
    return out


def main():
    sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    cap = cv2.VideoCapture(CAMERA_INDEX)
    if not cap.isOpened():
        print(f"カメラを開けませんでした (index={CAMERA_INDEX})")
        return

    landmarker = create_landmarker()
    pose_landmarker = create_pose_landmarker()
    start_time = time.monotonic()

    print(
        f"トラッキング開始 -> 頭部 {UDP_IP}:{UDP_PORT} / 表情 :{UDP_PORT_EXPRESSION} / 上半身 :{UDP_PORT_POSE} "
        f"(q または Ctrl+C で終了)"
    )
    frame_index = 0
    try:
        while True:
            ok, frame = cap.read()
            if not ok:
                continue
            frame_index += 1

            rgb = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)
            mp_image = mp.Image(image_format=mp.ImageFormat.SRGB, data=rgb)
            timestamp_ms = int((time.monotonic() - start_time) * 1000)

            result = landmarker.detect_for_video(mp_image, timestamp_ms)
            matrices = result.facial_transformation_matrixes
            if matrices:
                # 頭部回転 -> 5005。表情とは独立した別パケットで送る。
                qx, qy, qz, qw = mediapipe_matrix_to_unity_quaternion(matrices[0])
                head_message = json.dumps({"qx": qx, "qy": qy, "qz": qz, "qw": qw})
                sock.sendto(head_message.encode("utf-8"), (UDP_IP, UDP_PORT))

                # Task06: 表情スコア -> 5006。検出時は matrices と対になって得られる。
                blendshapes = result.face_blendshapes
                bs = blendshapes_to_dict(blendshapes[0]) if blendshapes else {}
                if bs:
                    bs_message = json.dumps(bs)
                    sock.sendto(bs_message.encode("utf-8"), (UDP_IP, UDP_PORT_EXPRESSION))

                # 主要値を確認用に出力（値がリアルタイムに変化することを確認できる）。
                print(
                    f"q=({qx:6.3f},{qy:6.3f},{qz:6.3f},{qw:6.3f})  "
                    f"jawOpen={bs.get('jawOpen', 0.0):.2f}  "
                    f"blink(L/R)={bs.get('eyeBlinkLeft', 0.0):.2f}/{bs.get('eyeBlinkRight', 0.0):.2f}  "
                    f"smile(L/R)={bs.get('mouthSmileLeft', 0.0):.2f}/{bs.get('mouthSmileRight', 0.0):.2f}"
                )

            # Task11: 上半身 -> 5007。顔とは独立に検出・送信する。
            # Task15: 負荷削減のため POSE_DECIMATION フレームに1回だけ実行する(ADR-013)。
            if frame_index % POSE_DECIMATION == 0:
                pose_result = pose_landmarker.detect_for_video(mp_image, timestamp_ms)
                pose_lms = pose_result.pose_landmarks
                if pose_lms:
                    pose = pose_landmarks_to_dict(pose_lms[0])
                    sock.sendto(json.dumps(pose).encode("utf-8"), (UDP_IP, UDP_PORT_POSE))
                    ls, rs = pose["leftShoulder"], pose["rightShoulder"]
                    print(f"  shoulder L(y={ls['y']:.2f}) R(y={rs['y']:.2f}) tilt={ls['y'] - rs['y']:+.2f}")

            if SHOW_PREVIEW:
                cv2.imshow("EMotion FaceTracking", frame)
                if cv2.waitKey(1) & 0xFF == ord("q"):
                    break
    except KeyboardInterrupt:
        pass
    finally:
        landmarker.close()
        pose_landmarker.close()
        cap.release()
        cv2.destroyAllWindows()
        sock.close()
        print("トラッキング終了")


if __name__ == "__main__":
    main()
