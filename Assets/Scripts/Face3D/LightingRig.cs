using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// 場面ごとの明かりを切り替える。
    /// - Makeup：メイク中の暗い裏部屋。顔の斜め上の電球 1 つと、とても弱い補助の光だけ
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
        public Color makeupAmbient = new Color(0.07f, 0.065f, 0.06f, 1f);
        [Tooltip("写真と審査の場面のまわりからの光")]
        public Color daylightAmbient = new Color(0.38f, 0.38f, 0.38f, 1f);

        public Mode Current { get; private set; } = Mode.Daylight;

        public void SetMode(Mode mode)
        {
            Current = mode;
            foreach (var l in makeupLights) if (l != null) l.enabled = mode == Mode.Makeup;
            foreach (var l in daylightLights) if (l != null) l.enabled = mode == Mode.Daylight;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = mode == Mode.Makeup ? makeupAmbient : daylightAmbient;
        }
    }
}
