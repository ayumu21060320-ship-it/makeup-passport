# メイクで入国審査ゲーム — このリポジトリで作業する Claude へ（毎回最初に読む）

偽造パスポートの顔写真に似せるように、客にメイク・特殊メイクをして入国審査を突破させるゲーム。
プレイヤーは裏の化粧師で、違法入国したい人からの依頼を受けて化粧をする。
**お絵かきではなく化粧**：最初から顔（目・眉・鼻・口・肌）が描いてある 3D の顔に、上から化粧を重ねる。
Unity（C#）で**1人で制作している**。ゲームの核は「とにかく頑張って似せる」こと。メイク画面は Photoshop のような自由な編集操作にする。

## エンジン
Unity 6000.4.0f1。決めた後は**版を上げない**（上げるときは本人に聞く）。
このリポジトリの一番上がそのまま Unity プロジェクト。Git に入れるのは `Assets/` `Packages/` `ProjectSettings/` と文書だけ
（`Library/` `Temp/` `Logs/` `UserSettings/` などは Unity が自動で作るので `.gitignore` で除外）。

## 技術の決まり
- 顔は 3D、UI は uGUI（Canvas + RawImage）。**自作のシェーダーは使わない**（Unity に最初から入っている Standard を使う）
- 塗る先は顔のテクスチャ。仮の頭は 1024x1024 全体、MakeHuman のモデルは肌テクスチャの頭の部分だけ（`MakeHumanFaceLayout`）。
  塗りは `Color[]` を直接書き換え、`LateUpdate` でまとめて `Texture2D` に反映
- 顔のテクスチャは、素顔と全レイヤーを C# で合成した1枚（レイヤーごとに材質を重ねない）
- マウスの位置から顔に線を飛ばし（MeshCollider）、当たった所の UV に塗る。線の補間は画面の上で行う
- 審査：仮の頭は正面の PhotoCamera で撮った写真どうし、MakeHuman のモデルは塗る範囲の画像どうしで比べる。
  お手本（パスポートの写真）は、同じ顔にお手本のテクスチャを貼って撮る
- コードのコメントは日本語。本人は C# は書けるがグラフィックスの知識は浅いので、分かりやすい構成を優先
- 1つのクラスに機能を詰め込まず、役割ごとに分ける

## コードの場所（`Assets/Scripts/`）
- `Core/` … 絵のデータ。`PaintLayer`（レイヤー1枚）、`LayerStack`（重なりと合成）、`BlendMath`（重ね方の式。画面では「通常」だけ使う）、
  `MakeupDocument`（取り消せる操作の入口）、`History/`（元に戻す・やり直し）
- `Tools/` … 道具。`IPaintTool` の形で作り、`ToolController` に登録する。`BrushStamper` が円形ブラシと線の補間。
  `ISurfaceMapper` が「画面の位置 → テクスチャの位置」の変換。
  `Cosmetics/` に化粧品（`CosmeticCatalog` が化粧品と色番の一覧、`MakeupKit` が今の化粧品・色・混ぜ具合）
- `Face3D/` … 3D の顔。`FaceModel`（塗る顔のモデルと素顔・お手本のテクスチャ）、`PlaceholderHead`（モデルが無いときの仮の頭）、
  `PhotoBooth`（審査の写真を撮る）、`PlaceholderFaceAreas`（仮の頭の、化粧品ごとの塗れる場所とカメラが寄る先）、
  `MakeHumanFaceLayout`（MakeHuman の肌テクスチャの中の顔の部位の位置）、`FaceDeformer`（テープで顔の形を変える）。
  モデルは `Assets/Models/<名前>/`。テープの道具は `Tools/TapeTool`
- `Judge/` … 一致度判定。`MatchJudge`（64x64 に縮小し Lab 色空間で部位ごとに比べる）、`RegionMaskSet`（部位マスク）
- `Game/` … ゲームの流れ。`ClientRequest`（依頼人1人：素顔とお手本の違い・報酬）、`GameProgress`（所持金など、依頼をまたいで残るもの）。
  依頼の画面は `UI/RequestUI`
- `Passport/` … パスポートの中身（`PassportData`。架空の国・架空の人・機械読み取りの2行）。見た目は `UI/PassportCardUI`
- `Inspection/` … 「審査へ送る」のあとの演出（`InspectionSequence`）。水で化粧が流れる処理は `Core/MakeupWash`。
  審査の場所は `Assets/Editor/InspectionAreaBuilder.cs` が組み立てる
- `UI/` … uGUI の画面部品。処理は持たず、Core / Tools を呼ぶだけ。`ModelPaintView` が中央の顔の表示と操作
- `MakeupGameRoot.cs` … 全部をつなぐ親。`PlaceholderImages.cs` … 画像が無いときの仮の顔
- `Assets/Editor/MakeupSceneSetup.cs` … メニュー「Tools/Setup Makeup Scene」でシーンを自動で組み立てる。
  画面の配置を変えるときはこのファイルを直す
- 決めたことは `docs/決めたこと.md` が正。コードを変えたらそちらも合わせる

## 毎回やること
- 作業を始めるとき: `git pull`。衝突したら、どちらを残すか本人に聞く（勝手に片方を消さない）
- 作業を終えるとき: **本人に確認せずに** commit → push して、プルリクエストを作る。変更の要約は1〜3行で伝える
  （main に入れるかどうかは、本人がプルリクエストをマージして決める）
- push の前: 50MB 超のファイルと秘密情報（パスワード・API キー・Webhook URL）が無いか確かめる。
  あれば止めて本人に知らせる（**戻せないものだけ止める。壊れたコードは止めない**）
- `.meta` ファイルは本体とセットでコミットする

## 話し方
- 1行目が結論。説明は実用から（何が変わるか → 仕組みは後で）
- ファイル名・コマンドを出すときは、それが何をするか一言添える
- Git・Unity に慣れていない前提で。1回に頼む操作は1つ。画面のどこを押すかまで書く
- 確かめていないことを「できた」と言わない（Claude の環境に Unity は無いので、Unity での動作は本人に確かめてもらう）

## 決めたことの残し方
話が一段落したら `docs/決めたこと.md` に **決めたこと／却下した案と理由／未解決** だけ書く。
日付を付ける。進み具合は書かない。

## ブランチ
普段は main で作業する。`claude/` で始まるブランチは Web・スマホの Claude Code の作業なので、
プルリクエストで main へ入れる。勝手に消さない。

## 置かないもの
- Photoshop・Blender などの作業用の元ファイル（ゲームで使う書き出し png などだけ `Assets/` に入れる）
- 秘密情報、`Library/` などエンジンが自動で作るもの（`.gitignore` 済み）

## 取り返しのつかない操作
リポジトリの削除、履歴の書き換え、force push、課金は、必ず先に本人に聞く。

## 頼まれていないものを作らない
本人が頼んでいないファイル・機能（試作、別の形式の版など）を勝手に作らない。必要そうなら先に聞く。
