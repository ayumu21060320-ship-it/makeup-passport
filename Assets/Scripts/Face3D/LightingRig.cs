using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// 場面ごとの明かりを切り替える。
    /// - Makeup：メイク中の暗い裏部屋。顔の上から吊るした電球の狭い光と、とても弱い補助の光だけ。
    ///   奥は黒い霧で闇に消す（光の輪の外は何も見えない）
    /// - Inspection：審査の場面。天井の冷たい蛍光灯がブースと通り道だけを照らし、まわりは闇
    /// - Daylight：パスポートの写真を撮るとき。まんべんなく明るい光
    /// メイク中でも、化粧品を押して顔に寄ったときは補助の光を強め、化粧の色が見えるようにする（SetCloseUp）。
    /// 明かりの強さはこの部品の Inspector で調整できる（Lamp・Fill の Light の Intensity も）。
    /// </summary>
    public class LightingRig : MonoBehaviour
    {
        public enum Mode { Makeup, Inspection, Daylight }

        [Tooltip("メイク中だけ点ける明かり（電球・補助の光）")]
        public Light[] makeupLights = new Light[0];
        [Tooltip("写真を撮るときに点ける明かり")]
        public Light[] daylightLights = new Light[0];
        [Tooltip("審査の場面で点ける明かり（天井の蛍光灯。審査の場所を作るときに入る）")]
        public Light[] inspectionLights = new Light[0];

        [Tooltip("メイク中のまわりからの光（暗いほど闇が深い。顔の暗い側が見えなくなるなら上げる）")]
        public Color makeupAmbient = new Color(0.02f, 0.02f, 0.018f, 1f);
        [Tooltip("審査の場面のまわりからの光（少し青い）")]
        public Color inspectionAmbient = new Color(0.05f, 0.06f, 0.075f, 1f);
        [Tooltip("審査の場面で、カメラからこの距離までは霧がかからない")]
        public float inspectionFogStart = 9f;
        [Tooltip("審査の場面で、カメラからこの距離で真っ黒になる")]
        public float inspectionFogEnd = 22f;
        [Tooltip("写真を撮るときのまわりからの光")]
        public Color daylightAmbient = new Color(0.38f, 0.38f, 0.38f, 1f);

        [Tooltip("メイク中と審査の場面で、奥を闇に消す黒い霧")]
        public bool makeupFog = true;
        public Color fogColor = new Color(0.005f, 0.005f, 0.005f, 1f);
        [Tooltip("カメラからこの距離までは霧がかからない（顔はカメラから約 14）")]
        public float fogStart = 16f;
        [Tooltip("カメラからこの距離で真っ黒になる（奥の壁は約 36）")]
        public float fogEnd = 30f;

        [Header("顔に寄ったとき（化粧が見えるように明るくする）")]
        [Tooltip("全体を映すときと顔に寄ったときで強さを変える補助の光（カメラの方からの光）")]
        public Light fillLight;
        [Tooltip("全体を映すときの補助の光の強さ")]
        public float fillOverview = 0.10f;
        [Tooltip("顔に寄ったときの補助の光の強さ（目のくぼみまで見えるように）")]
        public float fillCloseUp = 0.45f;
        [Tooltip("顔に寄ったときのまわりからの光")]
        public Color closeUpAmbient = new Color(0.10f, 0.10f, 0.09f, 1f);

        public Mode Current { get; private set; } = Mode.Daylight;

        float closeUp; // 0 = 全体、1 = 顔に寄っている

        /// <summary>どれだけ顔に寄っているか（0 = 全体、1 = 寄っている）。カメラの動きに合わせて毎フレーム呼ぶ</summary>
        public void SetCloseUp(float amount)
        {
            closeUp = Mathf.Clamp01(amount);
            if (Current != Mode.Makeup) return;
            if (fillLight != null) fillLight.intensity = Mathf.Lerp(fillOverview, fillCloseUp, closeUp);
            RenderSettings.ambientLight = Color.Lerp(makeupAmbient, closeUpAmbient, closeUp);
        }

        public void SetMode(Mode mode)
        {
            Current = mode;
            foreach (var l in makeupLights) if (l != null) l.enabled = mode == Mode.Makeup;
            foreach (var l in daylightLights) if (l != null) l.enabled = mode == Mode.Daylight;
            foreach (var l in inspectionLights) if (l != null) l.enabled = mode == Mode.Inspection;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = mode == Mode.Makeup ? Color.Lerp(makeupAmbient, closeUpAmbient, closeUp)
                                        : mode == Mode.Inspection ? inspectionAmbient : daylightAmbient;
            if (mode == Mode.Makeup && fillLight != null) fillLight.intensity = Mathf.Lerp(fillOverview, fillCloseUp, closeUp);
            // 霧（メイク中と審査の場面）。光の当たらない奥を黒く消す。写真には使わない
            RenderSettings.fog = mode != Mode.Daylight && makeupFog;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogStartDistance = mode == Mode.Inspection ? inspectionFogStart : fogStart;
            RenderSettings.fogEndDistance = mode == Mode.Inspection ? inspectionFogEnd : fogEnd;
            // 空の色の映り込み（青白いつや）を、暗い場面では消す
            RenderSettings.reflectionIntensity = mode == Mode.Daylight ? 1f : 0f;
        }
    }
}
