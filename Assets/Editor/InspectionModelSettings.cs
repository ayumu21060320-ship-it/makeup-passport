using UnityEngine;

namespace Makeup.EditorTools
{
    /// <summary>
    /// 審査の場面に置く人のモデルの設定（Assets/Settings/InspectionModels.asset）。
    /// 空のままなら、シーン自動作成のときに名前に「Dummy」が付く人型のモデルを探して入れる。
    /// 見つからなければ、仮の形（カプセルと球）で作る。
    /// 別のモデルにしたいときは、この設定ファイルを選んで Inspector でモデルを入れ替え、シーンを作り直す。
    /// </summary>
    public class InspectionModelSettings : ScriptableObject
    {
        [Tooltip("審査官のモデル（人型）")]
        public GameObject inspectorModel;
        [Tooltip("警備員（警察）のモデル（人型）")]
        public GameObject guardModel;

        [Tooltip("モデルの背の高さ（メートル）。この高さに大きさを合わせる")]
        public float height = 1.75f;

        [Tooltip("審査官の制服の色")]
        public Color inspectorColor = new Color(0.12f, 0.16f, 0.28f);
        [Tooltip("警備員の制服の色")]
        public Color guardColor = new Color(0.10f, 0.10f, 0.12f);
    }
}
