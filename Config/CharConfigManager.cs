using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Full_Bot
{
    public enum LootPickupMode
    {
        AllExceptUnlistedMatts = 0,
        CoinsAndAllowedList = 1,
        AllowedListOnly = 2
    }

    public class SkillMacroConfig
    {
        public string Name { get; set; } = string.Empty;
        public List<uint> SkillIds { get; set; } = new List<uint>();

        public string FormatSkillIdsCsv()
        {
            if (SkillIds == null || SkillIds.Count == 0)
                return string.Empty;

            return string.Join(", ", SkillIds);
        }

        public static List<uint> ParseSkillIdsCsv(string csv)
        {
            var result = new List<uint>();
            if (string.IsNullOrWhiteSpace(csv))
                return result;

            string[] tokens = csv.Split(new[] { ',', ';', ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string raw in tokens)
            {
                string t = raw.Trim();
                if (uint.TryParse(t, out uint id) && id > 0u && !result.Contains(id))
                    result.Add(id);
            }

            return result;
        }
    }

    public class BuffIconAssociation
    {
        public uint SkillId { get; set; }
        public ushort IconId { get; set; }
    }

    public partial class CharBotConfig
    {
        public string PlayerName { get; set; } = string.Empty;
        public uint PlayerId { get; set; } = 0u;
        public BotMode Mode { get; set; } = BotMode.AutoFarme;

        public string Role { get; set; } = "Solo";
        public uint LeaderPlayerId { get; set; } = 0u;

        // --- CONFIGURAÇÕES DO AUTO FARM ---
        public bool AutoAttackEnabled { get; set; } = true;
        public List<SkillMacroConfig> SkillMacros { get; set; } = new List<SkillMacroConfig>();
        public string BattleMacroName { get; set; } = string.Empty;
        public string BuffMacroName { get; set; } = string.Empty;

        public float FarmX { get; set; } = 0f;
        public float FarmZ { get; set; } = 0f;
        public float StayRadius { get; set; } = 35f;
        public bool KeepInRadius { get; set; } = true;
        public int FlyAltitude { get; set; } = 50;

        // IDs de template de mob ("mob_id"), NÃO ServerId
        public List<uint> AllowedMobIds { get; set; } = new List<uint>();

        public bool PickupCoins { get; set; } = true;
        public LootPickupMode LootMode { get; set; } = LootPickupMode.CoinsAndAllowedList;
        public List<uint> AllowedItemIds { get; set; } = new List<uint>();

        public int BuffIconScanTimeoutSeconds { get; set; } = 6;
        public List<BuffIconAssociation> BuffIconAssociations { get; set; } = new List<BuffIconAssociation>();

        // --- OUTROS CAMPOS GERAIS / ROTAS ---
        public float CollectRadius { get; set; } = 40f;
        public bool AutoLoot { get; set; } = true;
        public bool AutoBuff { get; set; } = true;

        public void Normalize()
        {
            if (SkillMacros == null)
                SkillMacros = new List<SkillMacroConfig>();

            foreach (var macro in SkillMacros)
            {
                if (macro == null) continue;
                macro.Name = (macro.Name ?? string.Empty).Trim();
                macro.SkillIds = (macro.SkillIds ?? new List<uint>())
                    .Where(id => id > 0u)
                    .Distinct()
                    .ToList();
            }

            SkillMacros = SkillMacros
                .Where(m => m != null && !string.IsNullOrWhiteSpace(m.Name))
                .ToList();

            AllowedMobIds = (AllowedMobIds ?? new List<uint>())
                .Where(id => id > 0u)
                .Distinct()
                .ToList();

            AllowedItemIds = (AllowedItemIds ?? new List<uint>())
                .Where(id => id > 0u)
                .Distinct()
                .ToList();

            var cleanAssocs = new List<BuffIconAssociation>();
            var seenSkills = new HashSet<uint>();
            var seenIcons = new HashSet<ushort>();

            foreach (var assoc in BuffIconAssociations ?? new List<BuffIconAssociation>())
            {
                if (assoc == null || assoc.SkillId == 0u || assoc.IconId == 0)
                    continue;

                if (seenSkills.Contains(assoc.SkillId) || seenIcons.Contains(assoc.IconId))
                    continue;

                seenSkills.Add(assoc.SkillId);
                seenIcons.Add(assoc.IconId);
                cleanAssocs.Add(new BuffIconAssociation
                {
                    SkillId = assoc.SkillId,
                    IconId = assoc.IconId
                });
            }

            BuffIconAssociations = cleanAssocs;

            if (StayRadius < 1f) StayRadius = 35f;
            if (FlyAltitude < 0) FlyAltitude = 0;
            if (FlyAltitude > 69) FlyAltitude = 69;
            if (BuffIconScanTimeoutSeconds < 1) BuffIconScanTimeoutSeconds = 3;
            if (BuffIconScanTimeoutSeconds > 30) BuffIconScanTimeoutSeconds = 30;
        }
    }

    public sealed class CharConfigManager
    {
        public const string CharsSubFolder = @"Config\Chars";

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public string CharsDirectory { get; }

        public CharConfigManager(string baseDirectory = null)
        {
            string root = string.IsNullOrWhiteSpace(baseDirectory)
                ? AppDomain.CurrentDomain.BaseDirectory
                : baseDirectory.Trim();

            CharsDirectory = Path.IsPathRooted(root)
                ? Path.Combine(root, CharsSubFolder)
                : Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, root, CharsSubFolder));
        }

        public static string SanitizeFileName(string playerName)
        {
            string clean = string.IsNullOrWhiteSpace(playerName) ? "default_char" : playerName.Trim();
            foreach (char invalid in Path.GetInvalidFileNameChars())
                clean = clean.Replace(invalid, '_');

            return string.IsNullOrWhiteSpace(clean) ? "default_char" : clean.Trim();
        }

        public string GetConfigFilePath(string playerName)
        {
            string fileName = SanitizeFileName(playerName) + ".json";
            return Path.Combine(CharsDirectory, fileName);
        }

        public CharBotConfig LoadOrCreate(PlayerCore player)
        {
            return LoadOrCreate(player?.Name, player?.Id ?? 0u);
        }

        public CharBotConfig LoadOrCreate(string playerName, uint playerId = 0u)
        {
            if (!Directory.Exists(CharsDirectory))
                Directory.CreateDirectory(CharsDirectory);

            string filePath = GetConfigFilePath(playerName);
            CharBotConfig cfg;

            if (File.Exists(filePath))
            {
                string json = File.ReadAllText(filePath);
                cfg = JsonSerializer.Deserialize<CharBotConfig>(json, JsonOptions) ?? new CharBotConfig();
            }
            else
            {
                cfg = new CharBotConfig();
            }

            if (string.IsNullOrWhiteSpace(cfg.PlayerName))
                cfg.PlayerName = string.IsNullOrWhiteSpace(playerName) ? "default_char" : playerName.Trim();

            if (playerId != 0u)
                cfg.PlayerId = playerId;

            cfg.Normalize();

            if (!File.Exists(filePath))
                Save(cfg);

            return cfg;
        }

        public void Save(CharBotConfig config)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            if (!Directory.Exists(CharsDirectory))
                Directory.CreateDirectory(CharsDirectory);

            config.Normalize();

            string filePath = GetConfigFilePath(config.PlayerName);
            string json = JsonSerializer.Serialize(config, JsonOptions);
            File.WriteAllText(filePath, json);
        }
    }
}