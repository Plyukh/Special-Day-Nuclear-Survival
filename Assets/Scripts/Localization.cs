using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

public static class Localization
{
    [Serializable]
    class Table
    {
        public Entry[] entries;
    }

    [Serializable]
    class Entry
    {
        public string k;
        public string v;
    }

    static readonly Dictionary<string, string> extra = new Dictionary<string, string>();
    static readonly Dictionary<string, string> russianGaps = new Dictionary<string, string>();
    static readonly Dictionary<string, string> englishGaps = new Dictionary<string, string>();
    static readonly Dictionary<string, string> indonesianGaps = new Dictionary<string, string>();
    static readonly Dictionary<string, Dictionary<string, string>> keyCache = new Dictionary<string, Dictionary<string, string>>();
    static bool gapsLoaded;

    public static string Key(string russian, string english)
    {
        string en = (english ?? "").Trim();
        string ru = (russian ?? "").Trim();

        Dictionary<string, string> byRussian;
        if (!keyCache.TryGetValue(en, out byRussian))
        {
            byRussian = new Dictionary<string, string>();
            keyCache[en] = byRussian;
        }

        string hash;
        if (byRussian.TryGetValue(ru, out hash))
            return hash;

        string raw = en + "\u001f" + ru;
        using (SHA1 sha = SHA1.Create())
        {
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
            var builder = new StringBuilder(16);
            for (int i = 0; i < 8; i++)
                builder.Append(bytes[i].ToString("x2"));
            hash = builder.ToString();
        }

        byRussian[ru] = hash;
        return hash;
    }

    public static void Activate(Language language)
    {
        EnsureGaps();
        extra.Clear();
        if (language == Language.Russian || language == Language.English || language == Language.Indonesian)
            return;

        TextAsset asset = Resources.Load<TextAsset>("Localization/" + language);
        if (asset == null)
            return;

        Table table = JsonUtility.FromJson<Table>(asset.text);
        if (table == null || table.entries == null)
            return;

        for (int i = 0; i < table.entries.Length; i++)
        {
            Entry entry = table.entries[i];
            if (entry == null || string.IsNullOrEmpty(entry.k) || string.IsNullOrEmpty(entry.v))
                continue;
            extra[entry.k] = entry.v;
        }
    }

    public static string T(Language language, string russian, string english, string indonesian)
    {
        EnsureGaps();
        string key = Key(russian, english);

        if (language == Language.Russian)
            return First(russian, Lookup(russianGaps, key), english, indonesian);
        if (language == Language.English)
            return First(english, Lookup(englishGaps, key), russian, indonesian);
        if (language == Language.Indonesian)
            return First(indonesian, Lookup(indonesianGaps, key), english, russian);

        string translated = Lookup(extra, key);
        if (!string.IsNullOrEmpty(translated))
            return translated;
        return First(english, russian, indonesian);
    }

    public static string Format(Language language, string russian, string english, string indonesian, params object[] args)
    {
        string pattern = T(language, russian, english, indonesian);
        if (string.IsNullOrEmpty(pattern) || args == null || args.Length == 0)
            return pattern;
        try
        {
            return string.Format(pattern, args);
        }
        catch (FormatException)
        {
            return pattern;
        }
    }

    public static string NativeName(Language language)
    {
        switch (language)
        {
            case Language.Russian: return "Русский";
            case Language.English: return "English";
            case Language.Indonesian: return "Indonesia";
            case Language.French: return "Français";
            case Language.German: return "Deutsch";
            case Language.SpanishSpain: return "Español";
            case Language.Japanese: return "日本語";
            case Language.Korean: return "한국어";
            case Language.Polish: return "Polski";
            case Language.PortugueseBrazil: return "Português (Brasil)";
            case Language.PortuguesePortugal: return "Português";
            case Language.ChineseSimplified: return "简体中文";
            case Language.SpanishLatinAmerica: return "Español (Latinoamérica)";
            case Language.ChineseTraditional: return "繁體中文";
            case Language.Turkish: return "Türkçe";
            case Language.Ukrainian: return "Українська";
            case Language.Vietnamese: return "Tiếng Việt";
            default: return language.ToString();
        }
    }

    public static Language FromSystem(SystemLanguage system)
    {
        switch (system)
        {
            case SystemLanguage.Russian:
            case SystemLanguage.Belarusian:
                return Language.Russian;
            case SystemLanguage.Ukrainian:
                return Language.Ukrainian;
            case SystemLanguage.Indonesian:
                return Language.Indonesian;
            case SystemLanguage.French:
                return Language.French;
            case SystemLanguage.German:
                return Language.German;
            case SystemLanguage.Spanish:
                return Language.SpanishSpain;
            case SystemLanguage.Japanese:
                return Language.Japanese;
            case SystemLanguage.Korean:
                return Language.Korean;
            case SystemLanguage.Polish:
                return Language.Polish;
            case SystemLanguage.Portuguese:
                return Language.PortugueseBrazil;
            case SystemLanguage.Chinese:
            case SystemLanguage.ChineseSimplified:
                return Language.ChineseSimplified;
            case SystemLanguage.ChineseTraditional:
                return Language.ChineseTraditional;
            case SystemLanguage.Turkish:
                return Language.Turkish;
            case SystemLanguage.Vietnamese:
                return Language.Vietnamese;
            default:
                return Language.English;
        }
    }

    public static int ClampIndex(int index)
    {
        int count = Enum.GetValues(typeof(Language)).Length;
        if (index < 0 || index >= count)
            return (int)Language.English;
        return index;
    }

    static void EnsureGaps()
    {
        if (gapsLoaded)
            return;
        gapsLoaded = true;
        LoadGaps(Language.Russian, russianGaps);
        LoadGaps(Language.English, englishGaps);
        LoadGaps(Language.Indonesian, indonesianGaps);
    }

    static void LoadGaps(Language language, Dictionary<string, string> target)
    {
        TextAsset asset = Resources.Load<TextAsset>("Localization/" + language);
        if (asset == null)
            return;
        Table table = JsonUtility.FromJson<Table>(asset.text);
        if (table == null || table.entries == null)
            return;
        for (int i = 0; i < table.entries.Length; i++)
        {
            Entry entry = table.entries[i];
            if (entry == null || string.IsNullOrEmpty(entry.k) || string.IsNullOrEmpty(entry.v))
                continue;
            target[entry.k] = entry.v;
        }
    }

    static string Lookup(Dictionary<string, string> table, string key)
    {
        string value;
        if (table != null && table.TryGetValue(key, out value))
            return value;
        return null;
    }

    static string First(params string[] values)
    {
        for (int i = 0; i < values.Length; i++)
        {
            if (!string.IsNullOrEmpty(values[i]))
                return values[i];
        }
        return "";
    }
}
