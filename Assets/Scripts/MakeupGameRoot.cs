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
        public int undoCount = 20;

        [Header("一致度判定")]
        public JudgeSettings judgeSettings = new JudgeSettings();

        [Header("画面部品")]
        public ModelPaintView paintView;
        public ToolbarUI toolbar;
        public BrushSettingsUI brushSettingsUI;
        public ColorPaletteUI palette;
        public ColorPickerUI colorPicker;
        public LayerPanelUI layerPanel;
        public TopBarUI topBar;
        public PassportView passportView;
        public JudgeResultUI judgeResult;
        public Button submitButton;

        // 実行中に作るデータ（ほかのスクリプトから読める）
        public MakeupDocument Document { get; private set; }
        public BrushSettings Brush { get; private set; }
        public ToolController Tools { get; private set; }
        public MatchJudge Judge { get; private set; }

        Color[] passportPhoto; // お手本の写真（photoSize x photoSize）

        void Start()
        {
            faceModel.Setup();
            int size = faceModel.textureSize;

            // データを作る（塗る画像は顔のテクスチャ）
            Document = new MakeupDocument(size, size, faceModel.GetBasePixels(), undoCount);
            Document.NoPaintMask = faceModel.GetNoPaintMask(); // 目の上などには化粧が乗らない
            Brush = new BrushSettings();
            Tools = new ToolController(Document, Brush, paintView);
            Judge = new MatchJudge(judgeSettings);

            // 画面部品に渡す
            paintView.Bind(Document, Tools, Brush, faceModel);
            toolbar.Bind(Tools);
            brushSettingsUI.Bind(Brush);
            palette.Bind(Brush);
            colorPicker.Bind(Brush);
            layerPanel.Bind(Document);
            topBar.Bind(Document);

            // お手本：同じ顔にお手本のテクスチャを貼って、正面から撮った写真
            var passportTexture = TextureUtil.CreateTexture(size, size, faceModel.GetPassportPixels(), "PassportFace");
            passportPhoto = photoBooth.Capture(faceModel, passportTexture);
            Destroy(passportTexture);
            passportView.SetImage(passportPhoto, photoBooth.photoSize, photoBooth.photoSize);
            passportView.ColorPicked += Tools.PickColorFromPassport;
            passportView.PickFinished += Tools.PassportPickFinished;

            submitButton.onClick.AddListener(Submit);
        }

        /// <summary>「審査へ送る」：今の顔を正面から撮って、お手本の写真と比べる</summary>
        public void Submit()
        {
            paintView.FlushComposite();
            int n = photoBooth.photoSize;
            Color[] photo = photoBooth.Capture(faceModel, paintView.CompositeTexture);
            JudgeResult result = Judge.Evaluate(photo, n, n, passportPhoto, n, n);
            judgeResult.Show(result);
        }
    }
}
