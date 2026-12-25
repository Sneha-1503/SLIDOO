using System;
using UnityEngine;

namespace Slidoo
{
    public static class GameLanguage
    {
        private const string PreferenceKey = "SLIDOO_LANGUAGE_v1";
        public static event Action Changed;
        public static string Code => LanguageCatalog.Codes[LanguageCatalog.Index(PlayerPrefs.GetString(PreferenceKey, "en"))];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEvents() { Changed = null; }

        public static void Select(string code)
        {
            string selected = LanguageCatalog.Codes[LanguageCatalog.Index(code)];
            if (Code == selected) return;
            PlayerPrefs.SetString(PreferenceKey, selected);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
