using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ServerAliases;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInProcess("valheim.exe")]
public sealed class ServerAliasesPlugin : BaseUnityPlugin
{
    public const string PluginName = "ServerAliases";
    public const string PluginGuid = "hoose.valheim.serveraliases";
    public const string PluginVersion = "1.0.0";

    private const float EditAliasButtonGap = 8f;
    private const float EditAliasButtonDownOffset = 4f;
    private const float EditAliasButtonFontSizeIncrease = 2f;
    private const float EditAliasButtonHeightScale = 0.8f;
    private const float MinimumEditAliasButtonWidth = 140f;
    private static ServerAliasesPlugin _instance;

    private FieldInfo _serverListsField;
    private FieldInfo _currentServerListField;
    private Harmony _harmony;
    private ConfigEntry<string> _serverMappings;
    private ConfigEntry<KeyCode> _editorKey;
    private Button _editAliasButton;
    private ServerListGui _buttonServerListGui;
    private GUIFramework.GuiInputField _aliasDialogInput;
    private TMP_Text _aliasDialogHeading;
    private TMP_Text _aliasDialogPlaceholder;
    private TMP_Text _aliasDialogSaveLabel;
    private readonly Dictionary<TMP_Text, string> _previousAliasDialogLabels = new Dictionary<TMP_Text, string>();
    private Button.ButtonClickedEvent _previousConfirmClick;
    private Button.ButtonClickedEvent _previousCancelClick;
    private string _previousAliasDialogInput;
    private string _previousAliasDialogPlaceholder;
    private string _previousAliasDialogSaveLabel;
    private string _aliasDialogMessage;
    private string _editingHost;
    private string _selectedHost;
    private int _previousAliasInputCharacterLimit;
    private ushort _editingPort;
    private ushort _selectedPort;
    private bool _previousConfirmInteractable;
    private bool _serverListVisible;
    private bool _hasSelectedServer;
    private bool _editorOpen;
    private bool _invalidServerListReported;

    internal static ManualLogSource Log { get; private set; }

    internal static Dictionary<string, string> Aliases { get; private set; }

    internal static bool IsEditorOpen => _instance != null && _instance._editorOpen;

    internal static bool ShouldSuppressMenuUpdate => IsEditorOpen;

    private void Awake()
    {
        _instance = this;
        Log = Logger;
        _serverMappings = Config.Bind(
            "Aliases",
            "Server mappings",
            string.Empty,
            "Semicolon-separated host:port=alias entries. Example: 127.0.0.1:2456=Home Server;example.com:2456=Friends. Bracket IPv6 hosts; do not use semicolons in aliases.");
        _editorKey = Config.Bind(
            "Editor",
            "Open editor key",
            KeyCode.F2,
            "Select a dedicated server in Join Game and press this key to edit its local alias.");
        Aliases = ServerAliasMap.Parse(_serverMappings.Value, Logger.LogWarning);

        if (!ServerAliasDisplayPatch.TryInitialize(out string error))
        {
            Logger.LogError(error);

            return;
        }

        _serverListsField = typeof(ServerListGui).GetField("m_serverLists", BindingFlags.Instance | BindingFlags.NonPublic);
        _currentServerListField = typeof(ServerListGui).GetField("m_currentServerList", BindingFlags.Instance | BindingFlags.NonPublic);

        if (_serverListsField == null || !typeof(IList).IsAssignableFrom(_serverListsField.FieldType)
            || _currentServerListField == null || _currentServerListField.FieldType != typeof(int))
        {
            Logger.LogError("Could not find the expected server list tab fields; aliases and the in-game editor are disabled.");

            return;
        }

        _harmony = new Harmony(PluginGuid);
        _harmony.PatchAll(typeof(ServerAliasesPlugin).Assembly);

        if (!ArePatchesRegistered())
        {
            _harmony.UnpatchSelf();
            Logger.LogError("One or more server alias patches were not registered; aliases and the in-game editor are disabled.");

            return;
        }

        Logger.LogInfo($"{PluginName} {PluginVersion} loaded; server list and in-game alias editor patches verified.");
    }

    private void Update()
    {
        if (!_serverListVisible)
        {
            return;
        }

        if (_editorOpen)
        {
            if (ZInput.GetKeyDown(KeyCode.Escape, false))
            {
                CloseEditor();
            }

            return;
        }

        if (_hasSelectedServer
            && _editorKey.Value != KeyCode.None
            && ZInput.GetKeyDown(_editorKey.Value, false))
        {
            OpenEditor();
        }
    }

    private void LateUpdate()
    {
        if (_editorOpen)
        {
            UpdateAliasDialogLabels();
        }
    }

    internal static void SetServerListVisible(ServerListGui serverList, bool visible)
    {
        if (_instance == null)
        {
            return;
        }

        if (visible)
        {
            _instance.EnsureNativeEditAliasButton(serverList);
        }

        _instance._serverListVisible = visible;
        _instance._hasSelectedServer = false;

        if (visible)
        {
            FejdStartup startup = FejdStartup.instance;

            if (startup == null)
            {
                _instance.Logger.LogError("Could not restore the selected server because the main menu is unavailable.");
            }
            else if (startup.HasServerToJoin())
            {
                SetSelectedServer(startup.GetServerToJoin());
            }
        }
        else
        {
            _instance.CloseEditor();
        }

        _instance.UpdateNativeEditAliasButtonState();
    }

    internal static void SetSelectedServer(ServerJoinData selected)
    {
        if (_instance == null || !_instance._serverListVisible)
        {
            return;
        }

        _instance._hasSelectedServer = false;

        if (selected.m_type != ServerJoinDataType.Dedicated)
        {
            _instance.UpdateNativeEditAliasButtonState();

            return;
        }

        ServerJoinDataDedicated dedicated = selected.Dedicated;
        _instance._hasSelectedServer = ServerAliasMap.TryCreateKey(dedicated.m_host, dedicated.m_port, out _);
        _instance._selectedHost = dedicated.m_host;
        _instance._selectedPort = dedicated.m_port;
        _instance.UpdateNativeEditAliasButtonState();
    }

    internal static void UpdateServerListTab(ServerListGui serverList)
    {
        if (_instance != null && ReferenceEquals(_instance._buttonServerListGui, serverList))
        {
            _instance.UpdateNativeEditAliasButtonState();
        }
    }

    internal static bool IsAliasDialogButton(Button button)
    {
        if (_instance == null || _instance._buttonServerListGui == null || button == null)
        {
            return false;
        }

        ServerListGui serverList = _instance._buttonServerListGui;

        if (button == serverList.m_addServerConfirmButton || button == serverList.m_addServerCancelButton)
        {
            return true;
        }

        GameObject dialogPanel = serverList.m_addServerPanel;

        if (dialogPanel == null)
        {
            return false;
        }

        Transform dialogTransform = dialogPanel.transform;

        return button.transform == dialogTransform || button.transform.IsChildOf(dialogTransform);
    }

    internal static bool ShouldRunAddServer(ServerListGui serverList)
    {
        if (_instance == null
            || !_instance._editorOpen
            || !ReferenceEquals(_instance._buttonServerListGui, serverList))
        {
            return true;
        }

        if (_instance._aliasDialogInput == null)
        {
            _instance.Logger.LogError("The native alias dialog input field is unavailable.");

            return false;
        }

        if (_instance.SaveAlias(_instance._editingHost, _instance._editingPort, _instance._aliasDialogInput.text))
        {
            _instance.CloseEditor();
        }

        return false;
    }

    internal static void HandleAddServerPanelClosed(ServerListGui serverList)
    {
        if (_instance != null
            && _instance._editorOpen
            && ReferenceEquals(_instance._buttonServerListGui, serverList))
        {
            _instance.CloseEditor();
        }
    }

    private bool ArePatchesRegistered()
    {
        return IsPatchRegistered(
                AccessTools.Method(typeof(ServerListElement), nameof(ServerListElement.UpdateDisplayData)),
                typeof(ServerAliasDisplayPatch),
                false)
            && IsPatchRegistered(AccessTools.Method(typeof(ServerListGui), "OnEnable"), typeof(ServerListEnablePatch), false)
            && IsPatchRegistered(AccessTools.Method(typeof(ServerListGui), "OnDisable"), typeof(ServerListDisablePatch), false)
            && IsPatchRegistered(AccessTools.Method(typeof(ServerListGui), "OnTab"), typeof(ServerListTabPatch), false)
            && IsPatchRegistered(AccessTools.Method(typeof(ServerListGui), "OnSelectedServer"), typeof(ServerListSelectionPatch), true)
            && IsPatchRegistered(AccessTools.Method(typeof(FejdStartup), nameof(FejdStartup.SetServerToJoin)), typeof(FejdStartupServerSelectionPatch), false)
            && IsPatchRegistered(AccessTools.Method(typeof(ServerListGui), "Update"), typeof(ServerListEditorInputPatch), true)
            && IsPatchRegistered(AccessTools.Method(typeof(Menu), "Update"), typeof(MenuAliasEditorInputPatch), true)
            && IsPatchRegistered(AccessTools.Method(typeof(ServerListGui), "OnAddServer"), typeof(ServerListAliasDialogSubmitPatch), true)
            && IsPatchRegistered(AccessTools.Method(typeof(ServerListGui), "OnAddServerClose"), typeof(ServerListAliasDialogClosePatch), false)
            && IsPatchRegistered(AccessTools.Method(typeof(UnityEngine.UI.Button), "Press"), typeof(AliasEditorButtonPressPatch), true);
    }

    private static bool IsPatchRegistered(MethodBase target, Type patchType, bool prefix)
    {
        if (target == null)
        {
            return false;
        }

        var patchInfo = Harmony.GetPatchInfo(target);
        var patches = prefix ? patchInfo?.Prefixes : patchInfo?.Postfixes;

        return patches?.Any(patch => patch.owner == PluginGuid && patch.PatchMethod.DeclaringType == patchType) == true;
    }

    private void OpenEditor()
    {
        if (!CanEditSelectedServer()
            || !ServerAliasMap.TryCreateKey(_selectedHost, _selectedPort, out string key))
        {
            return;
        }

        ServerListGui serverList = _buttonServerListGui;

        if (serverList == null
            || serverList.m_addServerPanel == null
            || serverList.m_addServerConfirmButton == null
            || serverList.m_addServerCancelButton == null
            || serverList.m_addServerTextInput == null)
        {
            Logger.LogError("Could not open the native alias editor because the Join Game input panel is unavailable.");

            return;
        }

        if (serverList.m_addServerPanel.activeSelf)
        {
            Logger.LogWarning("Could not open the alias editor while Valheim's Add Server panel is already open.");

            return;
        }

        _aliasDialogInput = serverList.m_addServerTextInput;
        _previousAliasDialogInput = _aliasDialogInput.text;
        _previousAliasInputCharacterLimit = _aliasDialogInput.characterLimit;
        _previousConfirmInteractable = serverList.m_addServerConfirmButton.interactable;
        _previousConfirmClick = serverList.m_addServerConfirmButton.onClick;
        _previousCancelClick = serverList.m_addServerCancelButton.onClick;
        _aliasDialogHeading = FindAliasDialogHeading(
            serverList.m_addServerPanel,
            _aliasDialogInput,
            serverList.m_addServerConfirmButton,
            serverList.m_addServerCancelButton);
        _aliasDialogPlaceholder = _aliasDialogInput.placeholder as TMP_Text;
        _aliasDialogSaveLabel = serverList.m_addServerConfirmButton.GetComponentInChildren<TMP_Text>(true);
        _previousAliasDialogPlaceholder = _aliasDialogPlaceholder != null ? _aliasDialogPlaceholder.text : null;
        _previousAliasDialogSaveLabel = _aliasDialogSaveLabel != null ? _aliasDialogSaveLabel.text : null;

        if (_aliasDialogSaveLabel == null)
        {
            Logger.LogError("Could not open the alias editor because the native dialog labels are unavailable.");
            _previousAliasDialogLabels.Clear();
            _aliasDialogInput = null;
            _aliasDialogHeading = null;
            _aliasDialogPlaceholder = null;
            _aliasDialogSaveLabel = null;

            return;
        }

        _editingHost = _selectedHost;
        _editingPort = _selectedPort;
        _aliasDialogInput.characterLimit = int.MaxValue;
        _aliasDialogInput.text = Aliases.TryGetValue(key, out string existingAlias) ? existingAlias : string.Empty;
        _aliasDialogMessage = $"Edit Alias - {ServerAliasMap.FormatEndpoint(_editingHost, _editingPort)}";
        serverList.m_addServerConfirmButton.onClick = new Button.ButtonClickedEvent();
        serverList.m_addServerConfirmButton.onClick.AddListener(SaveAliasFromDialog);
        serverList.m_addServerCancelButton.onClick = new Button.ButtonClickedEvent();
        serverList.m_addServerCancelButton.onClick.AddListener(CloseEditor);
        _editorOpen = true;
        serverList.m_addServerPanel.SetActive(true);
        Canvas.ForceUpdateCanvases();
        _aliasDialogHeading = FindAliasDialogHeading(
            serverList.m_addServerPanel,
            _aliasDialogInput,
            serverList.m_addServerConfirmButton,
            serverList.m_addServerCancelButton);

        if (_aliasDialogHeading == null)
        {
            Logger.LogError("Could not open the alias editor because the native dialog heading is unavailable.");
            CloseEditor();

            return;
        }

        UpdateAliasDialogLabels();
        serverList.m_addServerConfirmButton.interactable = true;
        _aliasDialogInput.ActivateInputField();
        UpdateNativeEditAliasButtonState();
    }

    private TMP_Text FindAliasDialogHeading(
        GameObject dialogPanel,
        GUIFramework.GuiInputField inputField,
        Button confirmButton,
        Button cancelButton)
    {
        RectTransform panelRect = dialogPanel.transform as RectTransform;

        if (panelRect == null)
        {
            return null;
        }

        TMP_Text heading = null;
        float highestY = float.NegativeInfinity;

        foreach (TMP_Text label in dialogPanel.GetComponentsInChildren<TMP_Text>(true))
        {
            if (label == inputField.textComponent
                || label == inputField.placeholder
                || IsWithin(label.transform, inputField.transform)
                || IsWithin(label.transform, confirmButton.transform)
                || IsWithin(label.transform, cancelButton.transform))
            {
                continue;
            }

            if (!_previousAliasDialogLabels.ContainsKey(label))
            {
                _previousAliasDialogLabels.Add(label, label.text);
            }

            if (dialogPanel.activeInHierarchy && !label.gameObject.activeInHierarchy)
            {
                continue;
            }

            RectTransform labelRect = label.transform as RectTransform;

            if (labelRect == null)
            {
                continue;
            }

            float localY = panelRect.InverseTransformPoint(labelRect.position).y;

            if (localY > highestY)
            {
                heading = label;
                highestY = localY;
            }
        }

        return heading;
    }

    private void UpdateAliasDialogLabels()
    {
        foreach (TMP_Text label in _previousAliasDialogLabels.Keys)
        {
            if (label != null)
            {
                string text = label == _aliasDialogHeading ? _aliasDialogMessage : string.Empty;

                if (label.text != text)
                {
                    label.text = text;
                }
            }
        }

        if (_aliasDialogPlaceholder != null && _aliasDialogPlaceholder.text != "Alias (blank removes)")
        {
            _aliasDialogPlaceholder.text = "Alias (blank removes)";
        }

        if (_aliasDialogSaveLabel != null && _aliasDialogSaveLabel.text != "Save")
        {
            _aliasDialogSaveLabel.text = "Save";
        }
    }

    private static bool IsWithin(Transform child, Transform parent)
    {
        return child == parent || child.IsChildOf(parent);
    }

    private void EnsureNativeEditAliasButton(ServerListGui serverList)
    {
        if (_editAliasButton != null && ReferenceEquals(_buttonServerListGui, serverList))
        {
            return;
        }

        if (_editAliasButton != null)
        {
            Destroy(_editAliasButton.gameObject);
            _editAliasButton = null;
            _buttonServerListGui = null;
        }

        Button sourceButton = FindBackButton(serverList);

        if (sourceButton == null)
        {
            Logger.LogWarning("Could not find the active native Back button to position Edit Alias; F2 remains available.");

            return;
        }

        RectTransform sourceRect = sourceButton.transform as RectTransform;
        TMP_Text sourceLabel = sourceButton.GetComponentInChildren<TMP_Text>(true);

        if (sourceRect == null || sourceLabel == null)
        {
            Logger.LogError("The native Back button is missing its RectTransform or TextMeshPro label.");

            return;
        }

        float buttonWidth = Mathf.Max(
            MinimumEditAliasButtonWidth,
            Mathf.Max(sourceRect.rect.width, sourceLabel.GetPreferredValues("Edit Alias").x + (EditAliasButtonGap * 2f)));
        float buttonHeight = sourceRect.rect.height * EditAliasButtonHeightScale;
        RectTransform buttonParent = FindNativeEditAliasButtonParent(sourceButton, buttonWidth, buttonHeight, out Vector3 buttonPosition);

        if (buttonParent == null)
        {
            Logger.LogWarning("There is not enough room above the native Back button for Edit Alias; F2 remains available.");

            return;
        }

        Button editAliasButton = UnityEngine.Object.Instantiate(sourceButton, buttonParent, true);
        editAliasButton.name = "ServerAliases_EditAlias";
        editAliasButton.gameObject.SetActive(true);
        TMP_Text buttonLabel = editAliasButton.GetComponentInChildren<TMP_Text>(true);

        if (buttonLabel == null)
        {
            Destroy(editAliasButton.gameObject);
            Logger.LogError("The native Back button has no TextMeshPro label to reuse for Edit Alias.");

            return;
        }

        buttonLabel.text = "Edit Alias";
        ButtonTextColor connectTextColor = serverList.m_joinGameButton.GetComponent<ButtonTextColor>();
        ButtonTextColor editTextColor = editAliasButton.GetComponent<ButtonTextColor>();

        if (editTextColor == null)
        {
            editTextColor = editAliasButton.gameObject.AddComponent<ButtonTextColor>();
        }

        if (connectTextColor != null)
        {
            editTextColor.m_disabledColor = connectTextColor.m_disabledColor;
        }
        else
        {
            Logger.LogWarning("The native Connect button has no text-color component; using gray for disabled Edit Alias text.");
            editTextColor.m_disabledColor = Color.gray;
        }

        editAliasButton.onClick = new Button.ButtonClickedEvent();
        editAliasButton.onClick.AddListener(OpenEditorFromButton);

        if (!PositionNativeEditAliasButton(editAliasButton, buttonParent, buttonPosition, buttonWidth, buttonHeight))
        {
            return;
        }

        if (buttonLabel.enableAutoSizing)
        {
            buttonLabel.fontSizeMax += EditAliasButtonFontSizeIncrease;
        }
        else
        {
            buttonLabel.fontSizeMin = buttonLabel.fontSize;
            buttonLabel.fontSizeMax = buttonLabel.fontSize + EditAliasButtonFontSizeIncrease;
            buttonLabel.enableAutoSizing = true;
        }

        _editAliasButton = editAliasButton;
        _buttonServerListGui = serverList;
        UpdateNativeEditAliasButtonState();
    }

    private Button FindBackButton(ServerListGui serverList)
    {
        Button joinButton = serverList.m_joinGameButton;

        if (joinButton == null)
        {
            Logger.LogError("Could not locate the native Join Game button while finding Back.");

            return null;
        }

        Button closestButton = null;
        float closestDistance = float.MaxValue;

        foreach (Button button in serverList.transform.root.GetComponentsInChildren<Button>(true))
        {
            if (button == null || !button.gameObject.activeInHierarchy || button == joinButton)
            {
                continue;
            }

            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);

            if (label == null)
            {
                continue;
            }

            string labelText = label.text.Trim();
            bool isBackButton = string.Equals(labelText, "Back", StringComparison.OrdinalIgnoreCase)
                || string.Equals(labelText, "$menu_back", StringComparison.OrdinalIgnoreCase)
                || button.name.IndexOf("Back", StringComparison.OrdinalIgnoreCase) >= 0;

            if (!isBackButton)
            {
                continue;
            }

            float distance = (button.transform.position - joinButton.transform.position).sqrMagnitude;

            if (distance < closestDistance)
            {
                closestButton = button;
                closestDistance = distance;
            }
        }

        return closestButton;
    }

    private RectTransform FindNativeEditAliasButtonParent(
        Button backButton,
        float buttonWidth,
        float buttonHeight,
        out Vector3 buttonPosition)
    {
        buttonPosition = Vector3.zero;
        RectTransform backRect = backButton.transform as RectTransform;

        if (backRect == null)
        {
            Logger.LogError("The native Back button has no RectTransform.");

            return null;
        }

        Canvas canvas = backButton.GetComponentInParent<Canvas>();

        if (canvas != null)
        {
            canvas = canvas.rootCanvas;
        }

        if (canvas == null || (canvas.renderMode != RenderMode.ScreenSpaceOverlay && canvas.worldCamera == null))
        {
            Logger.LogError("The native Back button has no usable canvas or canvas camera.");

            return null;
        }

        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        for (Transform parent = backButton.transform.parent; parent != null; parent = parent.parent)
        {
            RectTransform parentRect = parent as RectTransform;

            if (parentRect == null
                || Mathf.Approximately(parentRect.lossyScale.x, 0f)
                || Mathf.Approximately(parentRect.lossyScale.y, 0f))
            {
                continue;
            }

            Vector3 backPosition = parentRect.InverseTransformPoint(backRect.position);
            float scaleX = backRect.lossyScale.x / parentRect.lossyScale.x;
            float scaleY = backRect.lossyScale.y / parentRect.lossyScale.y;
            float editAliasWidth = buttonWidth * scaleX;
            float editAliasHeight = buttonHeight * scaleY;
            float backHeight = backRect.rect.height * scaleY;
            float editAliasY = backPosition.y + ((backHeight + editAliasHeight) / 2f) + (EditAliasButtonGap * scaleY);
            Vector3 candidate = new Vector3(backPosition.x, editAliasY, backPosition.z);
            Vector2 screenPosition = RectTransformUtility.WorldToScreenPoint(camera, parentRect.TransformPoint(candidate));
            screenPosition.y -= EditAliasButtonDownOffset;

            if (!RectTransformUtility.ScreenPointToWorldPointInRectangle(parentRect, screenPosition, camera, out Vector3 worldPosition))
            {
                continue;
            }

            candidate = parentRect.InverseTransformPoint(worldPosition);
            bool fitsWidth = backPosition.x - (editAliasWidth / 2f) >= parentRect.rect.xMin
                && backPosition.x + (editAliasWidth / 2f) <= parentRect.rect.xMax;
            bool fitsHeight = candidate.y - (editAliasHeight / 2f) >= parentRect.rect.yMin
                && candidate.y + (editAliasHeight / 2f) <= parentRect.rect.yMax;

            if (fitsWidth && fitsHeight)
            {
                buttonPosition = candidate;

                return parentRect;
            }
        }

        return null;
    }

    private bool PositionNativeEditAliasButton(
        Button editAliasButton,
        RectTransform buttonParent,
        Vector3 buttonPosition,
        float buttonWidth,
        float buttonHeight)
    {
        RectTransform editAliasRect = editAliasButton.transform as RectTransform;

        if (editAliasRect == null)
        {
            Destroy(editAliasButton.gameObject);
            Logger.LogError("Could not position the native Edit Alias button above Back.");

            return false;
        }

        LayoutGroup parentLayout = buttonParent.GetComponent<LayoutGroup>();

        if (parentLayout != null)
        {
            LayoutElement layoutElement = editAliasButton.GetComponent<LayoutElement>();

            if (layoutElement == null)
            {
                layoutElement = editAliasButton.gameObject.AddComponent<LayoutElement>();
            }

            layoutElement.ignoreLayout = true;
        }

        editAliasRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, buttonWidth);
        editAliasRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, buttonHeight);
        editAliasRect.position = buttonParent.TransformPoint(buttonPosition);
        editAliasButton.transform.SetAsLastSibling();

        return true;
    }

    private void OpenEditorFromButton()
    {
        OpenEditor();
    }

    private void SaveAliasFromDialog()
    {
        ShouldRunAddServer(_buttonServerListGui);
    }

    private void UpdateNativeEditAliasButtonState()
    {
        if (_editAliasButton != null)
        {
            _editAliasButton.gameObject.SetActive(_serverListVisible);
            _editAliasButton.interactable = CanEditSelectedServer();
        }
    }

    private bool CanEditSelectedServer()
    {
        if (!_serverListVisible || !_hasSelectedServer || _editorOpen || _buttonServerListGui == null)
        {
            return false;
        }

        IList serverLists = _serverListsField.GetValue(_buttonServerListGui) as IList;
        int currentList = (int)_currentServerListField.GetValue(_buttonServerListGui);

        if (!ServerAliasTab.TryIsEditable(serverLists, currentList, out bool editable))
        {
            if (!_invalidServerListReported)
            {
                Logger.LogWarning("Could not determine the active server list; alias editing is disabled.");
                _invalidServerListReported = true;
            }

            return false;
        }

        _invalidServerListReported = false;

        return editable;
    }

    private bool SaveAlias(string host, ushort port, string alias)
    {
        var updatedAliases = new Dictionary<string, string>(Aliases, StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(alias))
        {
            if (!ServerAliasMap.TryRemoveAlias(updatedAliases, host, port))
            {
                Logger.LogError("Could not remove the alias because the selected server address is invalid.");
                ShowAliasDialogError("Could not remove alias");

                return false;
            }
        }
        else if (!ServerAliasMap.TrySetAlias(updatedAliases, host, port, alias, out string error))
        {
            Logger.LogWarning($"Could not save the server alias: {error}");
            ShowAliasDialogError(error);

            return false;
        }

        string previousMappings = _serverMappings.Value;
        _serverMappings.Value = ServerAliasMap.Serialize(updatedAliases);

        try
        {
            Config.Save();
        }
        catch (IOException exception)
        {
            SaveFailed(previousMappings, exception);

            return false;
        }
        catch (UnauthorizedAccessException exception)
        {
            SaveFailed(previousMappings, exception);

            return false;
        }

        Aliases = updatedAliases;
        ServerListGui.UpdateServerListGuiStatic();

        return true;
    }

    private void SaveFailed(string previousMappings, Exception exception)
    {
        _serverMappings.Value = previousMappings;
        Logger.LogError($"Failed to save server aliases: {exception}");
        ShowAliasDialogError("Could not save alias");
    }

    private void ShowAliasDialogError(string message)
    {
        _aliasDialogMessage = message;
        UpdateAliasDialogLabels();
    }

    private void CloseEditor()
    {
        if (_editorOpen)
        {
            ServerListGui serverList = _buttonServerListGui;

            if (_aliasDialogInput != null)
            {
                _aliasDialogInput.text = _previousAliasDialogInput;
                _aliasDialogInput.characterLimit = _previousAliasInputCharacterLimit;
            }

            foreach (KeyValuePair<TMP_Text, string> label in _previousAliasDialogLabels)
            {
                if (label.Key != null)
                {
                    label.Key.text = label.Value;
                }
            }

            if (_aliasDialogPlaceholder != null)
            {
                _aliasDialogPlaceholder.text = _previousAliasDialogPlaceholder;
            }

            if (_aliasDialogSaveLabel != null)
            {
                _aliasDialogSaveLabel.text = _previousAliasDialogSaveLabel;
            }

            if (serverList != null)
            {
                if (serverList.m_addServerPanel != null && serverList.m_addServerPanel.activeSelf)
                {
                    serverList.m_addServerPanel.SetActive(false);
                }

                if (serverList.m_addServerConfirmButton != null)
                {
                    serverList.m_addServerConfirmButton.onClick = _previousConfirmClick;
                    serverList.m_addServerConfirmButton.interactable = _previousConfirmInteractable;
                }

                if (serverList.m_addServerCancelButton != null)
                {
                    serverList.m_addServerCancelButton.onClick = _previousCancelClick;
                }
            }
        }

        _editorOpen = false;
        _aliasDialogInput = null;
        _aliasDialogHeading = null;
        _aliasDialogPlaceholder = null;
        _aliasDialogSaveLabel = null;
        _previousAliasDialogInput = null;
        _previousAliasDialogLabels.Clear();
        _previousConfirmClick = null;
        _previousCancelClick = null;
        _previousAliasDialogPlaceholder = null;
        _previousAliasDialogSaveLabel = null;
        _aliasDialogMessage = null;
        _editingHost = null;
        _editingPort = 0;
        UpdateNativeEditAliasButtonState();
    }

    private void OnDestroy()
    {
        CloseEditor();
        _harmony?.UnpatchSelf();

        if (_editAliasButton != null)
        {
            Destroy(_editAliasButton.gameObject);
        }

        if (ReferenceEquals(_instance, this))
        {
            _instance = null;
            Log = null;
            Aliases = null;
        }
    }
}