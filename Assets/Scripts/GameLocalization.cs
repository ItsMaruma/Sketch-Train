using System;
using UnityEngine;
using UnityEngine.UI;
using YG;
using YG.LanguageLegacy;

/// <summary>
/// Centralizes PluginYG2 localization (YG2.lang / LanguageYG) for runtime UI and formatted strings.
/// </summary>
public static class GameLocalization
{
    static readonly (string en, string ru, string tr)[] LevelTitles =
    {
        ("First Gap", "Первый пролёт", "İlk Boşluk"),
        ("Low Track", "Нижний путь", "Alçak Hat"),
        ("Coal Run", "Доставка угля", "Kömür Taşıma"),
        ("Mountain Pass", "Горный перевал", "Dağ Geçidi"),
        ("False Bridge", "Ложный мост", "Sahte Köprü"),
        ("Roller Coaster", "Американские горки", "Hız Treni"),
        ("Twin Cliffs", "Две скалы", "İkiz Kayalıklar"),
        ("Abyss Split", "Развилка над бездной", "Uçurum Ayrımı"),
        ("Broken Viaduct", "Сломанный виадук", "Yıkık Viyadük"),
        ("Switchback", "Серпантин", "Zikzak Hat"),
        ("Labyrinth", "Лабиринт", "Labirent"),
        ("Grand Gauntlet", "Финальное испытание", "Büyük Sınav"),
    };

    public static string Pick(string en, string ru, string tr)
    {
        switch (YG2.lang)
        {
            case "ru": return ru;
            case "tr": return tr;
            default: return en;
        }
    }

    public static string GetLevelTitle(int level)
    {
        if (level >= 1 && level <= LevelTitles.Length)
        {
            var t = LevelTitles[level - 1];
            return Pick(t.en, t.ru, t.tr);
        }
        return FormatLevelShort(level);
    }

    public static string FormatLevelShort(int level) => string.Format(Pick("LVL {0}", "УР. {0}", "SEV. {0}"), level);
    public static string FormatContinue(int level) => string.Format(Pick("CONTINUE (LVL {0})", "ПРОДОЛЖИТЬ (УР. {0})", "DEVAM ET (SEV. {0})"), level);
    public static string FormatCoalBest(int coal) => string.Format(Pick("Coal: {0}", "Уголь: {0}", "Kömür: {0}"), coal);
    public static string FormatLevelComplete(int level) => string.Format(Pick("LEVEL {0} COMPLETE!", "УРОВЕНЬ {0} ПРОЙДЕН!", "SEVİYE {0} TAMAMLANDI!"), level);
    public static string FormatCoalCollected(int coal) => string.Format(Pick("Coal Collected: {0}", "Угля доставлено: {0}", "Toplanan Kömür: {0}"), coal);
    public static string SoundLabel(bool muted) => muted ? Pick("MUTED", "БЕЗ ЗВУКА", "SESSİZ") : Pick("SOUND", "ЗВУК", "SES");

    /// <summary>
    /// Attaches PluginYG2's LanguageYG component to a runtime-created Text so it tracks YG2.onSwitchLang.
    /// </summary>
    public static LanguageYG AttachLanguageYG(Text txt, string en, string ru, string tr)
    {
        if (txt == null) return null;

        GameObject go = txt.gameObject;
        bool wasActive = go.activeSelf;
        // Deactivate briefly so LanguageYG.Awake sees textLComponent and captures baseFontSize
        if (wasActive) go.SetActive(false);

        var lyg = go.AddComponent<LanguageYG>();
        lyg.textLComponent = txt;
        lyg.en = en;
        lyg.ru = ru;
        lyg.tr = tr;

        if (wasActive) go.SetActive(true);
        return lyg;
    }

    /// <summary>
    /// Binds a formatted text updater to YG2.onSwitchLang and cleans up when the target is destroyed.
    /// </summary>
    public static void BindDynamic(MonoBehaviour owner, Action refresh)
    {
        if (owner == null || refresh == null) return;
        refresh();
        var binder = owner.gameObject.GetComponent<DynamicLangBinder>();
        if (binder == null) binder = owner.gameObject.AddComponent<DynamicLangBinder>();
        binder.Add(refresh);
    }

    public static void EnableBestFit(Text txt, int minSize = 10)
    {
        if (txt == null) return;
        txt.resizeTextForBestFit = true;
        txt.resizeTextMinSize = minSize;
        txt.resizeTextMaxSize = txt.fontSize;
    }

    sealed class DynamicLangBinder : MonoBehaviour
    {
        Action onRefresh;

        public void Add(Action refresh) => onRefresh += refresh;
        void OnEnable() => YG2.onSwitchLang += HandleSwitch;
        void OnDisable() => YG2.onSwitchLang -= HandleSwitch;
        void HandleSwitch(string _) => onRefresh?.Invoke();
    }
}
