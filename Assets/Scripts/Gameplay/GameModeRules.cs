using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    public enum AaravaliGameMode : byte { BattleRoyaleSolo, BattleRoyaleDuo, BattleRoyaleSquad, Custom1v1, Custom2v2, TeamDeathmatch4v4 }

    public static class GameModeRules
    {
        private const string PreferenceKey = "AARAVALI_GAME_MODE";
        public static AaravaliGameMode SelectedMode
        {
            get { int value = PlayerPrefs.GetInt(PreferenceKey, (int)AaravaliGameMode.BattleRoyaleSquad); return IsValid(value) ? (AaravaliGameMode)value : AaravaliGameMode.BattleRoyaleSquad; }
            set { if (IsValid((int)value)) { PlayerPrefs.SetInt(PreferenceKey, (int)value); PlayerPrefs.Save(); } }
        }
        public static bool IsValid(int value) { return value >= 0 && value <= (int)AaravaliGameMode.TeamDeathmatch4v4; }
        public static bool TryParse(string value, out AaravaliGameMode mode)
        {
            mode = AaravaliGameMode.BattleRoyaleSquad;
            if (!System.Enum.TryParse(value, true, out mode)) return false;
            return IsValid((int)mode);
        }
        public static string MatchmakerQueueName(AaravaliGameMode mode)
        {
            switch (mode)
            {
                case AaravaliGameMode.BattleRoyaleSolo: return "AARAVALI_BR_SOLO_60";
                case AaravaliGameMode.BattleRoyaleDuo: return "AARAVALI_BR_DUO_60";
                case AaravaliGameMode.BattleRoyaleSquad: return "AARAVALI_BR_60";
                default: return string.Empty;
            }
        }
        public static int TeamSize(AaravaliGameMode mode)
        {
            switch (mode) { case AaravaliGameMode.BattleRoyaleSolo: case AaravaliGameMode.Custom1v1: return 1; case AaravaliGameMode.BattleRoyaleDuo: case AaravaliGameMode.Custom2v2: return 2; case AaravaliGameMode.TeamDeathmatch4v4: case AaravaliGameMode.BattleRoyaleSquad: return 4; default: return 4; }
        }
        public static int MaximumPlayers(AaravaliGameMode mode)
        {
            switch (mode) { case AaravaliGameMode.BattleRoyaleSolo: return 60; case AaravaliGameMode.BattleRoyaleDuo: return 60; case AaravaliGameMode.BattleRoyaleSquad: return 60; case AaravaliGameMode.Custom1v1: return 2; case AaravaliGameMode.Custom2v2: return 4; case AaravaliGameMode.TeamDeathmatch4v4: return 8; default: return 60; }
        }
        public static int MaximumTeams(AaravaliGameMode mode) { return Mathf.Max(1, MaximumPlayers(mode) / TeamSize(mode)); }
        public static string ArenaSceneName(int index)
        {
            string[] scenes = { "04_Arena_Kumbhalgarh", "05_Arena_Jaisamand", "06_Arena_Forest", "07_Arena_Chittorgarh" };
            return scenes[Mathf.Clamp(index, 0, scenes.Length - 1)];
        }
        public static string DisplayName(AaravaliGameMode mode)
        {
            switch (mode) { case AaravaliGameMode.BattleRoyaleSolo: return "SOLO • 60 PLAYERS"; case AaravaliGameMode.BattleRoyaleDuo: return "DUO • 30 TEAMS"; case AaravaliGameMode.BattleRoyaleSquad: return "SQUAD • 15 TEAMS"; case AaravaliGameMode.Custom1v1: return "CUSTOM • 1v1"; case AaravaliGameMode.Custom2v2: return "CUSTOM • 2v2"; case AaravaliGameMode.TeamDeathmatch4v4: return "TDM • 4v4"; default: return "SQUAD"; }
        }
    }
}