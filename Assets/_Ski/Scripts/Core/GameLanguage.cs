using System;
using UnityEngine;

namespace AlpineSki
{
    public enum AppLanguage { TR, EN, DE, ES }

    /// <summary>
    /// Oyun içi çoklu dil desteği ve PlayerPrefs kaydı.
    /// </summary>
    public static class GameLanguage
    {
        const string PrefKey = "ski_language";
        const string SelectedKey = "ski_language_selected";

        public static event Action Changed;

        static bool loaded;
        static AppLanguage current = AppLanguage.TR;

        public static AppLanguage Current
        {
            get { EnsureLoaded(); return current; }
        }

        public static bool HasSelected
        {
            get { EnsureLoaded(); return PlayerPrefs.GetInt(SelectedKey, 0) == 1; }
        }

        static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            if (PlayerPrefs.HasKey(PrefKey))
            {
                int raw = PlayerPrefs.GetInt(PrefKey, 0);
                current = (AppLanguage)Mathf.Clamp(raw, 0, 3);
            }
            else
            {
                current = Application.systemLanguage switch
                {
                    SystemLanguage.Turkish => AppLanguage.TR,
                    SystemLanguage.German => AppLanguage.DE,
                    SystemLanguage.Spanish => AppLanguage.ES,
                    _ => AppLanguage.EN
                };
            }
        }

        public static void Set(AppLanguage lang)
        {
            loaded = true;
            current = lang;
            PlayerPrefs.SetInt(PrefKey, (int)lang);
            PlayerPrefs.SetInt(SelectedKey, 1);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static string Code => Current switch
        {
            AppLanguage.TR => "TR",
            AppLanguage.EN => "EN",
            AppLanguage.DE => "DE",
            AppLanguage.ES => "ES",
            _ => "EN"
        };

        public static string T(string key) => (Current, key) switch
        {
            // Türkçe
            (AppLanguage.TR, "start") => "BAŞLA",
            (AppLanguage.TR, "quit") => "ÇIKIŞ",
            (AppLanguage.TR, "resume") => "DEVAM",
            (AppLanguage.TR, "restart") => "YENİDEN BAŞLA",
            (AppLanguage.TR, "retry") => "TEKRAR",
            (AppLanguage.TR, "next_level") => "SONRAKİ BÖLÜM",
            (AppLanguage.TR, "main_menu") => "ANA MENÜ",
            (AppLanguage.TR, "lang_btn") => "DİL: TR",
            (AppLanguage.TR, "music_on") => "MÜZİK: AÇIK",
            (AppLanguage.TR, "music_off") => "MÜZİK: KAPALI",
            (AppLanguage.TR, "speed_unit") => "km/s",
            (AppLanguage.TR, "slope") => "Eğim",
            (AppLanguage.TR, "distance") => "Mesafe",
            (AppLanguage.TR, "out_of_lives") => "CANIN BİTTİ",
            (AppLanguage.TR, "time_up") => "SÜRE DOLDU",
            (AppLanguage.TR, "score") => "Puan",
            (AppLanguage.TR, "best") => "En iyi",

            // English
            (AppLanguage.EN, "start") => "START",
            (AppLanguage.EN, "quit") => "QUIT",
            (AppLanguage.EN, "resume") => "RESUME",
            (AppLanguage.EN, "restart") => "RESTART",
            (AppLanguage.EN, "retry") => "RETRY",
            (AppLanguage.EN, "next_level") => "NEXT LEVEL",
            (AppLanguage.EN, "main_menu") => "MAIN MENU",
            (AppLanguage.EN, "lang_btn") => "LANG: EN",
            (AppLanguage.EN, "music_on") => "MUSIC: ON",
            (AppLanguage.EN, "music_off") => "MUSIC: OFF",
            (AppLanguage.EN, "speed_unit") => "km/h",
            (AppLanguage.EN, "slope") => "Slope",
            (AppLanguage.EN, "distance") => "Distance",
            (AppLanguage.EN, "out_of_lives") => "OUT OF LIVES",
            (AppLanguage.EN, "time_up") => "TIME'S UP",
            (AppLanguage.EN, "score") => "Score",
            (AppLanguage.EN, "best") => "Best",

            // Deutsch
            (AppLanguage.DE, "start") => "STARTEN",
            (AppLanguage.DE, "quit") => "BEENDEN",
            (AppLanguage.DE, "resume") => "WEITER",
            (AppLanguage.DE, "restart") => "NEUSTART",
            (AppLanguage.DE, "retry") => "NOCHMAL",
            (AppLanguage.DE, "next_level") => "NÄCHSTES LEVEL",
            (AppLanguage.DE, "main_menu") => "HAUPTMENÜ",
            (AppLanguage.DE, "lang_btn") => "SPRACHE: DE",
            (AppLanguage.DE, "music_on") => "MUSIK: AN",
            (AppLanguage.DE, "music_off") => "MUSIK: AUS",
            (AppLanguage.DE, "speed_unit") => "km/h",
            (AppLanguage.DE, "slope") => "Gefälle",
            (AppLanguage.DE, "distance") => "Distanz",
            (AppLanguage.DE, "out_of_lives") => "KEINE LEBEN",
            (AppLanguage.DE, "time_up") => "ZEIT ABGELAUFEN",
            (AppLanguage.DE, "score") => "Punkte",
            (AppLanguage.DE, "best") => "Bestzeit",

            // Español
            (AppLanguage.ES, "start") => "JUGAR",
            (AppLanguage.ES, "quit") => "SALIR",
            (AppLanguage.ES, "resume") => "CONTINUAR",
            (AppLanguage.ES, "restart") => "REINICIAR",
            (AppLanguage.ES, "retry") => "REINTENTAR",
            (AppLanguage.ES, "next_level") => "SIGUIENTE NIVEL",
            (AppLanguage.ES, "main_menu") => "MENÚ PRINCIPAL",
            (AppLanguage.ES, "lang_btn") => "IDIOMA: ES",
            (AppLanguage.ES, "music_on") => "MÚSICA: SÍ",
            (AppLanguage.ES, "music_off") => "MÚSICA: NO",
            (AppLanguage.ES, "speed_unit") => "km/h",
            (AppLanguage.ES, "slope") => "Pendiente",
            (AppLanguage.ES, "distance") => "Distancia",
            (AppLanguage.ES, "out_of_lives") => "SIN VIDAS",
            (AppLanguage.ES, "time_up") => "TIEMPO AGOTADO",
            (AppLanguage.ES, "score") => "Puntos",
            (AppLanguage.ES, "best") => "Mejor",

            _ => key
        };
    }
}
