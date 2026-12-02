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
        public Button submitButton;

        // 実行中に作るデータ（ほかのスクリプトから読める）
        public MakeupDocument Document { get; private set; }
        public BrushSettings Brush { get; private set; }
        public ToolController Tools { get; private set; }
        public MatchJudge Judge { get; private set; }
        public MakeupKit Kit { get; private set; }

        Color[] passportPhoto; // お手本の写真（photoSize x photoSize）
        Texture2D passportPhotoTexture;

        /// <summary>今回の依頼（依頼人の素顔・お手本の顔・報酬など）</summary>
        public ClientRequest Request { get; private set; }

        /// <summary>今回の依頼人のパスポートの中身（架空の人）</summary>
        public PassportData Passport => Request.passport;

        void Start()
        {
            // 今回の依頼人を決める（素顔とお手本の顔の違い・報酬など）
            Request = ClientRequest.Create(GameProgress.CurrentSeed);
            faceModel.placeholderCustomer = Request.customer;
            faceModel.placeholderTarget = Request.target;

            faceModel.Setup();
            int size = faceModel.textureSize;

            // データを作る（塗る画像は顔のテクスチャ。レイヤーは化粧品ごとに、塗る順番で並べる）
            var cosmetics = CosmeticCatalog.CreateDefault();
            var layerNames = cosmetics.ConvertAll(c => c.name).ToArray();
            Document = new MakeupDocument(size, size, faceModel.GetBasePixels(), undoCount, layerNames);
            Document.NoPaintMask = faceModel.GetNoPaintMask(); // 目の上などには化粧が乗らない

            // 化粧品ごとに塗れる場所を決める（口紅なら唇だけ）。同じ場所の印は使い回す
            var areaMasks = new System.Collections.Generic.Dictionary<PaintArea, float[]>();
            for (int i = 0; i < cosmetics.Count; i++)
            {
                var area = cosmetics[i].area;
                if (!areaMasks.TryGetValue(area, out float[] mask))
                    areaMasks[area] = mask = faceModel.GetAreaMask(area);
                Document.Stack.Layers[i].AllowedMask = mask;
            }
            Brush = new BrushSettings();
            Tools = new ToolController(Document, Brush, paintView);
            Judge = new MatchJudge(judgeSettings);
            Kit = new MakeupKit(cosmetics, Document, Brush, Tools);
            Tools.ColorPickHandler = Kit.PickNearest; // スポイトは、今の化粧品の中で一番近い色番を選ぶ

            // 画面部品に渡す
            paintView.Bind(Document, Tools, Brush, faceModel);
            toolbar.Bind(Tools, Kit);
            // 化粧品を選んだら、その場所にカメラを寄せる（口紅なら唇）
            Kit.Changed += () => paintView.FocusOn(Kit.Current.area);
            paintView.FocusOn(Kit.Current.area);
            brushSettingsUI.Bind(Brush);
            shadePalette.Bind(Kit);
            layerPanel.Bind(Document);
            topBar.Bind(Document);

            // お手本：同じ顔にお手本のテクスチャを貼って、正面から撮った写真
            var passportTexture = TextureUtil.CreateTexture(size, size, faceModel.GetPassportPixels(), "PassportFace");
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
            Color[] photo = photoBooth.Capture(faceModel, paintView.CompositeTexture);
            JudgeResult result = Judge.Evaluate(photo, n, n, passportPhoto, n, n);

            // 審査の場面へ（合格ならゲートへ、不合格なら水をかけられて失敗）
            if (inspection != null) inspection.Play(result, faceModel, Document, paintView, passportPhotoTexture);
            else OnFinished(result);
        }
    }
}
