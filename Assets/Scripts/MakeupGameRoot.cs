using UnityEngine;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>
    /// メイク編集画面の全体をつなぐ親。
    /// 起動時に、データ（MakeupDocument・BrushSettings・ToolController・MatchJudge）を作り、
    /// 各画面部品に渡す（Bind）。画面部品どうしは直接つながず、データを通してやり取りする。
    /// 参照はシーン自動作成（Tools/Setup Makeup Scene）が設定する。
    /// </summary>
    public class MakeupGameRoot : MonoBehaviour
    {
        [Header("顔（3D）")]
        [Tooltip("化粧をする顔のモデル。素顔・お手本のテクスチャはこの部品で設定する")]
        public FaceModel faceModel;
        [Tooltip("審査の写真を撮る場所")]
        public PhotoBooth photoBooth;
        [Tooltip("「審査へ送る」のあとの演出（空なら結果の窓だけ出す）")]
        public InspectionSequence inspection;
        [Tooltip("場面ごとの明かり（メイク中は暗い裏部屋の電球、審査の場面は明るい光）")]
        public LightingRig lighting;
        public int undoCount = 20;

        [Header("一致度判定")]
        public JudgeSettings judgeSettings = new JudgeSettings();

        [Header("画面部品")]
        public ModelPaintView paintView;
        public ToolbarUI toolbar;
        public BrushSettingsUI brushSettingsUI;
        public ShadePaletteUI shadePalette;
        public LayerPanelUI layerPanel;
        public TopBarUI topBar;
        public PassportView passportView;
        public PassportCardUI passportCard;   // 右上のパスポート（顔写真のページ）
        public JudgeResultUI judgeResult;
        public RequestUI requestUI;           // 依頼が来たときの画面
        public TargetZoomUI targetZoom;       // お手本を大きく見る窓
        public Button submitButton;

        // 実行中に作るデータ（ほかのスクリプトから読める）
        public MakeupDocument Document { get; private set; }
        public BrushSettings Brush { get; private set; }
        public ToolController Tools { get; private set; }
        public MatchJudge Judge { get; private set; }
        public MakeupKit Kit { get; private set; }

        Color[] passportPhoto; // お手本の写真（photoSize x photoSize）
        Texture2D passportPhotoTexture;
        System.Collections.Generic.List<MatchJudge.RegionMask> judgeRegions; // 本物のモデル：審査で比べる部位

        /// <summary>今回の依頼（依頼人の素顔・お手本の顔・報酬など）</summary>
        public ClientRequest Request { get; private set; }

        /// <summary>今回の依頼人のパスポートの中身（架空の人）</summary>
        public PassportData Passport => Request.passport;

        void Start()
        {
            if (lighting != null) lighting.SetMode(LightingRig.Mode.Makeup);
            if (paintView != null) paintView.lighting = lighting;
            faceModel.Setup();
            RectInt crop = faceModel.CropTexels; // テクスチャの中で塗る範囲（仮の頭は全体、本物のモデルは頭の部分）
            int w = crop.width, h = crop.height;
            int seed = GameProgress.CurrentSeed;

            // 化粧品ごとの塗れる場所の印（口紅なら唇だけ）。同じ場所の印は使い回す
            var areaMasks = new System.Collections.Generic.Dictionary<PaintArea, float[]>();
            float[] AreaMask(PaintArea area)
            {
                if (!areaMasks.TryGetValue(area, out float[] m)) areaMasks[area] = m = faceModel.GetAreaMask(area);
                return m;
            }

            // 今回の依頼人を決める（素顔とお手本の顔の違い・報酬など）
            Color[] basePixels;
            if (faceModel.IsPlaceholder)
            {
                Request = ClientRequest.Create(seed, faceModel.sex);
                faceModel.placeholderCustomer = Request.customer;
                faceModel.placeholderTarget = Request.target;
                basePixels = faceModel.GetBasePixels();
            }
            else
            {
                // 本物のモデル：素顔はモデルの肌そのまま。お手本は、その肌に化粧をした顔をコードで作る
                basePixels = faceModel.GetBasePixels();
                judgeRegions = faceModel.GetJudgeRegions();
                Request = ClientRequest.CreateForModel(seed, faceModel.sex, basePixels, w, h, AreaMask, judgeRegions);
            }

            // データを作る（塗る画像は顔のテクスチャ。レイヤーは化粧品ごとに、塗る順番で並べる）
            var cosmetics = CosmeticCatalog.CreateDefault();
            var layerNames = cosmetics.ConvertAll(c => c.name).ToArray();
            Document = new MakeupDocument(w, h, basePixels, undoCount, layerNames);
            Document.NoPaintMask = faceModel.GetNoPaintMask(); // 目の上などには化粧が乗らない
            Color[] blurredBase = null;
            for (int i = 0; i < cosmetics.Count; i++)
            {
                var layer = Document.Stack.Layers[i];
                layer.AllowedMask = AreaMask(cosmetics[i].area);
                switch (cosmetics[i].effect)
                {
                    case CosmeticEffect.Primer:
                        // 化粧下地：素顔をぼかした色を乗せる（塗った所の色むらがならされる）
                        if (blurredBase == null) blurredBase = TextureUtil.BoxBlur(basePixels, w, h, 10);
                        layer.ColorSource = blurredBase;
                        break;
                    case CosmeticEffect.Powder:
                        layer.Matte = true; // フェイスパウダー：テカりを抑える
                        break;
                }
            }
            Brush = new BrushSettings();
            Tools = new ToolController(Document, Brush, paintView);
            Judge = new MatchJudge(judgeSettings);
            Kit = new MakeupKit(cosmetics, Document, Brush, Tools);
            Tools.ColorPickHandler = Kit.PickNearest; // スポイトは、今の化粧品の中で一番近い色番を選ぶ

            // テープ（顔の形を変える）。アイテープを選んだら目元に寄る
            Tools.Register(ToolType.LiftTape, new TapeTool(TapeTool.Kind.Lift, Document, faceModel, paintView, paintView));
            Tools.Register(ToolType.EyeTape, new TapeTool(TapeTool.Kind.Eye, Document, faceModel, paintView, paintView));
            Tools.ToolChanged += t =>
            {
                if (t == ToolType.EyeTape) paintView.FocusOn(PaintArea.EyeLine);
                else if (t == ToolType.LiftTape) paintView.FocusOn(PaintArea.Skin);
            };

            // 画面部品に渡す
            paintView.Bind(Document, Tools, Brush, faceModel);
            toolbar.Bind(Tools, Kit);
            // 化粧品を押したら、その場所にカメラを寄せる（口紅なら唇）。最初は座っている上半身の全体を映しておく
            int lastCosmetic = Kit.CurrentIndex;
            Kit.Changed += () =>
            {
                if (Kit.CurrentIndex == lastCosmetic) return; // 色を変えただけなら寄らない
                lastCosmetic = Kit.CurrentIndex;
                paintView.FocusOn(Kit.Current.area);
            };
            foreach (var b in toolbar.cosmeticButtons)
                b.onClick.AddListener(() => paintView.FocusOn(Kit.Current.area)); // 選んでいる化粧品をもう一度押しても寄る
            paintView.SetFocusArea(Kit.Current.area);
            brushSettingsUI.Bind(Brush);
            shadePalette.Bind(Kit);
            layerPanel.Bind(Document);
            topBar.Bind(Document);

            // お手本：同じ顔にお手本のテクスチャを貼って、正面から撮った写真
            Texture2D passportTexture;
            if (faceModel.IsPlaceholder)
            {
                int size = faceModel.textureSize;
                passportTexture = TextureUtil.CreateTexture(size, size, faceModel.GetPassportPixels(), "PassportFace");
            }
            else
            {
                // 肌テクスチャ全体のうち、頭の部分だけをお手本の顔にする
                int full = faceModel.FullTextureSize;
                Color[] pixels = faceModel.GetFullBasePixels();
                for (int y = 0; y < h; y++)
                    System.Array.Copy(Request.targetPixels, y * w, pixels, (crop.y + y) * full + crop.x, w);
                passportTexture = TextureUtil.CreateTexture(full, full, pixels, "PassportFace");
            }
            passportPhoto = photoBooth.Capture(faceModel, passportTexture);
            Destroy(passportTexture);
            passportView.SetImage(passportPhoto, photoBooth.photoSize, photoBooth.photoSize);
            passportPhotoTexture = TextureUtil.CreateTexture(photoBooth.photoSize, photoBooth.photoSize, passportPhoto, "PassportPhoto");

            // パスポートの中身（名前・生年月日など）を、右上と審査の場面のパスポートに書く
            if (passportCard != null)
            {
                passportCard.SetData(Passport);
                passportCard.SetPhoto(passportPhotoTexture);
            }
            if (inspection != null && inspection.passportCard != null) inspection.passportCard.SetData(Passport);
            passportView.ColorPicked += Tools.PickColorFromPassport;
            passportView.PickFinished += Tools.PassportPickFinished;

            // お手本を押すと大きく表示する（スポイトのときは色を拾うだけ）。大きい方でもスポイトで色を拾える
            if (targetZoom != null)
            {
                targetZoom.Bind(passportView);
                targetZoom.view.ColorPicked += Tools.PickColorFromPassport;
                targetZoom.view.PickFinished += Tools.PassportPickFinished;
                passportView.Clicked += () =>
                {
                    if (Tools.Current != ToolType.Eyedropper) targetZoom.Show();
                };
                targetZoom.view.Clicked += () =>
                {
                    if (Tools.Current != ToolType.Eyedropper) targetZoom.Hide();
                };
            }

            submitButton.onClick.AddListener(Submit);
            if (inspection != null) inspection.Finished = OnFinished;

            // 依頼の画面を出す（引き受けたら時間が減り始める）
            topBar.SetMoney(GameProgress.Money);
            if (requestUI != null)
                requestUI.Show(Request, passportPhotoTexture,
                    onAccept: () => topBar.StartTimer(Request.timeLimitSeconds),
                    onRefuse: NextRequest);
            else
                topBar.StartTimer(Request.timeLimitSeconds);
        }

        /// <summary>審査の結果が出たあと：合格なら報酬が入る。どちらも「次の依頼へ」で続ける</summary>
        void OnFinished(JudgeResult result)
        {
            if (result.Passed)
            {
                GameProgress.Money += Request.reward;
                GameProgress.Succeeded++;
                judgeResult.footerText = $"報酬 ¥{Request.reward:N0} を受け取った　／　所持金 ¥{GameProgress.Money:N0}";
            }
            else
            {
                GameProgress.Failed++;
                judgeResult.footerText = $"報酬は無し　／　所持金 ¥{GameProgress.Money:N0}";
            }
            judgeResult.Show(result);
            judgeResult.SetCloseButton("次の依頼へ", NextRequest);
        }

        /// <summary>次の依頼人に進む（シーンを読み直す。所持金は GameProgress に残る）</summary>
        void NextRequest()
        {
            GameProgress.NextRequest();
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }

        /// <summary>「審査へ送る」：今の顔を正面から撮って、お手本の写真と比べる</summary>
        public void Submit()
        {
            if (inspection != null && inspection.IsPlaying) return;
            paintView.FlushComposite();
            int n = photoBooth.photoSize;
            JudgeResult result;
            if (faceModel.IsPlaceholder)
            {
                Color[] photo = photoBooth.Capture(faceModel, paintView.CompositeTexture);
                result = Judge.Evaluate(photo, n, n, passportPhoto, n, n);
            }
            else
            {
                // 本物のモデル：塗る範囲の画像どうしで比べる（光や影が入らないので、違いは化粧だけ）
                result = Judge.EvaluateTexture(Document.Stack.GetCompositeImage(), Request.targetPixels, Document.Width, Document.Height, judgeRegions);
            }

            // 審査の場面へ（合格ならゲートへ、不合格なら水をかけられて失敗）。審査場は暗く、ブースだけ蛍光灯で照らす
            if (inspection != null && lighting != null) lighting.SetMode(LightingRig.Mode.Inspection);
            if (inspection != null) inspection.Play(result, faceModel, Document, paintView, passportPhotoTexture);
            else OnFinished(result);
        }
    }
}
