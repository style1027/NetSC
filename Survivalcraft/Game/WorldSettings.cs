using Engine;
using System.Xml;
using TemplatesDatabase;

namespace Game
{
    public class WorldSettings
    {
        public string Name = string.Empty;

        public string OriginalSerializationVersion = string.Empty;

        public string Seed = string.Empty;

        public GameMode GameMode = GameMode.Survival;

        public EnvironmentBehaviorMode EnvironmentBehaviorMode;

        public TimeOfDayMode TimeOfDayMode;

        public bool AreSeasonsChanging = true;

        public float YearDays = 24f;

        public float TimeOfYear = SubsystemSeasons.MidSummer;

        public ushort MaxOnlinePlayerCount = 20;

        public StartingPositionMode StartingPositionMode;

        public bool AreWeatherEffectsEnabled = true;

        public bool IsAdventureRespawnAllowed = true;

        public bool AreAdventureSurvivalMechanicsEnabled = true;

        public bool AreSupernaturalCreaturesEnabled = true;

        public bool IsFriendlyFireEnabled = true;

        public bool IsNeedCommunityLogin = false;

        public TerrainGenerationMode TerrainGenerationMode;

        public Vector2 IslandSize = new Vector2(400f, 400f);

        public float BiomeSize = 1f;

        public int TerrainLevel = 64;

        public float ShoreRoughness = 0.5f;

        public int TerrainBlockIndex = 8;

        public int TerrainOceanBlockIndex = 18;

        public float TemperatureOffset;

        public float HumidityOffset;

        public int SeaLevelOffset;

        public string Password = string.Empty;

        public string BlocksTextureName = string.Empty;

        public bool RunServer = false;

        public WorldPalette Palette = new WorldPalette();

        public float DaySpeed = 1.0f;

        public float RecoverFator = 1.0f;

        public string DisableBlocks = string.Empty;

        public string KeywordBlocking = string.Empty;

        public bool RandomSpawnPosition;

        public void ResetOptionsForNonCreativeMode()
        {
            if (TerrainGenerationMode == TerrainGenerationMode.FlatContinent)
            {
                TerrainGenerationMode = TerrainGenerationMode.Continent;
            }
            if (TerrainGenerationMode == TerrainGenerationMode.FlatIsland)
            {
                TerrainGenerationMode = TerrainGenerationMode.Island;
            }
            EnvironmentBehaviorMode = EnvironmentBehaviorMode.Living;
            TimeOfDayMode = TimeOfDayMode.Changing;
            AreWeatherEffectsEnabled = true;
            IsAdventureRespawnAllowed = true;
            AreAdventureSurvivalMechanicsEnabled = true;
            TerrainLevel = 64;
            ShoreRoughness = 0.5f;
            TerrainBlockIndex = 8;
        }

        public void ResetOptionsForNonCreativeMode(WorldSettings originalWorldSettings)
        {
            if (TerrainGenerationMode == TerrainGenerationMode.FlatContinent)
            {
                TerrainGenerationMode = TerrainGenerationMode.Continent;
            }
            if (TerrainGenerationMode == TerrainGenerationMode.FlatIsland)
            {
                TerrainGenerationMode = TerrainGenerationMode.Island;
            }
            EnvironmentBehaviorMode = EnvironmentBehaviorMode.Living;
            TimeOfDayMode = TimeOfDayMode.Changing;
            AreWeatherEffectsEnabled = true;
            IsAdventureRespawnAllowed = true;
            AreAdventureSurvivalMechanicsEnabled = true;
            TerrainLevel = 64;
            ShoreRoughness = 0.5f;
            TerrainBlockIndex = 8;
            if (originalWorldSettings != null)
            {
                AreSeasonsChanging = originalWorldSettings.AreSeasonsChanging;
                YearDays = originalWorldSettings.YearDays;
                TimeOfYear = originalWorldSettings.TimeOfYear;
            }
        }

        public void Load(ValuesDictionary valuesDictionary)
        {
            Name = valuesDictionary.GetValue<string>("WorldName");
            OriginalSerializationVersion = valuesDictionary.GetValue("OriginalSerializationVersion", string.Empty);
            Seed = valuesDictionary.GetValue("WorldSeedString", string.Empty);
            GameMode = valuesDictionary.GetValue("GameMode", GameMode.Challenging);
            EnvironmentBehaviorMode = valuesDictionary.GetValue("EnvironmentBehaviorMode", EnvironmentBehaviorMode.Living);
            TimeOfDayMode = valuesDictionary.GetValue("TimeOfDayMode", TimeOfDayMode.Changing);
            AreSeasonsChanging = valuesDictionary.GetValue("AreSeasonsChanging", defaultValue: true);
            YearDays = valuesDictionary.GetValue("YearDays", 24f);
            TimeOfYear = valuesDictionary.GetValue("TimeOfYear", SubsystemSeasons.MidSummer);
            StartingPositionMode = valuesDictionary.GetValue("StartingPositionMode", StartingPositionMode.Easy);
            AreWeatherEffectsEnabled = valuesDictionary.GetValue("AreWeatherEffectsEnabled", defaultValue: true);
            IsAdventureRespawnAllowed = valuesDictionary.GetValue("IsAdventureRespawnAllowed", defaultValue: true);
            AreAdventureSurvivalMechanicsEnabled = valuesDictionary.GetValue("AreAdventureSurvivalMechanicsEnabled", defaultValue: true);
            AreSupernaturalCreaturesEnabled = valuesDictionary.GetValue("AreSupernaturalCreaturesEnabled", defaultValue: true);
            IsFriendlyFireEnabled = valuesDictionary.GetValue("IsFriendlyFireEnabled", defaultValue: true);
            TerrainGenerationMode = valuesDictionary.GetValue("TerrainGenerationMode", TerrainGenerationMode.Continent);
            IslandSize = valuesDictionary.GetValue("IslandSize", new Vector2(200f, 200f));
            TerrainLevel = valuesDictionary.GetValue("TerrainLevel", 64);
            Password = valuesDictionary.GetValue("Password", string.Empty);
            ShoreRoughness = valuesDictionary.GetValue("ShoreRoughness", 0f);
            KeywordBlocking = valuesDictionary.GetValue("KeywordBlocking", string.Empty);
            KeywordBlocking = XmlConvert.DecodeName(KeywordBlocking);
            DaySpeed = valuesDictionary.GetValue("DaySpeed", 1f);
            RecoverFator = valuesDictionary.GetValue("RecoverFator", 1f);
            TerrainBlockIndex = valuesDictionary.GetValue("TerrainBlockIndex", 8);
            TerrainOceanBlockIndex = valuesDictionary.GetValue("TerrainOceanBlockIndex", 18);
            TemperatureOffset = valuesDictionary.GetValue("TemperatureOffset", 0f);
            HumidityOffset = valuesDictionary.GetValue("HumidityOffset", 0f);
            SeaLevelOffset = valuesDictionary.GetValue("SeaLevelOffset", 0);
            BiomeSize = valuesDictionary.GetValue("BiomeSize", 1f);
            RunServer = valuesDictionary.GetValue("RunServer", false);
            IsNeedCommunityLogin = valuesDictionary.GetValue("IsNeedCommunityLogin", true);
            MaxOnlinePlayerCount = valuesDictionary.GetValue("MaxOnlinePlayerCount", MaxOnlinePlayerCount);
            BlocksTextureName = valuesDictionary.GetValue("BlockTextureName", string.Empty);
            DisableBlocks = valuesDictionary.GetValue("DisableBlocks", DisableBlocks);
            Palette = new WorldPalette(valuesDictionary.GetValue("Palette", new ValuesDictionary()));
            RandomSpawnPosition = valuesDictionary.GetValue("RandomSpawnPosition", RandomSpawnPosition);
        }
        public bool IsBlockDiable(int v)
        {
            string[] arr = DisableBlocks.Split(new char[] { ';' });
            foreach (var item in arr)
            {
                if (string.IsNullOrEmpty(item))
                {
                    continue;
                }
                CraftingRecipesManager.DecodeIngredient(item, out string craftId, out int? Data);
                var blocks = BlocksManager.FindBlocksByCraftingId(craftId);
                foreach (var b in blocks)
                {
                    int vv = Terrain.MakeBlockValue(b.BlockIndex, 0, Data.HasValue ? Data.Value : 0);
                    if (v == vv) return true;
                }
            }
            return false;
        }
        public void Save(ValuesDictionary valuesDictionary, bool liveModifiableParametersOnly)
        {
            valuesDictionary.SetValue("WorldName", Name);
            valuesDictionary.SetValue("OriginalSerializationVersion", OriginalSerializationVersion);
            valuesDictionary.SetValue("GameMode", GameMode);
            valuesDictionary.SetValue("EnvironmentBehaviorMode", EnvironmentBehaviorMode);
            valuesDictionary.SetValue("TimeOfDayMode", TimeOfDayMode);
            valuesDictionary.SetValue("AreSeasonsChanging", AreSeasonsChanging);
            valuesDictionary.SetValue("YearDays", YearDays);
            valuesDictionary.SetValue("TimeOfYear", TimeOfYear);
            valuesDictionary.SetValue("RecoverFator", RecoverFator);
            valuesDictionary.SetValue("DaySpeed", DaySpeed);
            valuesDictionary.SetValue("AreWeatherEffectsEnabled", AreWeatherEffectsEnabled);
            valuesDictionary.SetValue("IsAdventureRespawnAllowed", IsAdventureRespawnAllowed);
            valuesDictionary.SetValue("AreAdventureSurvivalMechanicsEnabled", AreAdventureSurvivalMechanicsEnabled);
            valuesDictionary.SetValue("AreSupernaturalCreaturesEnabled", AreSupernaturalCreaturesEnabled);
            valuesDictionary.SetValue("IsFriendlyFireEnabled", IsFriendlyFireEnabled);
            valuesDictionary.SetValue("Password", Password);
            valuesDictionary.SetValue("RunServer", RunServer);
            valuesDictionary.SetValue("KeywordBlocking", XmlConvert.EncodeName(KeywordBlocking));
            valuesDictionary.SetValue("IsNeedCommunityLogin", IsNeedCommunityLogin);
            if (!liveModifiableParametersOnly)
            {
                valuesDictionary.SetValue("WorldSeedString", Seed);
                valuesDictionary.SetValue("TerrainGenerationMode", TerrainGenerationMode);
                valuesDictionary.SetValue("IslandSize", IslandSize);
                valuesDictionary.SetValue("TerrainLevel", TerrainLevel);
                valuesDictionary.SetValue("ShoreRoughness", ShoreRoughness);
                valuesDictionary.SetValue("TerrainBlockIndex", TerrainBlockIndex);
                valuesDictionary.SetValue("TerrainOceanBlockIndex", TerrainOceanBlockIndex);
                valuesDictionary.SetValue("TemperatureOffset", TemperatureOffset);
                valuesDictionary.SetValue("HumidityOffset", HumidityOffset);
                valuesDictionary.SetValue("SeaLevelOffset", SeaLevelOffset);
                valuesDictionary.SetValue("BiomeSize", BiomeSize);
                valuesDictionary.SetValue("StartingPositionMode", StartingPositionMode);
            }
            valuesDictionary.SetValue("BlockTextureName", BlocksTextureName);
            valuesDictionary.SetValue("Palette", Palette.Save());
            valuesDictionary.SetValue("MaxOnlinePlayerCount", MaxOnlinePlayerCount);
            valuesDictionary.SetValue("DisableBlocks", DisableBlocks);
            valuesDictionary.SetValue("RandomSpawnPosition", RandomSpawnPosition);
        }
    }
}
