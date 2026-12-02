namespace Makeup
{
    /// <summary>判定する顔の部位</summary>
    public enum FaceRegion
    {
        Eyes,    // 目
        Brows,   // 眉
        Nose,    // 鼻
        Mouth,   // 口
        Contour, // 輪郭
        Skin,    // 肌
        Hair,    // 髪
    }

    public static class FaceRegionNames
    {
        public static string ToJapanese(FaceRegion r)
        {
            switch (r)
            {
                case FaceRegion.Eyes: return "目";
                case FaceRegion.Brows: return "眉";
                case FaceRegion.Nose: return "鼻";
                case FaceRegion.Mouth: return "口";
                case FaceRegion.Contour: return "輪郭";
                case FaceRegion.Skin: return "肌";
                default: return "髪";
            }
        }
    }
}
