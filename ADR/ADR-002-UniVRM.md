# ADR-002 UniVRM採用

## Status
Accepted

## Date
2026-06-25

## Context
Unity上でVRMモデルのロード・表示・ボーン操作（頭部回転）を行う必要がある。

## Decision
VRMの読み込み・表示・制御に UniVRM を採用する。
- VRMフォーマットは **VRM 1.0** を採用する（新規プロジェクトの現行標準）。
- UniVRM バージョンは **v0.131.1**。導入パッケージは `com.vrmc.gltf`（UniGLTF・基盤）と `com.vrmc.vrm`（VRM10・VRM 1.0）。
- 導入方式は `Packages/manifest.json` への git URL 追加（UPM）とする。
- VRM 0.x のソースモデルは UniVRM の VRM10 インポーターによる自動マイグレーションで VRM 1.0 として取り込む。

## Alternatives Considered
### 自前glTFローダー
- デメリット: VRM固有仕様（ボーン・表情）の実装コストが過大
### 他のVRMライブラリ
- デメリット: Unity標準的デファクトはUniVRMであり、実績・情報量で劣る

## Consequences
- VRM標準仕様に準拠でき、配布アバターの互換性が高い
- Head Boneへの回転反映（Task05）が標準APIで実現可能
- ライセンス（MIT系）を Phase4 配布時に確認すること

## References
- UniVRM リポジトリ: https://github.com/vrm-c/UniVRM
- UniVRM v0.131.1: https://github.com/vrm-c/UniVRM/releases/tag/v0.131.1
- インストール手順（vrm.dev）: https://vrm.dev/en/univrm/install/univrm_install/
- 関連: [ADR-009 レンダーパイプライン（Built-in RP）採用](ADR-009-RenderPipeline.md)
