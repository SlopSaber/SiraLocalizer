using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BGLib.Polyglot;
using HMUI;
using JetBrains.Annotations;
using SiraLocalizer.Providers;
using SiraUtil.Logging;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace SiraLocalizer.UI
{
    internal class CheckForUpdatesController : MonoBehaviour
    {
        private sealed class UpdateRequest
        {
            internal readonly int Revision;
            internal readonly Button Button;
            internal readonly LocalizedTextMeshProUGUI Text;
            internal readonly List<ILocalizationDownloader> Downloaders;
            internal readonly CancellationTokenSource Cancellation = new();
            internal readonly CancellationToken Token;
            internal readonly TaskCompletionSource<bool> Drained = new(TaskCreationOptions.RunContinuationsAsynchronously);

            internal UpdateRequest(int revision, Button button, LocalizedTextMeshProUGUI text,
                List<ILocalizationDownloader> downloaders)
            {
                Revision = revision;
                Button = button;
                Text = text;
                Downloaders = downloaders;
                Token = Cancellation.Token;
            }
        }

        private Button _button;
        private LocalizedTextMeshProUGUI _text;
        private List<ILocalizationDownloader> _localizationsToDownload;

        private SiraLog _logger;
        private LocalizationManager _localizationManager;
        private UpdateRequest _operation;
        private Button _listenerButton;
        private int _viewRevision;
        private int _preparedRevision = -1;
        private bool _active;
        private bool _disposed;

        public static CheckForUpdatesController Create(DiContainer container, Transform parent)
        {
            GameObject template = container.Resolve<GameplaySetupViewController>().transform.Find("PlayerOptions/ViewPort/Content/CommonSection/PlayerHeight").gameObject;

            GameObject root = container.InstantiatePrefab(template, parent);
            root.name = "CheckForUpdates";
            root.AddComponent<LayoutElement>().preferredHeight = 7;

            var rootTransform = (RectTransform)root.transform;

            DestroyImmediate(root.GetComponent<PlayerHeightSettingsController>());
            DestroyImmediate(rootTransform.Find("Icon").gameObject);
            DestroyImmediate(rootTransform.Find("ValueText").gameObject);

            var textTransform = (RectTransform)rootTransform.Find("Title");
            textTransform.anchoredPosition = Vector2.zero;

            LocalizedTextMeshProUGUI title = textTransform.GetComponent<LocalizedTextMeshProUGUI>();
            title.Key = "LOCALIZATION_UPDATES";

            (Button button, LocalizedTextMeshProUGUI text) = SetUpButton((RectTransform)rootTransform.Find("MeassureButton"), textTransform.GetComponent<CurvedTextMeshPro>());

            var controller = container.InstantiateComponent<CheckForUpdatesController>(root);
            controller._button = button;
            controller._text = text;
            if (controller.isActiveAndEnabled) controller.EnableView();
            return controller;
        }

        private static (Button, LocalizedTextMeshProUGUI) SetUpButton(RectTransform buttonTransform, TextMeshProUGUI templateText)
        {
            GameObject buttonObject = buttonTransform.gameObject;

            buttonTransform.name = "CheckForUpdatesButton";
            buttonTransform.anchoredPosition = Vector2.zero;

            Destroy(buttonTransform.Find("Icon").gameObject);

            Button button = buttonTransform.GetComponent<Button>();
            button.onClick.RemoveAllListeners();

            var stackLayout = buttonTransform.gameObject.AddComponent<StackLayoutGroup>();
            stackLayout.childAlignment = TextAnchor.MiddleCenter;

            var contentObject = new GameObject("Content", typeof(RectTransform));
            var contentTransform = (RectTransform)contentObject.transform;
            contentTransform.SetParent(buttonTransform, false);

            StackLayoutGroup layoutGroup = contentObject.AddComponent<StackLayoutGroup>();
            layoutGroup.padding = new RectOffset(3, 3, 0, 0);

            var buttonTextObject = new GameObject("Text", typeof(RectTransform));
            buttonTextObject.transform.SetParent(contentTransform, false);
            ((RectTransform)buttonTextObject.transform).anchoredPosition = Vector2.zero;

            CurvedTextMeshPro checkButtonText = buttonTextObject.AddComponent<CurvedTextMeshPro>();
            checkButtonText.font = templateText.font;
            checkButtonText.fontMaterial = templateText.fontMaterial;
            checkButtonText.fontSize = 4;
            checkButtonText.fontStyle = FontStyles.Italic;
            checkButtonText.alignment = TextAlignmentOptions.Midline;

            LocalizedTextMeshProUGUI localizedText = buttonTextObject.AddComponent<LocalizedTextMeshProUGUI>();
            localizedText.localizedComponent = checkButtonText;
            localizedText.Key = "CHECK_FOR_UPDATES_BUTTON";

            ContentSizeFitter textSizeFitter = buttonTextObject.AddComponent<ContentSizeFitter>();
            textSizeFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            textSizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ContentSizeFitter buttonSizeFitter = buttonObject.AddComponent<ContentSizeFitter>();
            buttonSizeFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            buttonSizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            return (button, localizedText);
        }

        private void OnEnable() => EnableView();

        private void EnableView()
        {
            if (_disposed) return;
            if (!_active)
            {
                _active = true;
                ++_viewRevision;
            }
            int revision = _viewRevision;
            if (!OwnsView(revision) || _preparedRevision == revision) return;
            _preparedRevision = revision;
            try
            {
                DetachButton();
                _listenerButton = _button;
                _listenerButton.onClick.AddListener(OnButtonClicked);
                _localizationsToDownload = null;
                var operation = _operation;
                SetStatus(revision, operation == null ? "CHECK_FOR_UPDATES_BUTTON" :
                    operation.Downloaders == null ? "CHECKING_FOR_UPDATES" : "DOWNLOADING_UPDATES", operation == null);
                if (operation != null) WaitForDrain(operation, revision);
            }
            catch (Exception error) { ReportFailure(error); }
        }

        private async void WaitForDrain(UpdateRequest operation, int revision)
        {
            try
            {
                await operation.Drained.Task;
                if (OwnsView(revision) && _operation == null)
                    SetStatus(revision, "CHECK_FOR_UPDATES_BUTTON", true);
            }
            catch (Exception error) { ReportFailure(error); }
        }

        [Inject]
        [UsedImplicitly]
        private void Construct(SiraLog logger, LocalizationManager localizationManager)
        {
            _logger = logger;
            _localizationManager = localizationManager;
        }

        private void OnDisable()
        {
            RetireView();
        }

        private void OnDestroy()
        {
            _disposed = true;
            RetireView();
        }

        private void RetireView()
        {
            _active = false;
            ++_viewRevision;
            DetachButton();
            try { _operation?.Cancellation.Cancel(); }
            catch (Exception error) { ReportFailure(error); }
        }

        private void DetachButton()
        {
            var button = _listenerButton;
            _listenerButton = null;
            if (!ReferenceEquals(button, null)) button.onClick.RemoveListener(OnButtonClicked);
        }

        private bool OwnsView(int revision) => !_disposed && _active && revision == _viewRevision &&
            this != null && isActiveAndEnabled && _button != null && _text != null;

        private bool CanPublish(UpdateRequest request) => OwnsView(request.Revision) &&
            ReferenceEquals(_operation, request) && !request.Token.IsCancellationRequested &&
            ReferenceEquals(_button, request.Button) && ReferenceEquals(_text, request.Text);

        private void OnButtonClicked()
        {
            if (!OwnsView(_viewRevision) || _operation != null) return;
            var downloaders = _localizationsToDownload == null ? null : new List<ILocalizationDownloader>(_localizationsToDownload);
            var operation = new UpdateRequest(_viewRevision, _button, _text, downloaders);
            _operation = operation;
            RunRequest(operation);
        }

        private async void RunRequest(UpdateRequest request)
        {
            try
            {
                if (!CanPublish(request)) return;
                bool download = request.Downloaders != null;
                _logger.Info(download ? "Downloading updates" : "Checking for updates");
                SetStatus(request.Revision, download ? "DOWNLOADING_UPDATES" : "CHECKING_FOR_UPDATES", false);
                request.Token.ThrowIfCancellationRequested();
                if (!CanPublish(request)) return;

                if (download)
                {
                    // These shared mutations must finish once admitted, even if the view closes.
                    await _localizationManager.DownloadLocalizationsAsync(request.Downloaders, CancellationToken.None, true);
                    await _localizationManager.ReloadLocalizations(CancellationToken.None, true);
                    if (CanPublish(request)) SetStatus(request.Revision, "UPDATED_SUCCESSFULLY", false);
                }
                else
                {
                    var updates = await _localizationManager.CheckForUpdatesAsync(request.Token, true);
                    if (!CanPublish(request)) return;
                    _localizationsToDownload = updates;
                    SetStatus(request.Revision, updates.Count > 0 ? "DOWNLOAD_UPDATES" : "NO_UPDATE_FOUND", updates.Count > 0);
                }
            }
            catch (OperationCanceledException) when (request.Token.IsCancellationRequested) { }
            catch (Exception error)
            {
                ReportFailure(error);
                if (CanPublish(request))
                {
                    if (request.Downloaders == null) _localizationsToDownload = null;
                    try { SetStatus(request.Revision, "FAILED_TO_UPDATE", true); }
                    catch (Exception statusError) { ReportFailure(statusError); }
                }
            }
            finally
            {
                request.Cancellation.Dispose();
                if (ReferenceEquals(_operation, request)) _operation = null;
                request.Drained.TrySetResult(true);
            }
        }

        private void SetStatus(int revision, string key, bool interactable)
        {
            if (!OwnsView(revision)) return;
            _button.interactable = interactable;
            if (!OwnsView(revision)) return;
            _text.Key = key;
            if (OwnsView(revision)) ForceRebuildTextLayout();
        }

        private void ReportFailure(Exception error)
        {
            try { _logger?.Error(error); }
            catch { }
        }

        private void ForceRebuildTextLayout()
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_text.transform);
        }
    }
}
