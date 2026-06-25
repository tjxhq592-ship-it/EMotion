# ADR-003 MediaPipe採用

## Status
Accepted

## Date
2026-06-25

## Context
Webカメラ映像から顔の向き（Yaw / Pitch / Roll）をリアルタイム取得する必要がある（Phase0.5 のコア）。

## Decision
顔トラッキングに MediaPipe を採用する。

## Alternatives Considered
### OpenCV + dlib
- デメリット: 顔向き推定の実装・チューニングコストが高い
### Unity Barracuda + 自前モデル
- デメリット: モデル選定・前処理の負担が大きい
### ARKit / Apple Vision
- デメリット: Windows非対応（対象OS外）

## Consequences
- 顔ランドマーク取得が高速・高精度
- Unity連携方式（プラグイン/ネイティブ）の選定が今後必要（別途調査・ADR候補）
- ライセンス（Apache 2.0）を配布時に確認すること

## References
- MediaPipe ドキュメント
