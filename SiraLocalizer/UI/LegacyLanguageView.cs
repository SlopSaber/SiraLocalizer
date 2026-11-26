#if LEGATO_NATIVE_POLYGLOT
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Components.Settings;
using BeatSaberMarkupLanguage.ViewControllers;
using Legato.LocalizationSupport;
using SiraLocalizer.Providers;
using SiraUtil.Logging;

namespace SiraLocalizer.UI
{
    [ViewDefinition("SiraLocalizer.UI.LegacyLanguageSettings.bsml")]
    internal sealed class LegacyLanguageView : BSMLAutomaticViewController
    {
        private LocalizationManager _manager;
        private Settings _settings;
        private SiraLog _logger;
        private CancellationTokenSource _update;
        private List<ILocalizationDownloader> _availableUpdates;

        [UIComponent("language-dropdown")]
        private readonly DropDownListSetting _dropdown = null;

        [UIValue("languages")]
        private readonly List<object> _languages = [Locale.English];

        [UIValue("language")]
        public object selectedLanguage
        {
            get => NativeLocalization.HasInstance ? (Locale)Localization.Instance.SelectedLanguage : Locale.English;
            set
            {
                if (value is Locale language && NativeLocalization.HasInstance)
                {
                    _manager.SelectLanguage(language);
                    NotifyPropertyChanged(nameof(translationDetails));
                }
            }
        }

        [UIValue("automatic-download")]
        public bool automaticDownload
        {
            get => _settings.automaticallyDownloadLocalizations;
            set
            {
                if (_settings.automaticallyDownloadLocalizations == value) return;
                _settings.automaticallyDownloadLocalizations = value;
                _settings.startupModalDismissed = true;
            }
        }

        [UIValue(nameof(translationDetails))]
        public string translationDetails
        {
            get
            {
                var locale = (Locale)selectedLanguage;
                if (locale == Locale.English) return string.Empty;
                string contributors = NativeLocalization.GetLanguages("LANGUAGE_CONTRIBUTORS").ElementAtOrDefault((int)locale);
                string credits = string.Format(Localization.Get("TRANSLATED_BY"), string.IsNullOrWhiteSpace(contributors) ? "—" : contributors);
                IEnumerable<string> lines = _manager.GetTranslationStatuses(locale).Select(status => $"{status.name} ({status.percentTranslated:0}%)");
                return string.Join("\n", new[] { credits }.Concat(lines));
            }
        }

        [UIValue(nameof(updateLabel))]
        public string updateLabel { get; private set; } = "Check for updates";

        [UIValue(nameof(canUpdate))]
        public bool canUpdate => _update == null;

        internal void Configure(LocalizationManager manager, Settings settings, SiraLog logger) =>
            (_manager, _settings, _logger) = (manager, settings, logger);

        protected override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling)
        {
            base.DidActivate(firstActivation, addedToHierarchy, screenSystemEnabling);
            RefreshLanguages();
        }

        protected override void DidDeactivate(bool removedFromHierarchy, bool screenSystemDisabling)
        {
            _update?.Cancel();
            base.DidDeactivate(removedFromHierarchy, screenSystemDisabling);
        }

        [UIAction("language-name")]
        public string LanguageName(Locale language)
        {
            List<string> names = NativeLocalization.GetLanguages("LANGUAGE_THIS");
            string translated = names.ElementAtOrDefault((int)language);
            return string.IsNullOrWhiteSpace(translated) ? language.ToString().Replace('_', ' ') : translated;
        }

        private void RefreshLanguages()
        {
            if (!NativeLocalization.HasInstance || _dropdown == null) return;
            _languages.Clear();
            _languages.AddRange(NativeLocalization.SupportedLanguages.Select(language => (object)(Locale)language));
            if (_languages.Count == 0) _languages.Add(Locale.English);
            _dropdown.ReceiveValue();
            _dropdown.UpdateChoices();
            NotifyPropertyChanged(nameof(translationDetails));
        }

        [UIAction("update")]
        public async void UpdateTranslations()
        {
            if (_update != null) return;
            using var update = new CancellationTokenSource();
            _update = update;
            bool download = _availableUpdates?.Count > 0;
            SetUpdateLabel(download ? "DOWNLOADING_UPDATES" : "CHECKING_FOR_UPDATES");
            NotifyPropertyChanged(nameof(canUpdate));

            try
            {
                if (download)
                {
                    await _manager.DownloadLocalizationsAsync(_availableUpdates, update.Token, true);
                    _availableUpdates = null;
                    await _manager.ReloadLocalizations(update.Token, true);
                    RefreshLanguages();
                    SetUpdateLabel("UPDATED_SUCCESSFULLY");
                }
                else
                {
                    _availableUpdates = await _manager.CheckForUpdatesAsync(update.Token, true);
                    SetUpdateLabel(_availableUpdates.Count > 0 ? "DOWNLOAD_UPDATES" : "NO_UPDATE_FOUND");
                }
            }
            catch (OperationCanceledException) when (update.IsCancellationRequested)
            {
                SetUpdateLabel(_availableUpdates?.Count > 0 ? "DOWNLOAD_UPDATES" : "CHECK_FOR_UPDATES_BUTTON");
            }
            catch (Exception error)
            {
                _logger.Error(error);
                SetUpdateLabel("UPDATE_FAILED");
            }
            finally
            {
                _update = null;
                NotifyPropertyChanged(nameof(canUpdate));
            }
        }

        private void SetUpdateLabel(string key)
        {
            updateLabel = Localization.Get(key);
            NotifyPropertyChanged(nameof(updateLabel));
        }
    }
}
#endif
