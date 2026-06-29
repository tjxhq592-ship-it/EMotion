# FaceTracking (Python ブリッジ)

顔トラッキング送信スクリプト。MediaPipe で顔向き（頭部回転）と表情（blendshapes）を推定し、UDP で Unity へ送信する。方式の背景は [ADR-010](../../ADR/ADR-010-MediaPipeBridge.md)（連携方式）/ [ADR-011](../../ADR/ADR-011-FaceExpression.md)（表情）を参照。

- Phase0.5 Task04/05: 頭部回転（クォータニオン）を `FaceTrackingManager` へ送信
- Phase1 Task06: 表情スコア（52種 blendshapes）を同一メッセージに付加送信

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

1. Unity で MainScene を再生（`FaceTrackingManager` / `ExpressionTrackingManager` が UDP 受信を開始）
2. 本スクリプトを起動

```bash
python face_tracker.py
```

- 終了: プレビューウィンドウで `q` キー、またはコンソールで `Ctrl+C`
- ポート番号は `face_tracker.py` と Unity 側を一致させること。
  - 頭部回転: `UDP_PORT`（既定 5005） ↔ `FaceTrackingManager.port`
  - 表情: `UDP_PORT_EXPRESSION`（既定 5006） ↔ `ExpressionTrackingManager.port`

## 送信データ

頭部回転と表情は独立させ、**別ポート・別パケット**で送信する。

頭部回転 → `5005`（`FaceTrackingManager`）:

```json
{ "qx": <float>, "qy": <float>, "qz": <float>, "qw": <float> }
```

表情 → `5006`（`ExpressionTrackingManager`）:

```json
{ "jawOpen": <float>, "eyeBlinkLeft": <float>, "mouthSmileLeft": <float>, ... }
```

- 頭部回転: `facial_transformation_matrixes`(MediaPipe, 右手系)の回転を `q_unity = (-x, -y, z, w)`(Z軸反転)で変換。
- 表情: FaceLandmarker の `face_blendshapes`（52種, 0.0〜1.0, ARKit系のキー名）。表情の度合いを表す連続値で、フル表情でも 1.0 ちょうどには達しない（ゲイン/しきい値で調整する）。
- ポート分離の判断は [ADR-011](../../ADR/ADR-011-FaceExpression.md) を参照。

## 注意

- カメラは本スクリプトが占有する。Unity 側の `CameraManager`（Task03）と同時にカメラを使用しないこと。
- 左右の鏡像・軸の符号は Unity 側 `VRMHeadController` の `mirror` / `Multiplier` で調整する。
