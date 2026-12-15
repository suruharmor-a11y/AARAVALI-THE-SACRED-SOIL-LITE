#!/usr/bin/env python3
"""Static playable-loop contracts for scorecard, warmup, lobby and TDM scenes."""
from pathlib import Path
import re
import unittest
ROOT=Path(__file__).resolve().parents[1]
def read(p): return (ROOT/p).read_text(encoding="utf-8")
class PlayableLoopTests(unittest.TestCase):
    def test_victory_banner_slow_motion_and_scorecard_buttons(self):
        c=read("Assets/Scripts/UI/VictoryScorecardUI.cs")
        for s in ["अरावली के सच्चे रक्षक","Time.timeScale = 0.45f","Time.unscaledDeltaTime","Continue_Lobby","Play_Again","Share_Victory","DamageDealt","SurvivalSeconds","Assists","StewardshipScore","PlayerLevel"]:
            self.assertIn(s,c)
    def test_player_stats_are_server_write_only_and_assists_are_tracked(self):
        c=read("Assets/Scripts/Network/PlayerStateSync.cs")
        for s in ["NetworkVariable<int> DamageDealt","NetworkVariable<int> Assists","NetworkVariable<int> SurvivalSeconds","NetworkVariable<int> Experience","NetworkVariableWritePermission.Server","RecordDamageServer","RegisterAssistServer"]:
            self.assertIn(s,c)
        health=read("Assets/Scripts/Gameplay/PlayerHealthArmorSystem.cs")
        self.assertIn("AwardAssistContributors",health)
    def test_warmup_is_30_seconds_and_gun_test_is_nonlethal(self):
        match=read("Assets/Scripts/Gameplay/MatchStateManager.cs")
        combat=read("Assets/Scripts/Gameplay/PlayerCombatSystem.cs")
        self.assertIn("warmupSeconds = 30",match)
        self.assertIn("MatchPhase.Warmup",match)
        self.assertIn("WarmupCountdown",match)
        self.assertIn("Warmup consumes ammunition",combat)
    def test_matchmaker_uses_mode_specific_queues_and_server_validates_authenticated_mode(self):
        rules=read("Assets/Scripts/Gameplay/GameModeRules.cs")
        client=read("Assets/Scripts/Network/MatchmakerClient.cs")
        server=read("Assets/Scripts/Network/DedicatedServerBootstrap.cs")
        self.assertIn("AARAVALI_BR_SOLO_60", rules)
        self.assertIn("AARAVALI_BR_DUO_60", rules)
        self.assertIn("gameMode = GameModeRules.SelectedMode.ToString()", client)
        self.assertIn("MatchStateManager match = FindFirstObjectByType<MatchStateManager>()", server)
        self.assertIn("serverMatchModeSet", server)
        self.assertIn("All players in this allocation must use the same game mode.", server)

    def test_modes_allocate_solo_duo_squad_custom_and_tdm(self):
        rules=read("Assets/Scripts/Gameplay/GameModeRules.cs")
        squad=read("Assets/Scripts/Network/SquadAssignmentSystem.cs")
        for s in ["BattleRoyaleSolo","BattleRoyaleDuo","BattleRoyaleSquad","Custom1v1","Custom2v2","TeamDeathmatch4v4"]:
            self.assertIn(s,rules)
        self.assertIn("counts[i] < teamSize",squad)
        self.assertIn("for (int i = 0; i < teamCount; i++)",squad)
    def test_tdm_goal_respawn_and_bow_loadout_are_wired(self):
        tdm=read("Assets/Scripts/Gameplay/ArenaTdmMatchController.cs")
        combat=read("Assets/Scripts/Gameplay/PlayerCombatSystem.cs")
        self.assertIn("Mathf.Clamp(TeamOneKills.Value+1,0,40)",tdm)
        self.assertIn("Time.time+3f",tdm)
        self.assertIn("WarmupSeconds.Value=10",tdm)
        self.assertIn("RequestSelectWeapon",combat)
        self.assertIn("Aravalli Dhanush",combat)
    def test_four_arena_scenes_are_generated_and_added_to_build_settings(self):
        builder=read("Assets/Editor/AaravaliArenaSceneBuilder.cs")
        setup=read("Assets/Editor/AaravaliOneClickSetup.cs")
        for name in ["04_Arena_Kumbhalgarh","05_Arena_Jaisamand","06_Arena_Forest","07_Arena_Chittorgarh"]:
            self.assertIn(name,builder)
        self.assertIn("BuildArenaScenesForAutomation",setup)
    def test_main_menu_exposes_dedicated_solo_duo_squad_queue_choices(self):
        menu=read("Assets/Editor/AaravaliMenuBuilder.cs")
        online=read("Assets/Scripts/UI/OnlineLobbyUI.cs")
        self.assertIn("Mode_Solo", menu)
        self.assertIn("Mode_Duo", menu)
        self.assertIn("Mode_Squad", menu)
        self.assertIn("controller.SelectGameMode", menu)
        self.assertIn("SelectGameMode(int value)", online)

    def test_lobby_buttons_have_persistent_mode_arena_outfit_language_and_invite_wiring(self):
        builder=read("Assets/Editor/AaravaliLobbySceneBuilder.cs")
        controller=read("Assets/Scripts/UI/LobbySceneUI.cs")
        for s in ["AddIntPersistentListener","ui.SelectMode","ui.SelectArena","ui.SelectOutfit","ui.SelectLanguage","ui.CopyInviteCode","ui.HostDirectIp","ui.JoinDirectIp"]:
            self.assertIn(s,builder)
        for s in ["StartBattleClicked","GameModeRules.MaximumPlayers","SelectArena","StartHost","StartClient"]:
            self.assertIn(s,controller)
    def test_chittorgarh_arena_restricts_loadout_to_sniper_and_bow(self):
        combat=read("Assets/Scripts/Gameplay/PlayerCombatSystem.cs")
        hud=read("Assets/Scripts/UI/ArenaTdmHUD.cs")
        self.assertIn('07_Arena_Chittorgarh', combat)
        self.assertIn("index < 2", combat)
        self.assertIn("EquippedWeaponIndex.Value == 2 ? 3 : 2", combat)
        self.assertIn("sniperBowOnly", hud)

    def test_post_match_scene_transition_is_server_validated(self):
        match=read("Assets/Scripts/Gameplay/MatchStateManager.cs")
        tdm=read("Assets/Scripts/Gameplay/ArenaTdmMatchController.cs")
        self.assertIn("PostMatchSceneRequestRpc", match)
        self.assertRegex(match, r"\[Rpc\(SendTo\.Server,\s*RequireOwnership\s*=\s*false\)\]")
        self.assertIn("Phase.Value != MatchPhase.Finished", match)
        self.assertIn('sceneName != "02_Lobby"', match)
        self.assertIn("PostMatchSceneRequestRpc", tdm)

    def test_lobby_can_copy_relay_or_direct_ip_invites(self):
        lobby=read("Assets/Scripts/UI/LobbySceneUI.cs")
        direct=read("Assets/Scripts/Network/DirectIpConnectionManager.cs")
        self.assertIn("GetLocalIPv4Address", direct)
        self.assertIn("GUIUtility.systemCopyBuffer = ip + \":\" + port", lobby)
        self.assertIn("CopyInviteCode()", lobby)

    def test_tdm_ui_selects_loadout_through_owner_server_rpc(self):
        ui=read("Assets/Scripts/UI/ArenaTdmHUD.cs")
        combat=read("Assets/Scripts/Gameplay/PlayerCombatSystem.cs")
        self.assertIn("RequestSelectWeapon(index)",ui)
        self.assertIn("SelectWeaponRequestRpc",combat)
        self.assertIn("tdm.WarmupSeconds.Value <= 0",combat)
if __name__=="__main__": unittest.main(verbosity=2)
