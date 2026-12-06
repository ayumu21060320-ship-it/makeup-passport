using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// 場面ごとの明かりを切り替える。
    /// - Makeup：メイク中の暗い裏部屋。顔の上から吊るした電球の狭い光と、とても弱い補助の光だけ。
    ///   奥は黒い霧で闇に消す（光の輪の外は何も見えない）
    /// - Daylight：パスポートの写真を撮るとき・審査の場面。まんべんなく明るい光
    /// 明かりの強さはこの部品の Inspector で調整できる（Lamp・Fill の Light の Intensity も）。
    /// </summary>
    public class LightingRig : MonoBehaviour
    {
        public enum Mode { Makeup, Daylight }

        [Tooltip("メイク中だけ点ける明かり（電球・補助の光）")]
        public Light[] makeupLights = new Light[0];
        [Tooltip("写真と審査の場面で点ける明かり")]
        public Light[] daylightLights = new Light[0];

        [Tooltip("メイク中のまわりからの光（暗いほど闇が深い。顔の暗い側が見えなくなるなら上げる）")]
        public Color makeupAmbient = new Color(0.02f, 0.02f, 0.018f, 1f);
        [Tooltip("写真と審査の場面のまわりからの光")]
        public Color daylightAmbient = new Color(0.38f, 0.38f, 0.38f, 1f);

        [Tooltip("メイク中、奥を闇に消す黒い霧")]
        public bool makeupFog = true;
        public Color fogColor = new Color(0.005f, 0.005f, 0.005f, 1f);
        [Tooltip("カメラからこの距離までは霧がかからない（顔はカメラから約 14）")]
        public float fogStart = 16f;
        [Tooltip("カメラからこの距離で真っ黒になる（奥の壁は約 36）")]
        public float fogEnd = 30f;

        public Mode Current { get; private set; } = Mode.Daylight;

        public void SetMode(Mode mode)
        {
            Current = mode;
            foreach (var l in makeupLights) if (l != null) l.enabled = mode == Mode.Makeup;
            foreach (var l in daylightLights) if (l != null) l.enabled = mode == Mode.Daylight;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = mode == Mode.Makeup ? makeupAmbient : daylightAmbient;
            // 霧（メイク中だけ）。光の当たらない奥を黒く消す
            RenderSettings.fog = mode == Mode.Makeup && makeupFog;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
            // 空の色の映り込み（青白いつや）を、メイク中は消す
            RenderSettings.reflectionIntensity = mode == Mode.Makeup ? 0f : 1f;
        }
    }
}
