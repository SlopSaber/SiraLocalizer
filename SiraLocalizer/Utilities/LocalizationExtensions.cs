namespace SiraLocalizer.Utilities
{
    internal static class LocalizationModelExtensions
    {
        public static string Get(this LocalizationModel model, string key, LocalizationLanguage language) =>
            Legato.LocalizationSupport.NativeLocalization.Get(model, key, language);

        public static void RemoveOnLocalizeEvent(this LocalizationModel model, ILocalize localize) =>
            Legato.LocalizationSupport.NativeLocalization.Remove(model, localize);
    }
}
