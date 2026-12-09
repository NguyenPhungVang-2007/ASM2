using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;

public static class TmpFontSetup
{
    private const string FontAssetPath = "Assets/Fonts/ArialVietnamese SDF.asset";
    private const string SourceFontPath = "Assets/Fonts/arial.ttf";

    [MenuItem("Tools/ASM2/Create Vietnamese TMP Font")]
    public static void CreateVietnameseTmpFont()
    {
        TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (fontAsset == null)
        {
            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            if (sourceFont == null)
            {
                Debug.LogError("ASM2 TMP font setup: không tìm thấy " + SourceFontPath);
                return;
            }

            fontAsset = TMP_FontAsset.CreateFontAsset(sourceFont);
            if (fontAsset == null)
            {
                Debug.LogError("ASM2 TMP font setup: tạo TMP_FontAsset thất bại.");
                return;
            }

            fontAsset.name = "ArialVietnamese SDF";
            AssetDatabase.CreateAsset(fontAsset, FontAssetPath);
        }

        fontAsset.ClearFontAssetData(false);
        fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;

        string charset = BuildVietnameseCharset();
        fontAsset.TryAddCharacters(charset, out string missingChars);
        fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;
        uint[] missing = missingChars != null ? new uint[missingChars.Length] : new uint[0];

        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("ASM2 TMP font setup: baked Static font chars=" + fontAsset.characterTable.Count + " missing=" + (missing == null ? 0 : missing.Length));
    }

    private static string BuildVietnameseCharset()
    {
        StringBuilder sb = new StringBuilder();
        AddRange(sb, 32, 126);        // ASCII printable
        AddRange(sb, 160, 255);       // Latin-1 supplement
        AddRange(sb, 256, 383);       // Latin Extended-A
        AddRange(sb, 384, 591);       // Latin Extended-B
        AddRange(sb, 7680, 7930);     // Latin Extended Additional (tiếng Việt)
        AddRange(sb, 945, 945);       // (dự phòng)
        int[] extra = { 183, 8211, 8212, 8226, 8230, 8363 }; // · – — • … ₫
        foreach (int u in extra) sb.Append((char)u);
        return sb.ToString();
    }

    private static void AddRange(StringBuilder sb, int from, int to)
    {
        for (int i = from; i <= to; i++) sb.Append((char)i);
    }
}
