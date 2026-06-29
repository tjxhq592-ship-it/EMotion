# EMotion

## Overview

EMotionは、Webカメラから取得した人物の動作をリアルタイムでVRMアバターへ反映するWindows向けアプリケーションです。

最終的には以下を実現することを目標とします。

* VRMアバターのリアルタイム操作
* OBS連携
* Zoom/Teams連携
* アバター作成機能
* 写真からアバター生成
* AIによる性別変換アバター
* Microsoft Storeでの販売

---

# Current Status

Current Phase

Phase0.5

Current Goal

Webカメラの顔向きを取得し、VRMアバターの頭部へ反映する。

Success Criteria

* 顔を左右に向ける

* VRMが追従する

* 顔を上下に向ける

* VRMが追従する

---

# Development Roadmap

## Phase0

技術検証

* 要件定義
* 技術選定
* アーキテクチャ設計

Status

Completed

---

## Phase0.5

Face Tracking PoC

* VRM表示
* Webカメラ取得
* 顔トラッキング
* 頭部同期

Status

Completed

---

## Phase1

Facial Expression Tracking

* 表情認識（フル表情）
* 瞬き / ウインク
* 口開閉（母音）

Status

Completed

---

## Phase1.5

Upper Body Tracking

* 上半身の向き（体幹の傾き・ねじれ）
* 肩トラッキング（すくめ）
* 腕トラッキング（後フェーズ）

Status

In Progress

---

## Phase2

MVP

* 設定画面
* VRMロード
* 設定保存
* UI改善

Status

Planned

---

## Phase3

Streaming Support

* OBS連携
* 仮想カメラ
* Discord利用

Status

Planned

---

## Phase4

Microsoft Store Release

* インストーラ
* 配布対応
* ストア公開

Status

Planned

---

## Phase5

Avatar Creator

* 顔編集
* 髪型変更
* 衣装変更

Status

Planned

---

## Phase6

AI Avatar Generation

* 写真からアバター生成
* VRM自動生成

Status

Planned

---

## Phase7

Identity Transformation

* 男性→女性
* 女性→男性
* 年齢変換

Status

Planned

---

# Technology Stack

## Engine

* Unity 6 LTS

## Language

* C#

## Avatar

* UniVRM

## Tracking

* MediaPipe

## Version Control

* Git
* GitHub

## Knowledge Management

* Obsidian

---

# Repository Structure

```text
EMotion/

├─ CLAUDE.md
├─ README.md
│
├─ Docs/
│
├─ ADR/
│
├─ Knowledge/
│
├─ Assets/
├─ Packages/
└─ ProjectSettings/
```

---

# Documentation

重要ドキュメント

| File                                            | Description       |
| ----------------------------------------------- | ----------------- |
| CLAUDE.md                                       | Claude Code向け開発憲章 |
| Docs/Overview/00.EMotion.md                     | プロジェクト概要          |
| Docs/Requirements/01.Phase0.5 要件定義.md           | Phase0.5要件        |
| Docs/Requirements/02.Phase1 要件定義.md             | Phase1要件          |
| Docs/Requirements/03.Phase1.5 要件定義.md           | Phase1.5要件        |
| Docs/Tasks/07.開発ルール.md                          | 開発ルール             |
| Docs/09.Obsidian ナレッジ管理ルール.md                   | ナレッジ運用            |
| Docs/Tasks/10.Architecture Decision Records.md  | ADR運用             |
| Docs/Tasks/11.Definition of Done.md             | 完了条件              |

---

# Development Rules

* MVP優先
* 過剰設計禁止
* Task単位実装
* ADR運用必須
* Obsidian更新必須
* Definition of Done遵守

詳細は各ドキュメント参照。

---

# ADR

重要な技術判断はADRとして記録する。

例

* Unity採用
* UniVRM採用
* MediaPipe採用

保存先

ADR/

---

# Knowledge Management

すべての重要な知見をObsidianへ保存する。

記録内容

* 調査結果
* 設計判断
* 障害対応
* 実装履歴

保存先

Knowledge/

---

# For Claude Code

作業開始前に以下を確認すること。

1. CLAUDE.md
2. 07.開発ルール.docx
3. 11.Definition of Done.docx

Task完了時は以下を出力すること。

* Completion Report
* Obsidian Note
* ADR Candidate
* Next Recommended Task

Task範囲外の機能追加は禁止。

---

# License

Private Project

All rights reserved.
