using Engine;
using Engine.Audio;
using GameEntitySystem;
using System.Collections.Generic;
using System.Linq;
using TemplatesDatabase;

namespace Game;

public class SubsystemWeather : Subsystem, IDrawable, IUpdateable
{
    public SubsystemGameInfo m_subsystemGameInfo;

    public SubsystemBlocksScanner m_subsystemBlocksScanner;

    public SubsystemParticles m_subsystemParticles;

    public SubsystemAudio m_subsystemAudio;

    public Random m_random = new Random();

    public Dictionary<GameWidget, Dictionary<Point2, PrecipitationShaftParticleSystem>> m_activeShafts = new Dictionary<GameWidget, Dictionary<Point2, PrecipitationShaftParticleSystem>>();

    public List<PrecipitationShaftParticleSystem> m_toRemove = new List<PrecipitationShaftParticleSystem>();

    public Dictionary<GameWidget, Vector2?> m_lastShaftsUpdatePositions = new Dictionary<GameWidget, Vector2?>();

    public float m_targetRainSoundVolume;

    public double m_precipitationStartTime;

    public double m_precipitationEndTime;

    public SubsystemSeasons m_subsystemSeasons;

    public float m_lightningIntensity;

    public const int m_rainSoundRadius = 7;//new 5->7

    public float m_rainVolumeFactor;

    public Sound m_rainSound;

    public float m_precipitationRampTime;//new↓

    public double m_fogStartTime;

    public double m_fogEndTime;

    public float m_fogRampTime;

    public int[] m_shuffledOrder;

    public float PrecipitationIntensity { get;  set; }
    public int FogSeed { get; set; }

    public float FogProgress { get; set; }

    public float FogIntensity { get; set; }
    //     天气参数:
    // m_targetRainSoundVolume: 目标雨声音量。
    // m_precipitationStartTime/m_precipitationEndTime: 降水开始和结束的时间。
    // m_precipitationRampTime: 降水的渐变时间（从开始到完全降水的过渡时间）。
    // m_lightningIntensity: 闪电强度。
    // m_fogStartTime/m_fogEndTime: 雾气开始和结束的时间。
    // m_fogRampTime: 雾气的渐变时间。
    //     雨声和渲染顺序:
    // m_rainSoundRadius: 雨声的影响半径。
    // m_rainVolumeFactor: 雨声的音量因子，用于计算音量。
    // m_rainSound: 雨声的音效对象。
    // m_shuffledOrder: 用于随机生成雪块的顺序。
    // m_drawOrders: 渲染顺序，值为 50。

    // PrecipitationIntensity: 降水强度（0 表示无降水，1 表示完全降水）。
    // FogSeed: 雾气的随机种子。
    // FogProgress: 雾气的进度（从生成到消散的过程）。
    // FogIntensity: 雾气的强度。

    public static int[] m_drawOrders = new int[1]
    {
        50
    };

    public SubsystemTerrain SubsystemTerrain
    {
        get;
        set;
    }

    public SubsystemSky SubsystemSky
    {
        get;
        set;
    }

    public SubsystemTime SubsystemTime
    {
        get;
        set;
    }

    public RainSplashParticleSystem RainSplashParticleSystem
    {
        get;
        set;
    }

    public SnowSplashParticleSystem SnowSplashParticleSystem
    {
        get;
        set;
    }

    public Color RainColor;//和2.4不同，但由于有mod接口所以不改


    public Color SnowColor;

    public bool IsPrecipitationStarted//new
    {
        //         功能:
        // 判断降水是否已经开始。
        // 如果当前时间在降水开始和结束时间之间（减去渐变时间），返回 true。
        get
        {
            if (m_subsystemGameInfo.TotalElapsedGameTime >= m_precipitationStartTime)
            {
                return m_subsystemGameInfo.TotalElapsedGameTime < m_precipitationEndTime - (double)m_precipitationRampTime;
            }
            return false;
        }
    }

    public bool IsFogStarted//new
    {
        //         功能:
        // 判断雾气是否已经开始。
        // 逻辑与降水类似。
        get
        {
            if (m_subsystemGameInfo.TotalElapsedGameTime >= m_fogStartTime)
            {
                return m_subsystemGameInfo.TotalElapsedGameTime < m_fogEndTime - (double)m_fogRampTime;
            }
            return false;
        }
    }


    public int[] DrawOrders => m_drawOrders;

    public UpdateOrder UpdateOrder => UpdateOrder.Default;

    public PrecipitationShaftInfo GetPrecipitationShaftInfo(int x, int z)
    {
        long shaftValue = SubsystemTerrain.Terrain.GetShaftValue(x, z);
        int seasonalTemperature = SubsystemTerrain.Terrain.GetSeasonalTemperature(shaftValue);
        int num = Terrain.ExtractTopHeight(shaftValue);
        PrecipitationShaftInfo result;
        if (IsPlaceFrozen(seasonalTemperature, num))
        {
            result = default(PrecipitationShaftInfo);//new 下方同理，2.4去掉了全球全局降水因素。
            result.Intensity = PrecipitationIntensity;
            result.Type = PrecipitationType.Snow;
            result.YLimit = num + 1;
            return result;
        }
        int seasonalHumidity = SubsystemTerrain.Terrain.GetSeasonalHumidity(shaftValue);
        if (seasonalTemperature <= 8 || seasonalHumidity >= 8)
        {
            result = default(PrecipitationShaftInfo);
            result.Intensity = PrecipitationIntensity;
            result.Type = PrecipitationType.Rain;
            result.YLimit = num + 1;
            return result;
        }
        result = default(PrecipitationShaftInfo);
        result.Intensity = 0f;
        result.Type = PrecipitationType.Rain;
        result.YLimit = num + 1;
        return result;
    }

    public void ManualLightingStrike(Vector3 position, Vector3 direction)
    {
        int num = Terrain.ToCell(position.X + direction.X * 32f);
        int num2 = Terrain.ToCell(position.Z + direction.Z * 32f);
        Vector3? vector = null;
        for (int i = 0; i < 300; i++)
        {
            int num3 = m_random.Int(-8, 8);
            int num4 = m_random.Int(-8, 8);
            int num5 = num + num3;
            int num6 = num2 + num4;
            int num7 = SubsystemTerrain.Terrain.CalculateTopmostCellHeight(num5, num6);
            if (!vector.HasValue || num7 > vector.Value.Y)
            {
                vector = new Vector3(num5, num7, num6);
            }
        }
        if (vector.HasValue)
        {
            SubsystemSky.MakeLightningStrike(vector.Value);
        }
    }
    //new↓
    public void ManualPrecipitationStart()
    {
        m_precipitationStartTime = m_subsystemGameInfo.TotalElapsedGameTime;
        m_precipitationEndTime = double.PositiveInfinity;
        m_precipitationRampTime = 1f;
    }

    public void ManualPrecipitationEnd()
    {
        m_precipitationRampTime = 1f;
        m_precipitationEndTime = m_subsystemGameInfo.TotalElapsedGameTime + (double)m_precipitationRampTime;
    }

    public void ManualFogStart()
    {
        
        m_fogStartTime = m_subsystemGameInfo.TotalElapsedGameTime;
        m_fogEndTime = double.PositiveInfinity;
        m_fogRampTime = 3f;
    }

    public void ManualFogEnd()
    {
        
        m_fogRampTime = 3f;
        m_fogEndTime = m_subsystemGameInfo.TotalElapsedGameTime + (double)m_fogRampTime;


    }

   
    public static int GetTemperatureAdjustmentAtHeight(int y)
    {
        return (int)MathUtils.Round((y > 64) ? (-0.0008f * MathUtils.Sqr(y - 64)) : (0.1f * (64 - y)));
    }

    public static bool IsPlaceFrozen(int temperature, int y)
    {
        return temperature + GetTemperatureAdjustmentAtHeight(y) <= 0;
    }

    public static bool ShaftHasSnowOnIce(int x, int z)
    {
        return MathUtils.Hash((uint)((x & 0xFFFF) | (z << 16))) > 429496729;
    }

    public void Draw(Camera camera, int drawOrder)
    {
        int num = (SettingsManager.VisibilityRange > 128) ? 9 : ((SettingsManager.VisibilityRange <= 64) ? 7 : 8);
        int num2 = num * num;
        Dictionary<Point2, PrecipitationShaftParticleSystem> activeShafts = GetActiveShafts(camera.GameWidget);
        byte b = (byte)(255f * MathUtils.Lerp(0.15f, 1f, SubsystemSky.SkyLightIntensity));
        RainColor = new Color(b, b, b);
        byte b2 = (byte)(255f * MathUtils.Lerp(0.15f, 1f, SubsystemSky.SkyLightIntensity));
        SnowColor = new Color(b2, b2, b2);
        var vector = new Vector2(camera.ViewPosition.X, camera.ViewPosition.Z);
        Point2 point = Terrain.ToCell(vector);
        m_lastShaftsUpdatePositions.TryGetValue(camera.GameWidget, out Vector2? value);
        ModsManager.HookAction("SetRainAndSnowColor", modloader => { return modloader.SetRainAndSnowColor(ref RainColor, ref SnowColor); });
        if (value.HasValue && !(Vector2.DistanceSquared(value.Value, vector) > 1f))
        {
            return;
        }
        m_lastShaftsUpdatePositions[camera.GameWidget] = vector;
        m_toRemove.Clear();
        foreach (PrecipitationShaftParticleSystem value2 in activeShafts.Values)
        {
            if (MathUtils.Sqr(value2.Point.X + 0.5f - vector.X) + MathUtils.Sqr(value2.Point.Y + 0.5f - vector.Y) > num2 + 1f)
            {
                m_toRemove.Add(value2);
            }
        }
        foreach (PrecipitationShaftParticleSystem item in m_toRemove)
        {
            if (m_subsystemParticles.ContainsParticleSystem(item))
            {
                m_subsystemParticles.RemoveParticleSystem(item);
            }
            activeShafts.Remove(item.Point);
        }
        for (int i = point.X - num; i <= point.X + num; i++)
        {
            for (int j = point.Y - num; j <= point.Y + num; j++)
            {
                if (MathUtils.Sqr(i + 0.5f - vector.X) + MathUtils.Sqr(j + 0.5f - vector.Y) <= num2)
                {
                    var point2 = new Point2(i, j);
                    if (!activeShafts.ContainsKey(point2))
                    {
                        var precipitationShaftParticleSystem = new PrecipitationShaftParticleSystem(camera.GameWidget, this, m_random, point2, GetPrecipitationShaftInfo(point2.X, point2.Y).Type);
                        m_subsystemParticles.AddParticleSystem(precipitationShaftParticleSystem);
                        activeShafts.Add(point2, precipitationShaftParticleSystem);
                    }
                }
            }
        }
    }
    
    public void UpdateFog(float dt)
    {
        
        if (m_subsystemGameInfo.TotalElapsedGameTime > m_fogEndTime)
        {
            //客户端禁用天气生成
            //客户端禁用天气生成
            if (NetWork.CommonLib.WorkType != (NetWork.WorkType.Client))//如果是客户端，不执行开启天气
            {
                float num = ((m_subsystemSeasons.Season == Season.Autumn || m_subsystemSeasons.Season == Season.Winter) ? 1.75f : 1f);
                if (m_fogEndTime == 0.0 && m_subsystemGameInfo.WorldSettings.StartingPositionMode == StartingPositionMode.Hard)
                {
                    m_fogStartTime = m_subsystemGameInfo.TotalElapsedGameTime + (double)(60f * m_random.Float(1f, 10f) / num);//1,10
                }
                else
                {
                    m_fogStartTime = m_subsystemGameInfo.TotalElapsedGameTime + (double)(60f * m_random.Float(10f, 40f) / num);//10,40
                }
                m_fogEndTime = m_fogStartTime + (double)(60f * m_random.Float(4f, 8f) * num);//4,8
                m_fogRampTime = m_random.Float(20f, 40f);
                FogProgress = 0f;

                Log.Information($"雾气信息: 开始时间={m_fogStartTime}, 结束={m_fogEndTime},当前时间={m_subsystemGameInfo.TotalElapsedGameTime}");

                NetWork.CommonLib.Net.QueuePackage(new NetWork.Packages.SubsystemWeatherPackage(m_fogStartTime, m_fogRampTime, m_fogEndTime));
            }
               
        }
        if(Time.PeriodicEvent(20.0,0.0))
        {
            Log.Information($"客户端雾气预报: 当前时间={m_subsystemGameInfo.TotalElapsedGameTime}");
        }
       
        FogSeed = MathUtils.Hash((int)MathUtils.Remainder(m_fogStartTime, 1000000.0));
            if (m_subsystemGameInfo.WorldSettings.AreWeatherEffectsEnabled)
            {
                if (IsFogStarted)
                {
                    FogIntensity = MathUtils.Saturate(FogIntensity + dt / m_fogRampTime);
                    FogProgress += dt / (float)(m_fogEndTime - m_fogStartTime);
                }
                else
                {
                    FogIntensity = MathUtils.Saturate(FogIntensity - dt / m_fogRampTime);
                }
            }
            else
            {
                FogIntensity = 0f;
            }
            //NetWork.CommonLib.Net.QueuePackage(new NetWork.Packages.SubsystemWeatherPackage(FogIntensity,FogProgress));
        
    }
    //↑new
    public void Update(float dt)
    {
        
        if (m_subsystemGameInfo.TotalElapsedGameTime > m_precipitationEndTime)
        {
            //客户端禁用天气生成
            if (NetWork.CommonLib.WorkType != NetWork.WorkType.Client)
            {
                if (m_precipitationEndTime == 0.0)
                {
                    if (m_subsystemGameInfo.WorldSettings.StartingPositionMode == StartingPositionMode.Hard)
                    {
                        m_precipitationStartTime = m_subsystemGameInfo.TotalElapsedGameTime + 60f * m_random.Float(2f, 3f);
                        m_lightningIntensity = m_random.Float(0.5f, 1f);
                    }
                    else
                    {
                        m_precipitationStartTime = m_subsystemGameInfo.TotalElapsedGameTime + 60f * m_random.Float(3f, 6f);
                        m_lightningIntensity = m_random.Float(0.33f, 0.66f);
                    }
                }
                else
                {
                    m_precipitationStartTime = m_subsystemGameInfo.TotalElapsedGameTime + 60f * m_random.Float(5f, 45f);
                    m_lightningIntensity = (m_random.Float(0f, 1f) < 0.5f) ? m_random.Float(0.33f, 1f) : 0f;
                }
                m_precipitationEndTime = m_precipitationStartTime + 60f * m_random.Float(3f, 6f);
                NetWork.CommonLib.Net.QueuePackage(new NetWork.Packages.SubsystemWeatherPackage(m_precipitationStartTime,m_precipitationEndTime,m_lightningIntensity));
            }
        }
        float num = (float)MathUtils.Max(0.0, MathUtils.Min(m_subsystemGameInfo.TotalElapsedGameTime - m_precipitationStartTime, m_precipitationEndTime - m_subsystemGameInfo.TotalElapsedGameTime));
        PrecipitationIntensity = m_subsystemGameInfo.WorldSettings.AreWeatherEffectsEnabled ? MathUtils.Saturate(num * 0.04f) : 0f;
        if (PrecipitationIntensity == 1f && SubsystemTime.PeriodicGameTimeEvent(1.0, 0.0))
        {
            TerrainChunk[] allocatedChunks = SubsystemTerrain.Terrain.AllocatedChunks;
            for (int i = 0; i < allocatedChunks.Length; i++)
            {
                TerrainChunk terrainChunk = allocatedChunks[m_random.Int(0, allocatedChunks.Length - 1)];
                if (terrainChunk.State < TerrainChunkState.InvalidVertices1 || !m_random.Bool(m_lightningIntensity * 0.0002f))
                {
                    continue;
                }
                int num2 = terrainChunk.Origin.X + m_random.Int(0, 15);
                int num3 = terrainChunk.Origin.Y + m_random.Int(0, 15);
                Vector3? vector = null;
                for (int j = num2 - 8; j < num2 + 8; j++)
                {
                    for (int k = num3 - 8; k < num3 + 8; k++)
                    {
                        int topHeight = SubsystemTerrain.Terrain.GetTopHeight(j, k);
                        if (!vector.HasValue || topHeight > vector.Value.Y)
                        {
                            vector = new Vector3(j, topHeight, k);
                        }
                    }
                }
                if (vector.HasValue)
                {
                    SubsystemSky.MakeLightningStrike(vector.Value);
                    return;
                }
            }
        }
        if (Time.PeriodicEvent(0.5, 0.0))
        {
            float num4 = 0f;
            if (PrecipitationIntensity > 0f)
            {
                float num5 = 0f;
                foreach (Vector3 listenerPosition in m_subsystemAudio.ListenerPositions)
                {
                    int num6 = Terrain.ToCell(listenerPosition.X) - 5;
                    int num7 = Terrain.ToCell(listenerPosition.Z) - 5;
                    int num8 = Terrain.ToCell(listenerPosition.X) + 5;
                    int num9 = Terrain.ToCell(listenerPosition.Z) + 5;
                    Vector3 vector2 = default;
                    for (int l = num6; l <= num8; l++)
                    {
                        for (int m = num7; m <= num9; m++)
                        {
                            PrecipitationShaftInfo precipitationShaftInfo = GetPrecipitationShaftInfo(l, m);
                            if (precipitationShaftInfo.Type == PrecipitationType.Rain && precipitationShaftInfo.Intensity > 0f)
                            {
                                vector2.X = l + 0.5f;
                                vector2.Y = MathUtils.Max(precipitationShaftInfo.YLimit, listenerPosition.Y);
                                vector2.Z = m + 0.5f;
                                float num10 = vector2.X - listenerPosition.X;
                                float num11 = 8f * (vector2.Y - listenerPosition.Y);
                                float num12 = vector2.Z - listenerPosition.Z;
                                float distance = MathUtils.Sqrt(num10 * num10 + num11 * num11 + num12 * num12);
                                num5 += m_subsystemAudio.CalculateVolume(distance, 1.5f) * precipitationShaftInfo.Intensity;
                            }
                        }
                    }
                }
                num4 = MathUtils.Max(num4, num5);
            }
            m_targetRainSoundVolume = MathUtils.Saturate(1.5f * num4 / m_rainVolumeFactor);
        }
        m_rainSound.Volume = MathUtils.Saturate(MathUtils.Lerp(m_rainSound.Volume, SettingsManager.SoundsVolume * m_targetRainSoundVolume, 5f * dt));
        if (m_rainSound.Volume > AudioManager.MinAudibleVolume)
        {
            m_rainSound.Play();
        }
        else
        {
            m_rainSound.Pause();
        }
        
            UpdateFog(dt);
        
       
    }

    public override void Load(ValuesDictionary valuesDictionary)
    {
        m_subsystemGameInfo = Project.FindSubsystem<SubsystemGameInfo>(throwOnError: true);
        SubsystemTerrain = Project.FindSubsystem<SubsystemTerrain>(throwOnError: true);
        m_subsystemBlocksScanner = Project.FindSubsystem<SubsystemBlocksScanner>(throwOnError: true);
        SubsystemSky = Project.FindSubsystem<SubsystemSky>(throwOnError: true);
        m_subsystemParticles = Project.FindSubsystem<SubsystemParticles>(throwOnError: true);
        SubsystemTime = Project.FindSubsystem<SubsystemTime>(throwOnError: true);
        m_subsystemAudio = Project.FindSubsystem<SubsystemAudio>(throwOnError: true);
        m_precipitationStartTime = valuesDictionary.GetValue<double>("WeatherStartTime");
        m_precipitationEndTime = valuesDictionary.GetValue<double>("WeatherEndTime");
        m_lightningIntensity = valuesDictionary.GetValue<float>("LightningIntensity");
        m_subsystemSeasons = base.Project.FindSubsystem<SubsystemSeasons>(throwOnError: true);
        m_precipitationRampTime = valuesDictionary.GetValue("WeatherRampTime", 25f);//new2.4
        m_fogStartTime = valuesDictionary.GetValue<double>("FogStartTime");
        m_fogEndTime = valuesDictionary.GetValue<double>("FogEndTime");
        m_fogRampTime = valuesDictionary.GetValue("FogRampTime", 25f);
        FogIntensity = valuesDictionary.GetValue("FogIntensity", 0f);
        FogProgress = valuesDictionary.GetValue("FogProgress", 0f);

        m_rainSound = m_subsystemAudio.CreateSound("Audio/Rain");
        m_rainSound.IsLooped = true;
        m_rainSound.Volume = 0f;
        RainSplashParticleSystem = new RainSplashParticleSystem();
        m_subsystemParticles.AddParticleSystem(RainSplashParticleSystem);
        SnowSplashParticleSystem = new SnowSplashParticleSystem();
        m_subsystemParticles.AddParticleSystem(SnowSplashParticleSystem);
        PrecipitationIntensity = valuesDictionary.GetValue("PrecipitationIntensity", 0f);//new2.4
        m_rainVolumeFactor = 0f;
        for (int i = -7; i <= 7; i++)
        {
            for (int j = -7; j <= 7; j++)
            {
                float distance = MathUtils.Sqrt(i * i + j * j);
                m_rainVolumeFactor += m_subsystemAudio.CalculateVolume(distance, 1f);
            }
        }
        m_subsystemBlocksScanner.ScanningChunkCompleted += delegate(TerrainChunk chunk)
        {
            if (m_subsystemGameInfo.WorldSettings.EnvironmentBehaviorMode == EnvironmentBehaviorMode.Living)
            {
                FreezeThawAndDepositSnow(chunk, 0.66f, 0.66f, forceDepositSnow: false);//new,冻结方法有更新
            }
        };
        SubsystemTerrain.TerrainUpdater.ChunkInitialized += delegate (TerrainChunk chunk)//new
        {
            if (m_subsystemGameInfo.WorldSettings.EnvironmentBehaviorMode == EnvironmentBehaviorMode.Living)
            {
                FreezeThawAndDepositSnow(chunk, 1f, 1f, m_subsystemGameInfo.WorldSettings.AreWeatherEffectsEnabled);
                FreezeThawAndDepositSnow(chunk, 0.66f, 0.66f, m_subsystemGameInfo.WorldSettings.AreWeatherEffectsEnabled);
            }
        };
    }

    public override void Save(ValuesDictionary valuesDictionary)
    {
        valuesDictionary.SetValue("WeatherStartTime", m_precipitationStartTime);
        valuesDictionary.SetValue("WeatherEndTime", m_precipitationEndTime);
        valuesDictionary.SetValue("LightningIntensity", m_lightningIntensity);
        valuesDictionary.SetValue("WeatherIntensity", PrecipitationIntensity);//new
        valuesDictionary.SetValue("WeatherRampTime", m_precipitationRampTime);
        valuesDictionary.SetValue("FogStartTime", m_fogStartTime);
        valuesDictionary.SetValue("FogEndTime", m_fogEndTime);
        valuesDictionary.SetValue("FogRampTime", m_fogRampTime);
        valuesDictionary.SetValue("FogIntensity", FogIntensity);
        valuesDictionary.SetValue("FogProgress", FogProgress);
    }

    public Dictionary<Point2, PrecipitationShaftParticleSystem> GetActiveShafts(GameWidget gameWidget)
    {
        if (!m_activeShafts.TryGetValue(gameWidget, out Dictionary<Point2, PrecipitationShaftParticleSystem> value))
        {
            value = new Dictionary<Point2, PrecipitationShaftParticleSystem>();
            m_activeShafts.Add(gameWidget, value);
        }
        return value;
    }

    public void FreezeThawAndDepositSnow(TerrainChunk chunk, float freezeProbability, float thawProbability, bool forceDepositSnow)
    {
        if (m_shuffledOrder == null)
        {
            m_shuffledOrder = Enumerable.Range(0, 256).ToArray();
        }
        m_shuffledOrder.RandomShuffle((int i) => m_random.Int(i));
        Terrain terrain = SubsystemTerrain.Terrain;
        for (int j = 0; j < m_shuffledOrder.Length; j++)
        {
            int num = m_shuffledOrder[j] & 0xF;
            int num2 = m_shuffledOrder[j] >> 4;
            int num3 = chunk.GetTopHeightFast(num, num2);
            int cellValueFast = chunk.GetCellValueFast(num, num3, num2);
            int num4 = Terrain.ExtractContents(cellValueFast);
            int num5 = chunk.Origin.X + num;
            int num6 = num3;
            int num7 = chunk.Origin.Y + num2;
            PrecipitationShaftInfo precipitationShaftInfo = GetPrecipitationShaftInfo(num5, num7);
            if (precipitationShaftInfo.Type == PrecipitationType.Snow)
            {
                if (!m_random.Bool(freezeProbability))
                {
                    continue;
                }
                if (num4 == 18 && SubsystemTerrain.TerrainContentsGenerator.CalculateOceanShoreDistance(num5, num7) > -35f)
                {
                    int cellContents = terrain.GetCellContents(num5 + 1, num6, num7);
                    int cellContents2 = terrain.GetCellContents(num5 - 1, num6, num7);
                    int cellContents3 = terrain.GetCellContents(num5, num6, num7 - 1);
                    int cellContents4 = terrain.GetCellContents(num5, num6, num7 + 1);
                    bool num8 = BlocksManager.FluidBlocks[cellContents] == null && cellContents != 0;
                    bool flag = BlocksManager.FluidBlocks[cellContents2] == null && cellContents2 != 0;
                    bool flag2 = BlocksManager.FluidBlocks[cellContents3] == null && cellContents3 != 0;
                    bool flag3 = BlocksManager.FluidBlocks[cellContents4] == null && cellContents4 != 0;
                    if (num8 || flag || flag2 || flag3)
                    {
                        SubsystemTerrain.ChangeCell(num5, num6, num7, Terrain.MakeBlockValue(62));
                    }
                }
                else
                {
                    if ((!forceDepositSnow && !(precipitationShaftInfo.Intensity > 0.5f)) || num6 + 1 >= 255)
                    {
                        continue;
                    }
                    if (SubsystemSnowBlockBehavior.CanSupportSnow(cellValueFast))
                    {
                        if (num4 != 62 || ShaftHasSnowOnIce(num5, num7))
                        {
                            SubsystemTerrain.ChangeCell(num5, num6 + 1, num7, Terrain.MakeBlockValue(61));
                        }
                    }
                    else if (SubsystemSnowBlockBehavior.CanBeReplacedBySnow(cellValueFast))//new 新方法，关联到了落叶方块
                    {
                        SubsystemTerrain.ChangeCell(num5, num6, num7, Terrain.MakeBlockValue(61));
                    }
                }
            }
            else
            {
                if (!m_random.Bool(thawProbability))
                {
                    continue;
                }
                for (; num6 > 0; num3--, num6--, cellValueFast = chunk.GetCellValueFast(num, num3, num2), num4 = Terrain.ExtractContents(cellValueFast))
                {
                    switch (num4)
                    {
                        case 61:
                            SubsystemTerrain.DestroyCell(0, num5, num6, num7, 0, noDrop: true, noParticleSystem: true);
                            continue;
                        case 62:
                            SubsystemTerrain.DestroyCell(0, num5, num6, num7, 0, noDrop: false, noParticleSystem: true);
                            continue;
                    }
                    break;
                }
            }
        }
    }
}
