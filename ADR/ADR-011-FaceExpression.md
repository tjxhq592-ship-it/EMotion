# ADR-011 表情トラッキング方式（FaceLandmarker blendshapes 流用）採用

## Status

Accepted

## Date

2026-06-27

---

## Context

Phase1 のコアである表情トラッキングで、瞬き・口開閉・感情表情（フル表情）を取得し VRM へ反映する必要がある。Phase0.5（ADR-010）で Python + UDP ブリッジによる頭部姿勢取得は成立済みであり、同経路で表情を取得できるかが論点となった。

主な選択肢は次の2つ。
- 既存の MediaPipe FaceLandmarker の `face_blendshapes`（52種の表情スコア）を流用する方式
- 上半身向けの MediaPipe Pose / Holistic を新規導入する方式

FaceLandmarker は ADR-010 時点で既に頭部姿勢行列の取得に利用しており、`output_face_blendshapes` を有効化するだけで表情スコアが追加取得できることを確認した。

---

## Decision

**FaceLandmarker の blendshapes 流用** を採用する。
- Python 側 `face_tracker.py` で `output_face_blendshapes=True` を有効化し、`face_blendshapes`（52種, 0.0〜1.0）を取得する。
- **頭部回転と表情は独立させ、別ポート・別パケットで送信する**（頭部回転 → `5005` / 表情 → `5006`）。Unity 側も受信ソケットを分離し、頭部回転は `FaceTrackingManager`、表情は `ExpressionTrackingManager` がそれぞれ独立に受信する。頭部回転パケット（`{qx,qy,qz,qw}`）は不変のため、Phase0.5 の `FaceTrackingManager` は無改修で継続動作する。
- Unity 側は Task07 で blendshapes を受信し、Task08 で VRM1.0 Expression へマッピングする。

MediaPipe Pose / Holistic は本フェーズでは導入しない（肩・腕は Phase1.5 で再検討）。

> 当初は頭部回転と表情を単一パケット（`5005`）へ統合する案だったが、頭部と表情の経路を独立に扱いたいとの方針により、別ポート（`5006`）・別パケットへ分離した。同一 UDP ポートを 2 ソケットで受信できない制約も分離の根拠となる。

---

## Alternatives Considered

### 案A: FaceLandmarker blendshapes 流用（採用）

説明: 既存ブリッジ・既存モデルをそのまま使い、出力オプションを追加する。

メリット
- 新規ライブラリ・新規モデル・新規プロセスが不要で、最短で表情取得に到達できる
- 頭部姿勢と表情を単一の検出結果から同時取得でき、経路が一貫
- ARKit 系 52 blendshapes は VRM1.0 Expression へのマッピング実績が豊富

デメリット
- 感情表情（happy/angry 等）は blendshape の合成・しきい値調整が必要
- 口の母音口形状と jawOpen の二重反映を設計で整理する必要がある

---

### 案B: MediaPipe Pose / Holistic 新規導入

説明: 上半身ランドマークを取得するパイプラインを追加する。

メリット
- 将来の Phase1.5（肩・腕）と同時に基盤を整備できる

デメリット
- 表情のみが目的の Phase1 に対し過剰（YAGNI 違反）
- 処理負荷・実装コストが増え、MVP を遅延させる

---

## Consequences

メリット
- ADR-010 の経路を維持したまま表情を追加でき、PoC からの連続性が高い
- Unity 側の頭部同期ロジックに影響を与えず段階的に拡張できる

デメリット / 将来的な課題
- 感情表情の品質は blendshape マッピング（Task08）と平滑化（Task09）の作り込みに依存する
- 頭部回転と表情で 2 ポート運用となる（localhost のため競合リスクは低い）

---

## References

- 関連: [ADR-010 MediaPipe連携方式](ADR-010-MediaPipeBridge.md)
- 関連: [ADR-003 MediaPipe採用](ADR-003-MediaPipe.md)
- MediaPipe FaceLandmarker blendshapes: https://ai.google.dev/edge/mediapipe/solutions/vision/face_landmarker
