# ADR-002 UniVRM採用

## Status
Accepted

## Date
2026-06-25

## Context
Unity上でVRMモデルのロード・表示・ボーン操作（頭部回転）を行う必要がある。

## Decision
VRMの読み込み・表示・制御に UniVRM を採用する。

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
- UniVRM リポジトリ
