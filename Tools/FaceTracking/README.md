# FaceTracking (Python ブリッジ)

トラッキング送信スクリプト。MediaPipe で顔向き（頭部回転）・表情（blendshapes）・上半身（肩/腰ランドマーク）を推定し、UDP で Unity へ送信する。方式の背景は [ADR-010](../../ADR/ADR-010-MediaPipeBridge.md)（連携方式）/ [ADR-011](../../ADR/ADR-011-FaceExpression.md)（表情）/ [ADR-013](../../ADR/ADR-013-UpperBodyTracking.md)（上半身）を参照。

- Phase0.5 Task04/05: 頭部回転（クォータニオン）を `FaceTrackingManager` へ送信
- Phase1 Task06: 表情スコア（52種 blendshapes）を `ExpressionTrackingManager` へ送信
- Phase1.5 Task11: 上半身ランドマーク（肩/腰）を `PoseTrackingManager` へ送信

## セットアップ

```bash
pip install -r requirements.txt
```

### モデルファイルの取得

FaceLandmarker / PoseLandmarker モデルを本フォルダへ配置する（git管理外）。

PowerShell:

```powershell
curl.exe -L -o face_landmarker.task "https://storage.googleapis.com/mediapipe-models/face_landmarker/face_landmarker/float16/1/face_landmarker.task"
curl.exe -L -o pose_landmarker_lite.task "https://storage.googleapis.com/mediapipe-models/pose_landmarker/pose_landmarker_lite/float16/1/pose_landmarker_lite.task"
```

## 実行

1. Unity で MainScene を再生（各 Manager が UDP 受信を開始）
2. 本スクリプトを起動

```bash
python face_tracker.py
```

- 終了: コンソールで `Ctrl+C`（`SHOW_PREVIEW=True` のときはプレビューウィンドウで `q` キーも可）
- ポート番号は `face_tracker.py` と Unity 側を一致させること。
  - 頭部回転: `UDP_PORT`（既定 5005） ↔ `FaceTrackingManager.port`
  - 表情: `UDP_PORT_EXPRESSION`（既定 5006） ↔ `ExpressionTrackingManager.port`
  - 上半身: `UDP_PORT_POSE`（既定 5007） ↔ `PoseTrackingManager.port`

### パフォーマンス設定（Task15 / ADR-013）

顔(FaceLandmarker)と上半身(Pose)の2モデル同時実行はFPSが低下しやすい。既定値で 30fps を確保している。

- `SHOW_PREVIEW`（既定 `False`）: 動作確認用のプレビュー窓。負荷削減のため既定OFF。映像を見たいときのみ `True`。
- `POSE_DECIMATION`（既定 `2`）: Pose を N フレームに1回だけ実行する間引き。未実行フレームは Unity 側が直前値を保持する。上半身は動きが遅く平滑化も効くため体感劣化は小さい。`1` で間引き無効。
- 実測（Webカメラ30fps機）: 顔/表情 ≈30fps、上半身 ≈15fps（間引き2:1）。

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

上半身 → `5007`（`PoseTrackingManager`）:

```json
{
  "leftShoulder":  {"x": <float>, "y": <float>, "z": <float>, "v": <float>},
  "rightShoulder": {"x": <float>, "y": <float>, "z": <float>, "v": <float>},
  "leftHip":       {"x": <float>, "y": <float>, "z": <float>, "v": <float>},
  "rightHip":      {"x": <float>, "y": <float>, "z": <float>, "v": <float>}
}
```

- 頭部回転: `facial_transformation_matrixes`(MediaPipe, 右手系)の回転を `q_unity = (-x, -y, z, w)`(Z軸反転)で変換。
- 表情: FaceLandmarker の `face_blendshapes`（52種, 0.0〜1.0, ARKit系のキー名）。表情の度合いを表す連続値で、フル表情でも 1.0 ちょうどには達しない（ゲイン/しきい値で調整する）。
- 上半身: PoseLandmarker の `pose_landmarks`（正規化座標 x,y,z と可視性 v）。肩・腰のみ送信。z は相対深度で精度が低い。
- ポート分離の判断は [ADR-011](../../ADR/ADR-011-FaceExpression.md) / [ADR-013](../../ADR/ADR-013-UpperBodyTracking.md) を参照。

## 注意

- カメラは本スクリプトが占有する。Unity 側の `CameraManager`（Task03）と同時にカメラを使用しないこと。
- 左右の鏡像・軸の符号は Unity 側 `VRMHeadController` の `mirror` / `Multiplier` で調整する。
