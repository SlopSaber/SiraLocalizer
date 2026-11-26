#if LEGATO_NATIVE_POLYGLOT
using System;
using BeatSaberMarkupLanguage;
using BeatSaberMarkupLanguage.MenuButtons;
using HMUI;
using SiraUtil.Logging;
using UnityEngine;
using Zenject;

namespace SiraLocalizer.UI
{
    internal sealed class LegacyLanguageMenu(MainFlowCoordinator parent, LocalizationManager manager, Settings settings, SiraLog logger)
        : IInitializable, IDisposable
    {
        private MenuButton _button;
        private LegacyLanguageFlow _flow;
        private LegacyLanguageView _view;

        public void Initialize()
        {
            _button = new MenuButton("Languages", "Configure Beat Saber and mod translations", Open);
            MenuButtons.Instance.RegisterButton(_button);
        }

        private void Open()
        {
            if (_flow == null)
            {
                _view = BeatSaberUI.CreateViewController<LegacyLanguageView>();
                _view.Configure(manager, settings, logger);
                _flow = BeatSaberUI.CreateFlowCoordinator<LegacyLanguageFlow>();
                _flow.parentFlow = parent;
                _flow.languageView = _view;
            }

            BeatSaberUI.PresentFlowCoordinator(parent, _flow);
        }

        public void Dispose()
        {
            if (_button != null) MenuButtons.Instance.UnregisterButton(_button);
            if (_view != null) UnityEngine.Object.Destroy(_view.gameObject);
            if (_flow != null) UnityEngine.Object.Destroy(_flow.gameObject);
        }
    }

    internal sealed class LegacyLanguageFlow : FlowCoordinator
    {
        internal FlowCoordinator parentFlow { get; set; }
        internal LegacyLanguageView languageView { get; set; }

        protected override void DidActivate(bool firstActivation, ActivationType activationType)
        {
            if (!firstActivation) return;
            title = "Languages";
            showBackButton = true;
            ProvideInitialViewControllers(languageView);
        }

        protected override void BackButtonWasPressed(ViewController topViewController) =>
            BeatSaberUI.DismissFlowCoordinator(parentFlow, this);
    }
}
#endif
