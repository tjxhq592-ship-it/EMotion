# ADR-001 Unity採用

## Status
Accepted

## Date
2026-06-25

## Context
Webカメラ→VRMアバターのリアルタイム3D描画が必要。3D描画・VRM対応・Windows配布・将来のStore配布を1つの基盤で満たす実行環境を選定する必要があった。

## Decision
Unity 6 LTS を開発基盤として採用する。言語は C#。
採用バージョンは **Unity 6.3 LTS（6000.3 系）** とする（推奨パッチ 6000.3.18f1）。
当初プレースホルダだった 6.0 LTS（6000.0 系）は採用しない。理由はサポート終了が 2026年10月と近く、Microsoft Store 配布を目標とする本プロジェクトでは延命面で不利なため。6.3 LTS はサポートが 2027年12月まで。

## Alternatives Considered
### Unreal Engine
- メリット: 高品質レンダリング
- デメリット: VRMエコシステムが弱い（VRM4U頼み）、学習コスト高
### Godot
- メリット: 軽量・OSS
- デメリット: VRM/MediaPipe連携の実績が薄い
### ネイティブ（WPF + 自前glTF描画）
- メリット: 軽量
- デメリット: 3D・トラッキング・VRMを全て自前実装、現実的でない

## Consequences
- UniVRM等のVRMエコシステムをそのまま利用可能
- Microsoft Store配布経路が確立されている
- ランタイムサイズが大きめになる点は許容

## References
- Unity 6 LTS ドキュメント
- Unity 6 Releases & Support: https://unity.com/releases/unity-6/support
- Unity 6.3 LTS is Now Available: https://unity.com/blog/unity-6-3-lts-is-now-available
