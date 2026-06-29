# ADR-012 VRM表情マッピング方針（ARKit blendshape → VRM1.0 Expression）採用

## Status

Accepted

## Date

2026-06-28

---

## Context

Phase1 Task08 で、Python から受信した MediaPipe FaceLandmarker の blendshapes（ARKit系52種, 0.0〜1.0）を VRM1.0 の Expression へ反映する必要がある。VRM1.0（UniVRM v0.131.1）は `Vrm10Instance.Runtime.Expression.SetWeight(ExpressionKey, weight)` で各表情の重みを設定でき、プリセット（happy/angry/sad/relaxed/surprised, aa/ih/ou/ee/oh, blink/blinkLeft/blinkRight 等）を持つ。

論点は次の2つ。
- ARKit blendshape を VRM Expression へどう対応づけるか（特に複数 blendshape の合成が必要な表情）。
- 同一 blendshape が複数 Expression に使われる場合（口形状と感情の競合）の扱い。

---

## Decision

`VRMExpressionController.cs` を VRM ルート（`Vrm10Instance` を持つ GameObject）にアタッチし、
`Update()` で `ExpressionTrackingManager` の最新 blendshapes を読み取り、各 Expression の重みを `SetWeight` する。
`Vrm10Instance` の既定更新は LateUpdate のため、`Update()` で設定すれば同フレームで反映される。

### マッピング（初期版。係数調整は Task09）

| VRM Expression | 入力 blendshape |
| --- | --- |
| BlinkLeft / BlinkRight | eyeBlinkLeft / eyeBlinkRight（鏡像時は左右入替）。モデルがL/Rを持たない場合は Blink=max(L,R) へフォールバック |
| Aa | jawOpen |
| Ih | avg(mouthStretchLeft, mouthStretchRight) |
| Ou | mouthPucker |
| Ee | avg(mouthSmileLeft, mouthSmileRight) |
| Oh | mouthFunnel |
| Happy | avg(mouthSmileLeft, mouthSmileRight) |
| Angry | avg(browDownLeft, browDownRight) |
| Sad | avg(mouthFrownLeft, mouthFrownRight) |
| Surprised | avg(eyeWideLeft, eyeWideRight) |
| Relaxed | 既定 OFF（明確な単一 blendshape が無いため Task09 で検討） |

### 競合方針

- `mouthSmile` を Ee と Happy の双方で使用する。笑うと口形状も「え」寄りになるが、視覚的に自然なため許容する（既知の重複）。
- 口形状（aa/ih/ou/ee/oh）と感情表情は VRM1.0 のバリデータがブレンドする（MouthOverrideRate 等）。本コントローラは入力重みの設定に専念する。
- ゲイン・しきい値・平滑化は本 Task では導入せず、Task09 で追加する（タスク境界の明確化）。Task08 は素のマッピングと 0..1 クランプに限定する。

---

## Alternatives Considered

### 案A: 上記の固定マッピング + 後段で調整（採用）

メリット
- まず「笑顔→happy」「口開け→aa」「瞬き→blink」を最短で成立させられる
- 調整（ゲイン/しきい値/平滑化）を Task09 に分離でき、Task08 の責務が単純

デメリット
- 母音口形状（特に ih/ee）の精度は限定的で、後段調整に依存する

### 案B: blendshape をそのまま VRM のカスタム blendshape へ 1:1 流し込む

メリット
- 52種をそのまま使え表現力が高い

デメリット
- VRM1.0 標準 Expression（happy 等）を活かせず、アバター非依存性が下がる
- Phase1 のスコープ（標準表情の反映）に対し過剰

---

## Consequences

メリット
- VRM 標準 Expression を用いるためアバター差し替えに強い
- 受信（Task07）と反映（Task08）が疎結合で、調整（Task09）も独立して進められる

デメリット / 将来的な課題
- 母音口形状の自然さは調整（Task09）の作り込みに依存する
- relaxed は入力源が未定。必要なら blendshape の合成式を Task09 で定義する
- 瞬きはモデルが BlinkLeft/BlinkRight を持てば左右独立（ウインク対応、鏡像トグルあり）、持たなければ統合 Blink=max(L,R) へフォールバックする
- 動作確認に用いた AvatarSample_B は VRM0.x（実行時に VRM1.0 へ移行）。blink_l/blink_r を持つためウインク可。一方 surprised は VRM0 に存在せず移行後も生成されないため、本モデルでは Surprised は表示されない（モデル仕様）

---

## References

- 関連: [ADR-011 表情トラッキング方式](ADR-011-FaceExpression.md)
- 関連: [ADR-002 UniVRM採用](ADR-002-UniVRM.md)
- UniVRM v0.131.1 `Vrm10RuntimeExpression.SetWeight` / `ExpressionKey`
