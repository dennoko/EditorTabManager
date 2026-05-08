# EditorTabManager 開発計画

Unityで多数開かれたエディターウィンドウを効率的に管理するための拡張機能。

## 1. プロジェクト概要
Unityのエディタータブが増えすぎると、目的のウィンドウを探すのが困難になります。「EditorTabManager」は、現在開いている全てのタブをリスト化し、ワンクリックでフォーカスを切り替えられるようにするツールです。

## 2. 主な機能
- **タブ一覧の表示**: 開いている全ての `EditorWindow` をアイコン付きのリストで表示。
- **クイックフォーカス**: リスト項目をクリックすると、該当タブを最前面に表示。
- **自由な並び替え**: ドラッグ＆ドロップでリストの順序を変更可能。
- **永続化**: 並び順をプロジェクトごとに保存（ProjectSettings）。
- **自動同期**: ウィンドウの開閉を検知してリストを自動更新。
- **省スペース設計**: 狭い幅でも機能するコンパクトなUI。

## 3. 実装予定
- **UI技術**: UI Toolkit
- **ターゲットバージョン**: Unity 2022.3.22f1
- **保存形式**: JSON (ProjectSettings/EditorTabManagerSettings.json)

## 4. 開発フェーズ
1. **Phase 1: ウィンドウ走査ロジック**: `Resources.FindObjectsOfTypeAll<EditorWindow>()` を用いたタブ取得。
2. **Phase 2: UI構築**: UI Toolkit によるリスト表示とドラッグ＆ドロップ実装。
UIの詳細はdennokoworks_color_schema/内のUnity向けドキュメントを参照して実装する。
3. **Phase 3: 永続化機能**: リストの並び順を保存・読み込み。
4. **Phase 4: 自動更新と洗練**: `EditorApplication.update` による同期と、モダンなスタイリングの適用。
