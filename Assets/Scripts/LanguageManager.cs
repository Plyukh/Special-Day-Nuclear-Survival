using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum Language
{
    Russian = 0,
    English = 1,
    Indonesian = 2,
    French = 3,
    German = 4,
    SpanishSpain = 5,
    Japanese = 6,
    Korean = 7,
    Polish = 8,
    PortugueseBrazil = 9,
    PortuguesePortugal = 10,
    ChineseSimplified = 11,
    SpanishLatinAmerica = 12,
    ChineseTraditional = 13,
    Turkish = 14,
    Ukrainian = 15,
    Vietnamese = 16
}

public class LanguageManager : MonoBehaviour
{
    public Language currentLanguage;

    [SerializeField] List<LanguageComponent> languageComponents;

    public void SetLanguage(Language language)
    {
        currentLanguage = language;
        Localization.Activate(currentLanguage);
        Apply();
    }
    public void SetLanguage(int languageIndex)
    {
        currentLanguage = (Language)Localization.ClampIndex(languageIndex);
        Localization.Activate(currentLanguage);
        Apply();
    }

    void Apply()
    {
        OrderFontFallbacks();
        foreach (var item in languageComponents)
        {
            if (item != null)
                item.SetLanguageText(currentLanguage);
        }
    }

    void OrderFontFallbacks()
    {
        TMP_FontAsset font = BaseFont();
        if (font == null || font.fallbackFontAssetTable == null || font.fallbackFontAssetTable.Count < 2)
            return;

        string[] order = FallbackOrder(currentLanguage);
        List<TMP_FontAsset> table = font.fallbackFontAssetTable;
        for (int i = 0; i < table.Count - 1; i++)
        {
            int best = i;
            for (int j = i + 1; j < table.Count; j++)
            {
                if (FallbackRank(table[j], order) < FallbackRank(table[best], order))
                    best = j;
            }

            if (best != i)
            {
                TMP_FontAsset swap = table[i];
                table[i] = table[best];
                table[best] = swap;
            }
        }
    }

    TMP_FontAsset BaseFont()
    {
        if (languageComponents == null)
            return null;

        for (int i = 0; i < languageComponents.Count; i++)
        {
            LanguageComponent item = languageComponents[i];
            if (item == null)
                continue;

            TMP_Text text = item.GetComponent<TMP_Text>();
            if (text != null && text.font != null)
                return text.font;
        }

        return null;
    }

    static string[] FallbackOrder(Language language)
    {
        switch (language)
        {
            case Language.Korean:
                return new[] { "SansKR", "SansCN", "SansJP", "SansTW" };
            case Language.ChineseSimplified:
                return new[] { "SansCN", "SansTW", "SansJP", "SansKR" };
            case Language.ChineseTraditional:
                return new[] { "SansTW", "SansCN", "SansJP", "SansKR" };
            default:
                return new[] { "SansJP", "SansKR", "SansCN", "SansTW" };
        }
    }

    static int FallbackRank(TMP_FontAsset asset, string[] order)
    {
        if (asset == null)
            return 100;

        string name = asset.name;
        for (int i = 0; i < order.Length; i++)
        {
            if (name.IndexOf(order[i], System.StringComparison.Ordinal) >= 0)
                return i;
        }

        return 50;
    }
}
