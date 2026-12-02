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
        [Header("画像（空なら仮の顔を自動で描く）")]
        [Tooltip("客の素顔。大きさは自由（キャンバスの大きさに合わせて縮小・拡大される）")]
        public Texture2D faceTexture;
        [Tooltip("パスポート写真（お手本）")]
        public Texture2D passportTexture;

        [Header("キャンバス")]
        public int canvasSize = 512;
        public int undoCount = 20;

        [Header("一致度判定")]
        public JudgeSettings judgeSettings = new JudgeSettings();

        [Header("画面部品")]
        public MakeupCanvasView canvasView;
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

        Color[] passportPixels;

        void Start()
        {
            int size = canvasSize;

            // 画像を読む（無ければ仮の顔を描く）
            Color[] facePixels = faceTexture != null
                ? TextureUtil.ReadPixels(faceTexture, size, size)
                : PlaceholderImages.DrawFace(size, PlaceholderImages.Customer);
            passportPixels = passportTexture != null
                ? TextureUtil.ReadPixels(passportTexture, size, size)
                : PlaceholderImages.DrawFace(size, PlaceholderImages.Passport);

            // データを作る
            Document = new MakeupDocument(size, size, facePixels, undoCount);
            Brush = new BrushSettings();
            Tools = new ToolController(Document, Brush);
            Judge = new MatchJudge(judgeSettings);

            // 画面部品に渡す
            canvasView.Bind(Document, Tools, Brush);
            toolbar.Bind(Tools);
            brushSettingsUI.Bind(Brush);
            palette.Bind(Brush);
            colorPicker.Bind(Brush);
            layerPanel.Bind(Document);
            topBar.Bind(Document);
            passportView.SetImage(passportPixels, size, size);
            passportView.ColorPicked += Tools.PickColorFromPassport;
            passportView.PickFinished += Tools.PassportPickFinished;
            submitButton.onClick.AddListener(Submit);
        }

        /// <summary>「審査へ送る」：合成した顔とパスポート写真を比べて結果を出す</summary>
        public void Submit()
        {
            Color[] face = Document.Stack.GetCompositeImage();
            JudgeResult result = Judge.Evaluate(face, Document.Width, Document.Height, passportPixels, canvasSize, canvasSize);
            judgeResult.Show(result);
        }
    }
}
