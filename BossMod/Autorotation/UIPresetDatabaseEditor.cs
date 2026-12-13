using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace BossMod.Autorotation;

// note: the editor assumes it's the only thing that modifies the database instance; having multiple editors or editing database externally will break things
public sealed class UIPresetDatabaseEditor(RotationDatabase rotationDB)
{
    private readonly PresetDatabase PresetDB = rotationDB.Presets;

    private int _selectedPresetIndex = -1;
    private bool _selectedPresetDefault;
    private int _pendingSelectPresetIndex = -1; // if >= 0, we want to select different preset, but current one has modifications
    private bool _pendingSelectPresetDefault;
    private Type? _selectedModuleType; // we want module selection to be persistent when changing presets
    private UIPresetEditor? _selectedPreset;

    private bool HaveUnsavedModifications => _selectedPreset?.Modified ?? false;

    public void Draw()
    {
        if (_pendingSelectPresetIndex >= 0)
            DrawPendingSwitch();
        DrawPresetSelector();
        if (_selectedPreset != null)
        {
            _selectedPreset.Draw();
            _selectedModuleType = _selectedPreset.SelectedModuleType ?? _selectedModuleType;
        }
        else
        {
            ImGui.TextUnformatted("選擇要編輯的預設方案，或建立新方案。");
        }
    }

    private void DrawPendingSwitch()
    {
        if (_pendingSelectPresetIndex < 0)
            return;
        if (!HaveUnsavedModifications)
        {
            CompleteChangeCurrentPreset();
            return;
        }

        ImGui.OpenPopup("尚未儲存的變更###Unsaved modifications"); // TODO: why do i have to do it every frame???
        var modalOpen = true;
        using var modal = ImRaii.PopupModal("尚未儲存的變更###Unsaved modifications", ref modalOpen, ImGuiWindowFlags.AlwaysAutoResize);
        if (!modal)
            return;
        ImGui.TextUnformatted($"「{_selectedPreset?.Preset.Name}」有尚未儲存的變更。");
        ImGui.TextUnformatted("切換方案前，請先儲存或捨棄變更。");
        ImGui.TextUnformatted("要怎麼處理？");
        if (DrawSaveCurrentPresetButton())
        {
            SaveCurrentPreset();
            CompleteChangeCurrentPreset();
        }
        ImGui.SameLine();
        if (UIMisc.Button("另存副本###Save as copy", _selectedPresetIndex < 0, "新方案不能另存副本"))
        {
            SaveCurrentPresetAsCopy();
            CompleteChangeCurrentPreset();
        }
        ImGui.SameLine();
        if (ImGui.Button("捨棄變更###Discard"))
        {
            CompleteChangeCurrentPreset();
        }
        ImGui.SameLine();
        if (ImGui.Button("取消###Cancel") || !modalOpen)
        {
            _pendingSelectPresetIndex = -1;
        }
        if (_pendingSelectPresetIndex < 0)
            ImGui.CloseCurrentPopup();
    }

    private void DrawPresetSelector()
    {
        UIMisc.HelpMarker("""
            若要使用自動循環，請先建立「預設方案」。
            在方案中選擇循環模組，並為每個模組設定策略。
            模組會依戰況列出可施放的技能及其優先度，系統在下次能出手時會選擇優先度最高的技能。
            你可以用同一組模組建立單體與範圍兩套方案，分別設定不同策略。
            如果只想暫時切換策略，可以指定組合鍵，例如按住 Shift 時延後兩分鐘爆發。
            """);
        ImGui.SameLine();

        var selectedPresetList = _selectedPresetDefault ? PresetDB.DefaultPresets : PresetDB.UserPresets;
        if (_selectedPresetIndex >= selectedPresetList.Count)
        {
            _selectedPresetIndex = -1;
            _selectedPreset = null;
        }

        ImGui.SetNextItemWidth(200);
        using (var combo = ImRaii.Combo("預設方案###Preset", _selectedPreset == null ? "" : _selectedPresetIndex < 0 ? "〈新方案〉" : selectedPresetList[_selectedPresetIndex].Name))
        {
            if (combo)
            {
                DrawPresetListElements(true);
                DrawPresetListElements(false);
            }
        }

        ImGui.SameLine();
        if (DrawSaveCurrentPresetButton())
            SaveCurrentPreset();
        ImGui.SameLine();
        if (UIMisc.Button("另存副本###Save as copy", _selectedPresetIndex < 0, "新方案不能另存副本"))
            SaveCurrentPresetAsCopy();
        ImGui.SameLine();
        if (UIMisc.Button("還原###Revert", 0, (!HaveUnsavedModifications, "目前方案沒有變更"), (_selectedPresetIndex < 0, "尚未選擇方案")))
            RevertCurrentPreset();
        ImGui.SameLine();
        if (UIMisc.Button("新增###New", HaveUnsavedModifications, "請先儲存或捨棄目前方案的變更"))
            CreateNewPreset(-1, false);
        ImGui.SameLine();
        if (UIMisc.Button("複製###Copy", 0, (HaveUnsavedModifications, "請先儲存或捨棄目前方案的變更"), (_selectedPresetIndex < 0, "尚未選擇方案")))
            CreateNewPreset(_selectedPresetIndex, _selectedPresetDefault);
        ImGui.SameLine();
        if (UIMisc.Button("刪除###Delete", 0, (_selectedPresetDefault, "無法刪除內建方案。若要隱藏 VBM 方案，請到「設定 → 自動循環」調整。"), (!ImGui.GetIO().KeyShift, "按住 Shift 才能刪除"), (_selectedPresetIndex < 0, "尚未選擇方案")))
            DeleteCurrentPreset();
        ImGui.SameLine();
        if (UIMisc.Button("匯出###Export", _selectedPreset == null, "尚未選擇方案"))
            ExportToClipboard();
        ImGui.SameLine();
        if (UIMisc.Button("匯入###Import", HaveUnsavedModifications, "請先儲存或捨棄目前方案的變更"))
            ImportNewPresetFromClipboard();
    }

    private void DrawPresetListElements(bool defaultPresets)
    {
        var presets = defaultPresets ? PresetDB.DefaultPresets : PresetDB.UserPresets;
        for (var i = 0; i < presets.Count; ++i)
        {
            var preset = presets[i];
            if (PresetDB.IsHidden(preset))
                continue;

            if (ImGui.Selectable(preset.Name, _selectedPresetDefault == defaultPresets && _selectedPresetIndex == i))
            {
                _pendingSelectPresetIndex = i;
                _pendingSelectPresetDefault = defaultPresets;
            }

            if (!defaultPresets && ImGui.IsItemActive() && !ImGui.IsItemHovered())
            {
                var j = ImGui.GetMouseDragDelta().Y < 0 ? i - 1 : i + 1;
                if (j >= 0 && j < presets.Count)
                {
                    (presets[i], presets[j]) = (presets[j], presets[i]);
                    if (_selectedPresetIndex == i && _selectedPresetDefault == defaultPresets)
                        _selectedPresetIndex = j;
                    else if (_selectedPresetIndex == j && _selectedPresetDefault == defaultPresets)
                        _selectedPresetIndex = i;
                    PresetDB.Modify(-1, null);
                    ImGui.ResetMouseDragDelta();
                }
            }
        }
    }

    private bool DrawSaveCurrentPresetButton() => UIMisc.Button("儲存###Save", 0, (!HaveUnsavedModifications, "目前方案沒有變更"), (_selectedPreset?.NameConflict ?? false, "方案名稱不可空白，也不能與現有方案同名"));

    private void RevertCurrentPreset() => _selectedPreset = new(PresetDB, _selectedPresetIndex, _selectedPresetDefault, _selectedModuleType);

    private void SaveCurrentPreset()
    {
        if (!_selectedPresetDefault && _selectedPreset != null && _selectedPreset.Modified && !_selectedPreset.NameConflict)
        {
            PresetDB.Modify(_selectedPresetIndex, _selectedPreset.Preset);
            if (_selectedPresetIndex < 0)
                _selectedPresetIndex = PresetDB.UserPresets.Count - 1;
            RevertCurrentPreset();
        }
        else
        {
            Service.Log($"[PD] Save called when current preset #{_selectedPresetIndex} (default={_selectedPresetDefault}) is not modified or has bad name '{_selectedPreset?.Preset.Name}'");
        }
    }

    private void SaveCurrentPresetAsCopy()
    {
        if (_selectedPresetIndex >= 0 && _selectedPreset != null)
        {
            _selectedPreset.DetachFromSource();
            _selectedPreset.MakeNameUnique();
            _selectedPresetIndex = PresetDB.UserPresets.Count;
            _selectedPresetDefault = false;
            PresetDB.Modify(-1, _selectedPreset.Preset);
            RevertCurrentPreset();
        }
        else
        {
            Service.Log($"[PD] Save-as called when no preset is selected");
        }
    }

    private void CreateNewPreset(int referenceIndex, bool referenceDefault)
    {
        _selectedPresetIndex = -1;
        _selectedPresetDefault = false;
        _selectedPreset = new(PresetDB, referenceIndex, referenceDefault, _selectedModuleType);
        _selectedPreset.DetachFromSource();
        _selectedPreset.MakeNameUnique();
    }

    private void DeleteCurrentPreset()
    {
        if (!_selectedPresetDefault && _selectedPresetIndex >= 0)
        {
            PresetDB.Modify(_selectedPresetIndex, null);
            _selectedPresetIndex = -1;
            _selectedPreset = null;
        }
        else
        {
            Service.Log($"[PD] Delete called default or no preset is selected (index={_selectedPresetIndex}, default={_selectedPresetDefault})");
        }
    }

    private void CompleteChangeCurrentPreset()
    {
        _selectedPresetIndex = _pendingSelectPresetIndex;
        _selectedPresetDefault = _pendingSelectPresetDefault;
        _pendingSelectPresetIndex = -1;
        _pendingSelectPresetDefault = false;
        RevertCurrentPreset();
    }

    private void ExportToClipboard()
    {
        if (_selectedPreset != null)
        {
            ImGui.SetClipboardText(JsonSerializer.Serialize(_selectedPreset.Preset, Serialization.BuildSerializationOptions()));
        }
        else
        {
            Service.Log($"[PD] Export called no preset is selected");
        }
    }

    private void ImportNewPresetFromClipboard()
    {
        try
        {
            var finfo = new FileInfo("<import from clipboard>");
            var json = JsonNode.Parse(ImGui.GetClipboardText());

            // handle case where someone has posted the entire raw json for whatever reason
            if (json?.AsObject()?.TryGetPropertyValue("payload", out var obj) == true)
                json = obj;

            // let users import encounter-specific plans from here for convenience
            if (json?.AsObject()?.ContainsKey("Encounter") == true)
            {
                foreach (var conv in PlanPresetConverter.PlanSchema.Converters)
                    json = conv(json, 0, finfo);

                var plan = JsonSerializer.Deserialize<Plan>(json, Serialization.BuildSerializationOptions())!;
                plan.Guid = Guid.NewGuid().ToString();

                rotationDB.Plans.ModifyPlan(null, plan);

                Service.Notifications.AddNotification(new()
                {
                    Content = $"已匯入「{plan.Name}」（等級 {plan.Level}，{plan.Class}）"
                });

                return;
            }

            json = new JsonArray(json);

            foreach (var conv in PlanPresetConverter.PresetSchema.Converters)
                json = conv(json, 0, finfo);

            var preset = JsonSerializer.Deserialize<Preset>(json.AsArray()[0], Serialization.BuildSerializationOptions())!;
            _selectedPresetIndex = -1;
            _selectedPresetDefault = false;
            _selectedPreset = new(PresetDB, preset, _selectedModuleType);
        }
        catch (Exception ex)
        {
            Service.Logger.Warning(ex, $"Failed to parse preset");
            Service.Notifications.AddNotification(new()
            {
                Title = "匯入方案時發生錯誤",
                Content = ex.Message,
                Type = Dalamud.Interface.ImGuiNotification.NotificationType.Warning
            });
        }
    }
}
