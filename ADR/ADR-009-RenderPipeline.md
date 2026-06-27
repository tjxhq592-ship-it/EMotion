# ADR-009 レンダーパイプライン（Built-in RP）採用

## Status

Accepted

## Date

2026-06-27

---

## Context

Unity プロジェクト作成（Task01）にあたり、レンダーパイプラインを Built-in RP / URP / HDRP から選定する必要がある。
レンダーパイプラインはプロジェクト全体に影響し、後からの変更（特に URP ⇔ Built-in）はシェーダ・マテリアル・設定の作り直しを伴い高コスト。Task02 で導入する UniVRM の MToon シェーダ対応にも直結するため、Task01 時点で確定する。

---

## Decision

**Built-in Render Pipeline** を採用する。
Unity Hub のプロジェクトテンプレートは「3D (Built-In Render Pipeline) Core」を使用する。

---

## Alternatives Considered

### URP (Universal Render Pipeline)

説明: 将来の表現拡張・Store 配布を見据えた業界標準寄りのパイプライン。

メリット
- スケーラブルで将来の機能拡張に有利
- 多くの新規 Unity プロジェクトの既定

デメリット
- UniVRM の MToon を URP で使うには URP 用シェーダ導入など初期セットアップが増える
- Phase0.5（顔向き PoC）の範囲では過剰

---

### HDRP (High Definition Render Pipeline)

説明: 高品位レンダリング向け。

メリット
- 最高品質の描画

デメリット
- 要求スペック・複雑性が高く、VRM アバター用途・PoC には不適

---

## Consequences

採用による影響

メリット
- UniVRM 標準の MToon シェーダが追加設定なしで動作し、Task02 の VRM 表示を最短で確認できる
- PoC に必要十分で、YAGNI / MVP 優先の方針に合致

デメリット / 将来的な課題
- 将来 URP の機能（高度なポストプロセス等）が必要になった場合は移行が必要
- 移行は高コストなため、Phase2（MVP）着手時に URP の要否を改めて評価し、必要なら本 ADR を Superseded として新 ADR を起票する

---

## References

- 関連: [ADR-001 Unity採用](ADR-001-Unity.md) / [ADR-002 UniVRM採用](ADR-002-UniVRM.md)
- UniVRM ドキュメント（レンダーパイプライン別の MToon 対応）
