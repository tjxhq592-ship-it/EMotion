# ADR-010 MediaPipe連携方式（Python + ソケットブリッジ）採用

## Status

Accepted

## Date

2026-06-27

---

## Context

Phase0.5 のコアである顔トラッキング（Task04）で、Webカメラ映像から頭部の Yaw / Pitch / Roll を取得し Unity へ渡す必要がある。MediaPipe を Unity で利用する方式は ADR-003 時点で「別途調査」とされ未決定だった。

主な選択肢は次の2つ。
- Python で MediaPipe を実行し、結果を Unity へ IPC（ソケット）で送る方式
- Unity プロセス内で MediaPipe を動かすネイティブプラグイン（homuler MediaPipeUnityPlugin）方式

環境確認の結果、開発機には Python 3.14 が導入済みで、`mediapipe 0.10.35` が導入可能であることを確認した。

---

## Decision

**Python + ソケットブリッジ方式** を採用する。
- Python が Webカメラ取得 → MediaPipe FaceLandmarker(Tasks API) の `facial_transformation_matrixes`(頭部姿勢4x4行列) を取得 → Unity(左手系)用の頭部回転クォータニオンへ変換 → UDP で `127.0.0.1` の Unity へ送信。
- Unity 側 `FaceTrackingManager.cs` が UDP を受信して回転(`Quaternion`)を保持、`VRMHeadController.cs` が中立基準からの相対回転として VRM 頭部へ反映（Task05）。
- Python スクリプトは Unity の `Assets/` 外（リポジトリ直下 `Tools/FaceTracking/`）に置く。

> 当初は solvePnP + オイラー角で実装したが、顔のほぼ平面な少数点による平面PnPの解の曖昧性（反転解の交互/持続発生）でジンバル/±180ラップと相まって頭部回転が破綻したため、曖昧性の無い `facial_transformation_matrixes` + クォータニオンへ変更した（Task05での不具合対応）。座標変換は右手系→左手系のZ軸反転に相当する `q_unity = (-x, -y, z, w)`。

---

## Alternatives Considered

### 方式B: homuler MediaPipeUnityPlugin（ネイティブ）

説明: MediaPipe を Unity プロセス内で実行する。

メリット
- 単一プロセスで完結し、将来の Microsoft Store 配布に有利
- Unity がカメラを所有でき Task03 と一貫

デメリット
- ネイティブライブラリのビルド／導入が重く、モデルファイル配置など手順が煩雑
- Unity 6 (6000.3) での動作実績が不確実で、セットアップで詰まるリスクが高い

---

## Consequences

メリット
- 既存 Python 環境で最短に「Yaw/Pitch/Roll が Unity Console でリアルタイム変化」を達成できる（PoC に最適）
- 角度推定（solvePnP）を Python 側で容易に実装でき、Unity 側は受信のみで疎結合
- Unity 側インターフェース（角度を受け取る `FaceTrackingManager`）は方式非依存。将来ネイティブ(方式B)へ差し替えても Task05 の頭部反映ロジックは不変

デメリット / 将来的な課題
- **配布（Phase4）で Python ランタイムの同梱が必要**（PyInstaller 等）。本 PoC の範囲外として後続フェーズで対処。必要なら方式B への移行を再評価し本 ADR を Superseded とする。
- **カメラは Python が占有**するため、Task03 の Unity 側カメラプレビューとは同時併用しない。トラッキング系統のカメラ取得は Python が担う（Task03 は Unity でのカメラ取得検証として役割を完了）。
- 角度の符号・基準・スケールはモデル/座標系依存のため、VRM への反映時（Task05）に補正が必要。

---

## References

- 関連: [ADR-003 MediaPipe採用](ADR-003-MediaPipe.md)
- homuler MediaPipeUnityPlugin: https://github.com/homuler/MediaPipeUnityPlugin
- 頭部姿勢推定(solvePnP)参考: https://github.com/shenasa-ai/head-pose-estimation
