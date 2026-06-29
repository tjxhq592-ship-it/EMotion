# ADR-013 上半身トラッキング方式（MediaPipe Pose 導入・第3ポート・ボーン回転直接）採用

## Status

Accepted

## Date

2026-06-28

---

## Context

Phase1.5 で上半身の向き（体幹の傾き・ねじれ・肩のすくめ）を取得し VRM へ反映する必要がある。顔の FaceLandmarker は肩・腰のランドマークを出力しないため、上半身の取得手段を新たに決める必要がある。

論点。
- 上半身ランドマークの取得手段（MediaPipe Pose の導入要否、Tasks API か solutions API か）。
- 顔（FaceLandmarker）との同居方式（同一プロセス/別プロセス、送信経路）。
- VRM への反映方式（ボーン回転直接 か IK か）。

---

## Decision

- **MediaPipe PoseLandmarker（Tasks API）を新規導入**する。顔と同じ Tasks API 流儀に揃え、`pose_landmarker_lite.task`（FPS 優先の lite）を用いる。
- 既存の Python ブリッジ（ADR-010）と**同一プロセス・同一カメラ**で顔と上半身を取得する。上半身ランドマーク（左肩11/右肩12/左腰23/右腰24）を **第3ポート `5007`** で独立送信する（頭部=5005 / 表情=5006 と分離）。
- VRM への反映は **ボーン回転直接**（中立基準からの相対回転 + クランプ + 平滑化。VRMHeadController と同思想）とする。
- 反映対象は Spine / Chest（横傾き roll・ねじれ yaw）と Left/Right Shoulder（すくめ）。**腕・手・指は本フェーズ対象外**。
- Pose の深度（z）は精度が低いため、**MVP では横傾き（roll）と肩すくめを優先**し、ねじれ（yaw）は控えめ／任意とする。

---

## Alternatives Considered

### 取得手段

- 案A: PoseLandmarker（Tasks API・採用）。顔と API が揃い、モデル管理も一貫。
- 案B: `mediapipe.solutions.pose`（旧 solutions API）。モデル自動取得で手軽だが非推奨 API。
- 案C: Holistic（顔+手+姿勢統合）。一括取得できるが本フェーズに過剰（手・顔は別系統で既に成立）。

### 反映方式

- 案A: ボーン回転直接（採用）。実装が単純で MVP 向き。精度はそこそこ。
- 案B: IK（手首位置をターゲットに逆運動学）。自然だが導入・調整コストが高く、腕を扱う段階で再検討する。

---

## Consequences

メリット
- 既存ブリッジ・既存カメラを流用し、顔・表情・上半身を疎結合（3ポート）で扱える
- Unity 側は受信のみで、反映ロジックは VRMHeadController と同思想に統一できる

デメリット / 将来的な課題
- 顔（FaceLandmarker）と Pose の 2 モデル同時実行で FPS が低下する可能性（lite で緩和。低下時は Pose の処理間引き等で対処）
- Pose 深度（z）精度が低く、ねじれ（yaw）推定が不安定。MVP は roll/shrug 優先
- `pose_landmarker.task` のモデル配置が追加で必要（README 参照）
- 腕（IK 含む）は後フェーズで別途 ADR 化する

---

## References

- 関連: [ADR-010 MediaPipe連携方式](ADR-010-MediaPipeBridge.md)
- 関連: [ADR-003 MediaPipe採用](ADR-003-MediaPipe.md)
- MediaPipe PoseLandmarker: https://ai.google.dev/edge/mediapipe/solutions/vision/pose_landmarker
