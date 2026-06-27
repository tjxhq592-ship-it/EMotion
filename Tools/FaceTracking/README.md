# FaceTracking (Python ブリッジ)

Phase0.5 Task04 の顔トラッキング送信スクリプト。MediaPipe で顔向き（Yaw/Pitch/Roll）を推定し、UDP で Unity (`FaceTrackingManager`) へ送信する。方式の背景は [ADR-010](../../ADR/ADR-010-MediaPipeBridge.md) を参照。

## セットアップ

```bash
pip install -r requirements.txt
```

### モデルファイルの取得

FaceLandmarker モデル `face_landmarker.task` を本フォルダへ配置する（git管理外）。

PowerShell:

```powershell
curl.exe -L -o face_landmarker.task "https://storage.googleapis.com/mediapipe-models/face_landmarker/face_landmarker/float16/1/face_landmarker.task"
```

## 実行

1. Unity で MainScene を再生（`FaceTrackingManager` が UDP 受信を開始）
2. 本スクリプトを起動

```bash
python face_tracker.py
```

- 終了: プレビューウィンドウで `q` キー、またはコンソールで `Ctrl+C`
- ポート番号（既定 5005）は `face_tracker.py` の `UDP_PORT` と Unity 側 `FaceTrackingManager.port` を一致させること。

## 送信データ

頭部姿勢を Unity(左手系)用クォータニオンに変換し、JSON で送信する:

```json
{"qx": <float>, "qy": <float>, "qz": <float>, "qw": <float>}
```

`facial_transformation_matrixes`(MediaPipe, 右手系)の回転を `q_unity = (-x, -y, z, w)`(Z軸反転)で変換している。

## 注意

- カメラは本スクリプトが占有する。Unity 側の `CameraManager`（Task03）と同時にカメラを使用しないこと。
- 左右の鏡像・軸の符号は Unity 側 `VRMHeadController` の `mirror` / `Multiplier` で調整する。
