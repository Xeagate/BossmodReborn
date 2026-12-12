using Dalamud.Bindings.ImGui;
using FFXIVClientStructs.FFXIV.Client.Game.Group;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.Game.UI;

namespace BossMod;

sealed class DebugParty
{
    public unsafe void Draw(bool secondary)
    {
        // note: alliance slots, unlike normal slots, are more permanent - if a player leaves, other players retain their indices (leaving gaps)
        // also content ID for all alliance members always seems to be 0; this isn't a huge deal, since alliance members are always in the same zone and thus have valid object IDs
        var gm = GroupManager.Instance()->GetGroup(secondary);
        var ui = UIState.Instance();
        ImGui.TextUnformatted($"隊伍人數：{gm->MemberCount}，團隊類型：{(!gm->IsAlliance ? "無" : gm->IsSmallGroupAlliance ? "小隊制" : "一般")}，有支援隊員：{ui->Buddy.DutyHelperInfo.HasHelpers}");

        ImGui.BeginTable("party-custom", 7, ImGuiTableFlags.Resizable);
        ImGui.TableSetupColumn("索引");
        ImGui.TableSetupColumn("內容 ID");
        ImGui.TableSetupColumn("實體 ID");
        ImGui.TableSetupColumn("名稱");
        ImGui.TableSetupColumn("區域");
        ImGui.TableSetupColumn("伺服器");
        ImGui.TableSetupColumn("位置");
        ImGui.TableHeadersRow();
        for (var i = 0; i < gm->MemberCount; ++i)
        {
            DrawPartyMember($"P{i}", ref gm->PartyMembers[i]);
        }

        for (var i = 0; i < gm->AllianceMembers.Length; ++i)
        {
            if (gm->AllianceMembers[i].IsValidAllianceMember())
            {
                DrawPartyMember($"A{i}", ref gm->AllianceMembers[i]);
            }
        }

        for (var i = 0; i < ui->Buddy.DutyHelperInfo.ENpcIds.Length; ++i)
        {
            var id = ui->Buddy.DutyHelperInfo.DutyHelpers[i].EntityId;
            if (id == 0xE0000000)
            {
                continue;
            }

            var obj = GameObjectManager.Instance()->Objects.GetObjectByEntityId(id);
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.TextUnformatted($"B{i}");
            ImGui.TableNextColumn();
            ImGui.TextUnformatted($"{ui->Buddy.DutyHelperInfo.ENpcIds[i]}");
            ImGui.TableNextColumn();
            ImGui.TextUnformatted($"{id:X}");
            ImGui.TableNextColumn();
            ImGui.TextUnformatted($"{obj->NameString}");
            ImGui.TableNextColumn();
            ImGui.TextUnformatted("---");
            ImGui.TableNextColumn();
            ImGui.TextUnformatted("---");
            ImGui.TableNextColumn();
            ImGui.TextUnformatted($"{Utils.Vec3String(obj->Position)}");
        }
        ImGui.EndTable();
    }

    private unsafe void DrawPartyMember(string index, ref PartyMember member)
    {
        ImGui.TableNextRow();
        ImGui.TableNextColumn();
        ImGui.TextUnformatted(index);
        ImGui.TableNextColumn();
        ImGui.TextUnformatted($"{member.AccountId:X}.{member.ContentId:X}");
        ImGui.TableNextColumn();
        ImGui.TextUnformatted($"{member.EntityId:X}");
        ImGui.TableNextColumn();
        ImGui.TextUnformatted(member.NameString);
        ImGui.TableNextColumn();
        ImGui.TextUnformatted($"{member.TerritoryType}");
        ImGui.TableNextColumn();
        ImGui.TextUnformatted($"{member.HomeWorld}");
        ImGui.TableNextColumn();
        ImGui.TextUnformatted(Utils.Vec3String(member.Position));
    }
}
