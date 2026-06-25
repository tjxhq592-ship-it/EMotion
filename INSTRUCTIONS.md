# 指示: EMotionリポジトリの初期セットアップ（方針定義段階）

現在 Phase0.5 の方針定義段階。Unityプロジェクト作成（Task01）前に、リポジトリの土台ファイルと参照整合性を整える。**既存の `Docs/` 配下の内容は変更しない（パス参照修正を除く）。新規機能・コードは追加しない（YAGNI遵守）。**

作業前に `CLAUDE.md` と `Docs/Tasks/07.開発ルール.md` を読むこと。各ファイルは**新規作成（フルファイル）**で行い、完了後に Completion Report を出すこと。

---

## A. 必須セット

### A-1. `.gitignore`（リポジトリルートに新規作成）

```gitignore
# ===== Unity =====
[Ll]ibrary/
[Tt]emp/
[Oo]bj/
[Bb]uild/
[Bb]uilds/
[Ll]ogs/
[Uu]ser[Ss]ettings/
[Mm]emoryCaptures/
.bee*
sysinfo.txt
crashlytics-build.properties

# meta は対応アセットが無視される時のみ無視
!/[Aa]ssets/**/*.meta
*.pidb.meta
*.pdb.meta
*.mdb.meta

# ビルド成果物
*.apk
*.aab
*.app
*.unitypackage

# ===== IDE (Visual Studio / Rider / VSCode) =====
.vs/
.vscode/
.idea/
*.csproj
*.unityproj
*.sln
*.suo
*.user
*.userprefs
*.booproj
*.pidb
*.svd
*.pdb
*.mdb
*.opendb
*.VC.db
ExportedObj/

# ===== OS =====
.DS_Store
Thumbs.db
desktop.ini

# ===== Secrets / 環境依存（将来のAPI用に先行設定）=====
*.env
.env.*
secrets.json
*.key
```

### A-2. `.gitattributes`（リポジトリルートに新規作成）

```gitattributes
# 改行コード正規化
* text=auto

# ===== Unity YAML（テキスト扱い＋専用マージ）=====
*.unity      merge=unityyamlmerge eol=lf
*.prefab     merge=unityyamlmerge eol=lf
*.asset      merge=unityyamlmerge eol=lf
*.meta       merge=unityyamlmerge eol=lf
*.controller merge=unityyamlmerge eol=lf
*.anim       merge=unityyamlmerge eol=lf
*.mat        merge=unityyamlmerge eol=lf

# ===== Git LFS（バイナリ資産）=====
*.vrm  filter=lfs diff=lfs merge=lfs -text
*.glb  filter=lfs diff=lfs merge=lfs -text
*.gltf filter=lfs diff=lfs merge=lfs -text
*.fbx  filter=lfs diff=lfs merge=lfs -text
*.png  filter=lfs diff=lfs merge=lfs -text
*.jpg  filter=lfs diff=lfs merge=lfs -text
*.jpeg filter=lfs diff=lfs merge=lfs -text
*.psd  filter=lfs diff=lfs merge=lfs -text
*.tga  filter=lfs diff=lfs merge=lfs -text
*.wav  filter=lfs diff=lfs merge=lfs -text
*.mp3  filter=lfs diff=lfs merge=lfs -text
*.mp4  filter=lfs diff=lfs merge=lfs -text
*.dll  filter=lfs diff=lfs merge=lfs -text
```

> ※ Git LFS はローカルで一度だけ `git lfs install` が必要（みなひろ側で実行）。未インストールなら Completion Report にその旨を記載すること。

### A-3. ルート `README.md`（リポジトリルートに新規作成）

`Docs/README.md` は残し、ルートには簡潔な入口を置く（二重管理を避け、詳細はDocsへ誘導）。

```markdown
# EMotion

Webカメラの動きをVRMアバターへリアルタイム反映するWindows向けアプリケーション。

## Status
- Phase0.5（Face Tracking PoC）進行中
- 詳細: [Docs/README.md](Docs/README.md)

## Tech Stack
Unity 6 LTS / C# / UniVRM / MediaPipe

## ドキュメント
| 文書 | 場所 |
| --- | --- |
| 開発憲章（Claude Code向け） | [CLAUDE.md](CLAUDE.md) |
| プロジェクト概要・ロードマップ | [Docs/README.md](Docs/README.md) |
| 開発ルール | [Docs/Tasks/07.開発ルール.md](Docs/Tasks/07.開発ルール.md) |
| Definition of Done | [Docs/Tasks/11.Definition of Done.md](Docs/Tasks/11.Definition%20of%20Done.md) |
| ADR運用 | [Docs/Tasks/10.Architecture Decision Records.md](Docs/Tasks/10.Architecture%20Decision%20Records.md) |

## License
Private Project. All rights reserved.
```

### A-4. 参照切れの修正（既存ファイルを編集）

`CLAUDE.md` の「ドキュメント運用」セクションの参照を実体に合わせて修正:
- `Docs/07_Development_Rules` → `Docs/Tasks/07.開発ルール.md`
- `Docs/11_Definition_of_Done` → `Docs/Tasks/11.Definition of Done.md`
- `README.md` → ルートの `README.md` と `Docs/README.md` の両方を明記

`Docs/README.md` の「Documentation」テーブル内の `.docx` 表記をすべて `.md` に修正し、実ファイル名（A-5でリネーム後の名前を含む）に合わせること。

### A-5. プロジェクト名を `EMotion` に統一（既存ファイルを編集＋1件リネーム）

正式名称を `EMotion` に確定。ドキュメント内に残る `AvatarMotion` を `EMotion` へ置換する。**`AvatarMotion_Knowledge` は `EMotion_Knowledge` へ**置換する点に注意（単純な `AvatarMotion`→`EMotion` 置換でカバーされる）。

置換対象（全箇所）:
- `CLAUDE.md` 1行目: `# AvatarMotion - Claude Code プロジェクト憲章` → `# EMotion - Claude Code プロジェクト憲章`
- `CLAUDE.md` 本文: `AvatarMotion は、…` → `EMotion は、…`
- `Docs/README.md` 1行目・本文・構成ツリーの `AvatarMotion/` → `EMotion`
- `Docs/README.md` テーブル: `00.AvatarMotion.docx` → `00.EMotion.md`（パスは `Docs/Overview/00.EMotion.md`）
- `Docs/Overview/00.AvatarMotion.md` 1行目: `# AvatarMotion` → `# EMotion`
- `Docs/Tasks/08.Repository Structure.md` 構成ツリー: `AvatarMotion/` → `EMotion/`
- `Docs/09.Obsidian ナレッジ管理ルール.md`: `AvatarMotion_Knowledge/` → `EMotion_Knowledge/`

ファイルリネーム:
- `Docs/Overview/00.AvatarMotion.md` → `Docs/Overview/00.EMotion.md`（`git mv` を使用。`Docs/README.md` 内の参照も上記の通り更新）

置換後、`grep -rn "AvatarMotion" --include="*.md" .` で残存ゼロを確認すること。

### A-6. ADR保存先の整合（既存ファイルを編集）

ADRの**正本（source of truth）はリポジトリ直下 `/ADR/`** とし、Obsidian `06_Decisions/` は閲覧・横断検索用のリンク／コピーと位置づける。現状ドキュメントは保存先をObsidian `06_Decisions/` と記述しているため、以下を修正する。

- `Docs/Tasks/10.Architecture Decision Records.md` の「# 保存場所」セクション: パスを `06_Decisions/` から **リポジトリ直下 `/ADR/`** に変更し、「Obsidian `06_Decisions/` は参照用コピー／リンクとして任意で同期する」旨を1文追記。ファイル一覧（ADR-001〜003）の表記は維持。
- `Docs/09.Obsidian ナレッジ管理ルール.md` の「# ADR運用」セクション: 「ADRの正本はリポジトリ直下 `/ADR/` に置き、`06_Decisions/` はリンク／コピーで知識を横断するための場所とする」旨を1文追記。
- `CLAUDE.md` の「# ADR運用」セクション末尾: 「ADRはリポジトリ直下 `/ADR/` に保存する（正本）。Obsidianへの転記は任意」の1文を追記。

`Docs/README.md` のADRセクションは既に保存先を `ADR/` と記述しているため変更不要（整合確認のみ）。

---

## B. ADRをrepo直下 `/ADR/` で管理（採用確定）

ADRはコードと一緒にバージョン管理するため、リポジトリ直下に `ADR/` を作成する。Obsidianの `06_Decisions/` は知識層として併用（コピー可）。

### B-1. `ADR/README.md`（インデックス）

```markdown
# Architecture Decision Records

技術的意思決定の記録。運用ルールは [Docs/Tasks/10.Architecture Decision Records.md](../Docs/Tasks/10.Architecture%20Decision%20Records.md) を参照。

| No | タイトル | Status |
| --- | --- | --- |
| ADR-001 | Unity採用 | Accepted |
| ADR-002 | UniVRM採用 | Accepted |
| ADR-003 | MediaPipe採用 | Accepted |
| ADR-004 | Windows専用アプリ採用 | Proposed |
| ADR-005 | Microsoft Store販売採用 | Proposed |
| ADR-006 | VRMフォーマット採用 | Proposed |
| ADR-007 | GitHubリポジトリ運用 | Proposed |
| ADR-008 | Obsidianナレッジ管理採用 | Proposed |

新規ADRは `_template.md` を複製して作成する。
```

### B-2. `ADR/_template.md`

`Docs/Tasks/10.Architecture Decision Records.md` 内の「ADRテンプレート」をそのまま `ADR/_template.md` として複製すること。

### B-3. 初期ADR 3件を作成（Accepted）

各ファイルはテンプレート構造に従う。記録日は `2026-06-25`（要調整）。内容はドラフトなので、みなひろのレビュー前提で簡潔に。

#### `ADR/ADR-001-Unity.md`

```markdown
# ADR-001 Unity採用

## Status
Accepted

## Date
2026-06-25

## Context
Webカメラ→VRMアバターのリアルタイム3D描画が必要。3D描画・VRM対応・Windows配布・将来のStore配布を1つの基盤で満たす実行環境を選定する必要があった。

## Decision
Unity 6 LTS を開発基盤として採用する。言語は C#。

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
```

#### `ADR/ADR-002-UniVRM.md`

```markdown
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
```

#### `ADR/ADR-003-MediaPipe.md`

```markdown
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
```

---

## C. CLAUDE.md への追記（必須・推奨共通）

CLAUDE.md の「現在の開発フェーズ」セクション直後に、以下を追記:

```markdown
## 環境バージョン

Unity: 6000.0.____f1 （※実際に使用するLTSバージョンに置換）

## 現在のアクティブTask

Task01: Unityプロジェクト作成（Docs/Tasks/02.Task01 Unityプロジェクト作成.md）
```

---

## 完了報告

`Docs/Tasks/11.Definition of Done.md` の Completion Report テンプレートに従い、作成・変更ファイル一覧、`git lfs install` の要否、推奨/必須どちらを実施したかを明記すること。**コミットはせず、変更内容をレビュー可能な状態で提示すること。**
