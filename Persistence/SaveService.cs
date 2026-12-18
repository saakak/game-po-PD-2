using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Persistence
{
    public enum WalkingMode { Smart, Click, Hold }

    public class GameSettings
    {
        public WalkingMode Walking { get; set; }
        public bool Fullscreen { get; set; }
        public double MasterVolume { get; set; } = 0.8;
        public double MusicVolume { get; set; } = 0.45;
        public double EffectsVolume { get; set; } = 0.7;
        public double AmbientVolume { get; set; } = 0.45;
        public bool ShowGridCoordinates { get; set; } = false;
        public bool ShowStatusLabels { get; set; } = true;
        public GameMode DefaultMode { get; set; } = GameMode.Medium;
        public HeroClass DefaultHeroClass { get; set; } = HeroClass.Swordsman;
    }

    public class RunRecord
    {
        public string DateText { get; set; } = string.Empty;
        public string ModeName { get; set; } = string.Empty;
        public string HeroName { get; set; } = string.Empty;
        public bool IsVictory { get; set; }
        public int BossesDefeated { get; set; }
        public int EnemiesKilled { get; set; }
        public int GoldEarned { get; set; }

        public string SummaryLine =>
            $"{DateText} | {(IsVictory ? "ПОБЕДА" : "ПОРАЖЕНИЕ")} | {HeroName} ({ModeName}) | Боссов: {BossesDefeated} | Врагов: {EnemiesKilled} | Золото: {GoldEarned}";
    }

    public class PlayerProfile
    {
        public int TotalRuns { get; set; }
        public int TotalVictories { get; set; }
        public int TotalBossesDefeated { get; set; }
        public int TotalEnemiesKilled { get; set; }
    }

    public partial class SaveService
    {
        private readonly string saveDirectory;
        private readonly string settingsPath;
        private readonly string recordsPath;
        private readonly string profilePath;
        private readonly JsonSerializerOptions jsonOptions = new() { WriteIndented = true };

        public SaveService()
        {
            saveDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SaveData");
            settingsPath = Path.Combine(saveDirectory, "settings.json");
            recordsPath = Path.Combine(saveDirectory, "records.json");
            profilePath = Path.Combine(saveDirectory, "profile.json");
        }

        public GameSettings LoadSettings()
        {
            return LoadJson(settingsPath, () => new GameSettings());
        }

        public bool SaveSettings(GameSettings settings) => SaveJson(settingsPath, settings);

        public List<RunRecord> LoadRecords()
        {
            return LoadJson(recordsPath, () => new List<RunRecord>());
        }

        public void AddRecord(RunRecord record)
        {
            var records = LoadRecords();
            records.Insert(0, record);
            if (records.Count > 50)
                records = records.Take(50).ToList();
            SaveJson(recordsPath, records);

            var profile = LoadProfile();
            profile.TotalRuns++;
            if (record.IsVictory) profile.TotalVictories++;
            profile.TotalBossesDefeated += record.BossesDefeated;
            profile.TotalEnemiesKilled += record.EnemiesKilled;
            SaveProfile(profile);
        }

        public bool ClearRecords() => SaveJson(recordsPath, new List<RunRecord>());

        public PlayerProfile LoadProfile()
        {
            return LoadJson(profilePath, () => new PlayerProfile());
        }

        public void SaveProfile(PlayerProfile profile)
        {
            SaveJson(profilePath, profile);
        }

        private T LoadJson<T>(string path, Func<T> fallback)
        {
            try
            {
                if (!File.Exists(path)) return fallback();
                string json = File.ReadAllText(path);
                return JsonSerializer.Deserialize<T>(json, jsonOptions) ?? fallback();
            }
            catch
            {
                return fallback();
            }
        }

        private bool SaveJson<T>(string path, T data)
        {
            try
            {
                string json = JsonSerializer.Serialize(data, jsonOptions);
                Engine.Chronicle.WriteSnapshot(path,json);
                return true;
            }
            catch(Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }
    }
}
