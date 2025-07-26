using Engine;
using Engine.Serialization;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using XmlUtilities;
using System.Collections.Generic;
using Engine.Audio;
using Microsoft.Win32;

namespace Game
{
    public static class SettingsManager
    {
        public static float m_soundsVolume;

        public static float m_musicVolume;

        public static float m_brightness;

        public static ResolutionMode m_resolutionMode;

        public static WindowMode m_windowMode;

        public static Point2 m_resizableWindowPosition;

        public static Point2 m_resizableWindowSize;

        public static bool UsePrimaryMemoryBank { get; set; }

        public static bool AllowInitialIntro { get; set; }

        public static int ServerPort { get; set; }

        public static int BroadcastPort { get; set; }


        public static bool DeleteWorldNeedToText { get; set; }

        // 添加字段记录上次修改时间
        private static DateTime LastAccessTokenChangeTime = DateTime.MinValue;

        // 添加字段用于保存冷却时间到配置文件
        private const string LastAccessTokenChangeTimeKey = "LastAccessTokenChangeTime";

        // 添加一个方法来设置 OnlineAccessToken，包含冷却时间检查
        public static void SetOnlineAccessToken(string newToken)
        {
            if (LastAccessTokenChangeTime == DateTime.MinValue || (DateTime.Now - LastAccessTokenChangeTime).TotalMinutes >= 10)
            {
                OnlineAccessToken = newToken;
                LastAccessTokenChangeTime = DateTime.Now; // 更新上次修改时间
                SaveSettings(); // 保存设置到文件
            }
            else
            {
                throw new InvalidOperationException("您需要等待10分钟后才能再次修改ID。");
            }
        }

        public static float SoundsVolume
        {
            get
            {
                return m_soundsVolume;
            }
            set
            {
                m_soundsVolume = MathUtils.Saturate(value);
            }
        }

        public static float MusicVolume
        {
            get
            {
                return m_musicVolume;
            }
            set
            {
                m_musicVolume = MathUtils.Saturate(value);
            }
        }

        public static int VisibilityRange
        {
            get;
            set;
        }

        public static bool UseVr
        {
            get;
            set;
        }

        public static float UIScale { get; set; }

        public static ResolutionMode ResolutionMode
        {
            get
            {
                return m_resolutionMode;
            }
            set
            {
                if (value != m_resolutionMode)
                {
                    m_resolutionMode = value;
                    SettingChanged?.Invoke("ResolutionMode");
                }
            }
        }

        public static float ViewAngle
        {
            get;
            set;
        }

        public static SkyRenderingMode SkyRenderingMode
        {
            get;
            set;
        }

        public static bool TerrainMipmapsEnabled
        {
            get;
            set;
        }

        public static bool ObjectsShadowsEnabled
        {
            get;
            set;
        }

        public static float Brightness
        {
            get
            {
                return m_brightness;
            }
            set
            {
                value = MathUtils.Clamp(value, 0f, 1f);
                if (value != m_brightness)
                {
                    m_brightness = value;
                    SettingChanged?.Invoke("Brightness");
                }
            }
        }

        public static int PresentationInterval
        {
            get;
            set;
        }

        public static bool ShowGuiInScreenshots
        {
            get;
            set;
        }

        public static bool ShowLogoInScreenshots
        {
            get;
            set;
        }

        public static ScreenshotSize ScreenshotSize
        {
            get;
            set;
        }

        public static WindowMode WindowMode
        {
            get
            {
                return m_windowMode;
            }
            set
            {
                if (value != m_windowMode)
                {
                    if (value == WindowMode.Borderless)
                    {
                        m_resizableWindowSize = Window.Size;
                        Window.Position = Point2.Zero;
                        Window.Size = Window.ScreenSize;
                    }
                    else if (value == WindowMode.Resizable)
                    {
                        Window.Position = m_resizableWindowPosition;
                        Window.Size = m_resizableWindowSize;
                    }
                    Window.WindowMode = value;
                    m_windowMode = value;
                }
            }
        }

        public static GuiSize GuiSize
        {
            get;
            set;
        }

        public static bool HideMoveLookPads
        {
            get;
            set;
        }

        public static string BlocksTextureFileName
        {
            get;
            set;
        }

        public static MoveControlMode MoveControlMode
        {
            get;
            set;
        }

        public static LookControlMode LookControlMode
        {
            get;
            set;
        }

        public static bool LeftHandedLayout
        {
            get;
            set;
        }

        public static bool FlipVerticalAxis
        {
            get;
            set;
        }

        public static float MoveSensitivity
        {
            get;
            set;
        }

        public static float LookSensitivity
        {
            get;
            set;
        }

        public static float GamepadDeadZone
        {
            get;
            set;
        }

        public static float GamepadCursorSpeed
        {
            get;
            set;
        }

        public static float CreativeDigTime
        {
            get;
            set;
        }

        public static float CreativeReach
        {
            get;
            set;
        }

        public static float MinimumHoldDuration
        {
            get;
            set;
        }

        public static float MinimumDragDistance
        {
            get;
            set;
        }

        public static bool AutoJump
        {
            get;
            set;
        }

        public static bool HorizontalCreativeFlight
        {
            get;
            set;
        }

        public static string DropboxAccessToken
        {
            get;
            set;
        }

        public static string MotdUpdateUrl
        {
            get;
            set;
        }

        public static string MotdUpdateCheckUrl
        {
            get;
            set;
        }
        public static string CommunityAccessUser
        {
            get;
            set;
        }
        public static string OnlineAccessToken
        {
            get;
            set;
        }

        public static string CommunityAccessToken
        {
            get;
            set;
        }

        public static bool MotdUseBackupUrl
        {
            get;
            set;
        }

        public static double MotdUpdatePeriodHours
        {
            get;
            set;
        }

        public static DateTime MotdLastUpdateTime
        {
            get;
            set;
        }

        public static string MotdLastDownloadedData
        {
            get;
            set;
        }

        public static string UserId
        {
            get;
            set;
        }

        public static string LastLaunchedVersion
        {
            get;
            set;
        }

        public static CommunityContentMode CommunityContentMode
        {
            get;
            set;
        }

        public static bool MultithreadedTerrainUpdate
        {
            get;
            set;
        }

        public static bool UseReducedZRange
        {
            get;
            set;
        }

        public static bool EnableMod
        {
            get;
            set;
        }

        public static bool AllowLanConnection
        {
            get;
            set;
        }

        public static bool IsRoomCreated
        {
            get;
            set;
        }

        public static int IsolatedStorageMigrationCounter
        {
            get;
            set;
        }

        public static bool DisplayFpsCounter
        {
            get;
            set;
        }

        public static bool DisplayFpsRibbon
        {
            get;
            set;
        }

        public static bool DisplayLogOnScreen
        {
            get;
            set;
        }

        public static bool DisplayLogInConsole
        {
            get;
            set;
        }

        public static int NewYearCelebrationLastYear
        {
            get;
            set;
        }

        public static ScreenLayout ScreenLayout1
        {
            get;
            set;
        }

        public static ScreenLayout ScreenLayout2
        {
            get;
            set;
        }

        public static ScreenLayout ScreenLayout3
        {
            get;
            set;
        }

        public static ScreenLayout ScreenLayout4
        {
            get;
            set;
        }

        public static bool UpsideDownLayout
        {
            get;
            set;
        }

        public static bool FullScreenMode
        {
            get
            {
                return Window.WindowMode == WindowMode.Fullscreen;
            }
            set
            {
                Window.WindowMode = value ? WindowMode.Fullscreen : WindowMode.Resizable;
            }
        }

        public static bool DisplayLog
        {
            get;
            set;
        }

        public static string BulletinTime
        {
            get;
            set;
        }

        public static string ScpboxUserInfo
        {
            get;
            set;
        }

        public static string CommunityNickName
        {
            get;
            set;
        }

        // 新账号系统字段，与老系统分离
        public static string NewAuthUser
        {
            get;
            set;
        }

        public static string NewAuthToken
        {
            get;
            set;
        }

        public static string NewAuthNickName
        {
            get;
            set;
        }

        public static string NewAuthLoginTime
        {
            get;
            set;
        }
        /** 生物数量配置 **/
        public static int Creature_TotalLimit
        {
            get;
            set;
        }
        public static int Creature_AreaLimit
        {
            get;
            set;
        }
        public static int Creature_MaxPlayerAreaLimit
        {
            get;
            set;
        }
        public static int Creature_MaxPointLimit
        {
            get;
            set;
        }
        public static int Creature_AreaRadius
        {
            get;
            set;
        }
        public static int Creature_TotalLimitConstant
        {
            get;
            set;
        }

        public static int Creature_AreaLimitConstant
        {
            get;
            set;
        }

        public static int Creature_AreaRadiusConstant
        {
            get;
            set;
        }

        public static float Creature_SpawnIntervalTime
        {
            get;
            set;
        }

        public static float Creature_ConstantSpawnIntervalTime
        {
            get;
            set;
        }

        public static int Server_ChunkCountSendPer
        {
            get;
            set;
        }

        public static bool AutoGarbageCollect
        {
            get;
            set;
        }
        /// <summary>
        /// 告示牌通电是否广播所有玩家
        /// </summary>
        public static bool GlobalSignBlockAlert
        {
            get;
            set;
        }

        public static bool UseAudioCrack
        {
            get => Mixer.UseAudioCrack;
            set
            {
                Mixer.UseAudioCrack = value;
            }
        }

        public static string LiteNetLibLogLevel { get; set; }

        public static event Action<string> SettingChanged;

        public static string WillEnterServer
        {
            get;
            set;
        }

        public static string WillEnterServerPwd
        {
            get;
            set;
        }

        public static bool StartModServer
        {
            get;
            set;
        }

        public static string ModServerAddress
        {
            get;
            set;
        }

        public static int RejectedUpdateCount
        {
            get;
            set;
        }

        public static void Initialize()
        {
            LiteNetLibLogLevel = "Error";//Warning,Error,Trace,Info
            Server_ChunkCountSendPer = 100;
            Creature_TotalLimit = 24;
            Creature_AreaLimit = 3;
            Creature_MaxPlayerAreaLimit = 48;
            Creature_MaxPointLimit = 3;
            Creature_AreaRadius = 16;
            Creature_TotalLimitConstant = 18;
            Creature_AreaLimitConstant = 4;
            Creature_AreaRadiusConstant = 2;
            Creature_SpawnIntervalTime = 60f;
            Creature_ConstantSpawnIntervalTime = 1f;
            CommunityAccessToken = Guid.NewGuid().ToString();
            ServerPort = 28887;
            BroadcastPort = 28888;
            DisplayLog = false;
            DisplayLogOnScreen = false;
            DisplayLogInConsole = true;
            EnableMod = true;
            AllowLanConnection = true;
            IsRoomCreated = false;
            AutoGarbageCollect = true;
            GlobalSignBlockAlert = true;
            VisibilityRange = 128;
            m_resolutionMode = ResolutionMode.High;
            ViewAngle = 1f;
            TerrainMipmapsEnabled = true;
            SkyRenderingMode = SkyRenderingMode.Full;
            ObjectsShadowsEnabled = true;
            m_soundsVolume = 0.5f;
            m_musicVolume = 0.5f;
            m_brightness = 0.5f;
            PresentationInterval = 1;
            ShowGuiInScreenshots = false;
            ShowLogoInScreenshots = true;
            ScreenshotSize = ScreenshotSize.ScreenSize;
            MoveControlMode = MoveControlMode.Pad;
            HideMoveLookPads = false;
            AllowInitialIntro = true;
            DeleteWorldNeedToText = false;
            BlocksTextureFileName = string.Empty;
            LookControlMode = LookControlMode.EntireScreen;
            FlipVerticalAxis = false;
#if ANDROID
            UIScale = 1f;
#endif
#if DESKTOP
            UIScale = 0.8f;
#endif
#if ANDROID
            if (GetMachineID.GetAndroidID() != null)
            {
                OnlineAccessToken = ModsManager.GetMd5(GetMachineID.GetAndroidID());
            }
            else
            {
                OnlineAccessToken = Guid.NewGuid().ToString();
            }
#elif DESKTOP
            if (GetMachineID.GetMachineGuid() != null)
            {
                OnlineAccessToken = ModsManager.GetMd5(GetMachineID.GetMachineGuid());
            }
            else
            {
                OnlineAccessToken = Guid.NewGuid().ToString();
            }
#else
                OnlineAccessToken = Guid.NewGuid().ToString();
#endif
            MoveSensitivity = 0.5f;
            LookSensitivity = 0.5f;
            GamepadDeadZone = 0.16f;
            GamepadCursorSpeed = 1f;
            CreativeDigTime = 0.2f;
            CreativeReach = 7.5f;
            MinimumHoldDuration = 0.5f;
            MinimumDragDistance = 10f;
            AutoJump = true;
            HorizontalCreativeFlight = false;
            DropboxAccessToken = string.Empty;
            CommunityAccessUser = string.Empty;
            MotdUpdateUrl = SchubExternalContentProvider.GetPath("/com/motd?v={0}&l={1}");
            MotdUpdateCheckUrl = SchubExternalContentProvider.GetPath("/com/motd?v={0}&cmd=version_check&platform={1}&apiv={2}&l={3}");
            MotdUpdatePeriodHours = 12.0;
            MotdLastUpdateTime = DateTime.MinValue;
            MotdLastDownloadedData = string.Empty;
            UserId = string.Empty;
            LastLaunchedVersion = string.Empty;
            CommunityContentMode = CommunityContentMode.Normal;
            MultithreadedTerrainUpdate = true;
            NewYearCelebrationLastYear = 2015;
            ScreenLayout1 = ScreenLayout.Single;
            ScreenLayout2 = ((Window.ScreenSize.X / (float)Window.ScreenSize.Y > 1.33333337f) ? ScreenLayout.DoubleVertical : ScreenLayout.DoubleHorizontal);
            ScreenLayout3 = ((Window.ScreenSize.X / (float)Window.ScreenSize.Y > 1.33333337f) ? ScreenLayout.TripleVertical : ScreenLayout.TripleHorizontal);
            ScreenLayout4 = ScreenLayout.Quadruple;
            BulletinTime = string.Empty;
            ScpboxUserInfo = string.Empty;
            CommunityNickName = string.Empty;

            // 初始化新账号系统字段
            NewAuthUser = string.Empty;
            NewAuthToken = string.Empty;
            NewAuthNickName = string.Empty;
            NewAuthLoginTime = string.Empty;

            HorizontalCreativeFlight = true;
            WillEnterServer = string.Empty;
            WillEnterServerPwd = string.Empty;
            StartModServer = true;
            ModServerAddress = "";
            RejectedUpdateCount = 0;

            LoadSettings();
            VersionsManager.CompareVersions(LastLaunchedVersion, "1.29");
            _ = 0;
            if (VersionsManager.CompareVersions(LastLaunchedVersion, "2.1") < 0)
            {
                MinimumDragDistance = 10f;
            }
            if (VersionsManager.CompareVersions(LastLaunchedVersion, "2.2") < 0)
            {
                if (Utilities.GetTotalAvailableMemory() < 524288000)
                {
                    VisibilityRange = MathUtils.Min(64, VisibilityRange);
                }
                else if (Utilities.GetTotalAvailableMemory() < 1048576000)
                {
                    VisibilityRange = MathUtils.Min(112, VisibilityRange);
                }
            }
            if (VersionsManager.CompareVersions(LastLaunchedVersion, "2.4") < 0)
            {
                TerrainMipmapsEnabled = true;
            }
            Window.Deactivated += delegate
            {
                SaveSettings();
            };
        }

        public static void LoadSettings()
        {
            try
            {
                if (Storage.FileExists(ModsManager.SettingPath))
                {
                    using (Stream stream = Storage.OpenFile(ModsManager.SettingPath, OpenFileMode.Read))
                    {
                        XElement xElement = XmlUtils.LoadXmlFromStream(stream, null, throwOnError: true);
                        ModsManager.LoadSettings(xElement);

                        // 加载 LastAccessTokenChangeTime
                        var lastChangeTimeElement = xElement.Element(LastAccessTokenChangeTimeKey);
                        if (lastChangeTimeElement != null)
                        {
                            if (DateTime.TryParse(lastChangeTimeElement.Value, out DateTime lastChangeTime))
                            {
                                LastAccessTokenChangeTime = lastChangeTime;
                            }
                        }

                        foreach (XElement item in xElement.Elements())
                        {
                            string name = "<unknown>";
                            try
                            {
                                if (item.Name.LocalName == "Setting")
                                {
                                    name = XmlUtils.GetAttributeValue<string>(item, "Name");
                                    string attributeValue = XmlUtils.GetAttributeValue<string>(item, "Value");
                                    PropertyInfo propertyInfo = (from pi in typeof(SettingsManager).GetRuntimeProperties()
                                                                 where pi.Name == name && pi.GetMethod.IsStatic && pi.GetMethod.IsPublic && pi.SetMethod.IsPublic
                                                                 select pi).FirstOrDefault();
                                    if ((object)propertyInfo != null)
                                    {
                                        object value = HumanReadableConverter.ConvertFromString(propertyInfo.PropertyType, attributeValue);
                                        propertyInfo.SetValue(null, value, null);
                                    }
                                }
                                else if (item.Name.LocalName == "DisableMods")
                                {
                                    foreach (XElement xElement1 in item.Elements())
                                    {
                                        var modInfo = new ModInfo();
                                        modInfo.PackageName = xElement1.Attribute("PackageName").Value;
                                        modInfo.Version = xElement1.Attribute("Version").Value;
                                        ModsManager.DisabledMods.Add(modInfo);
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                Log.Warning(string.Format("Setting \"{0}\" could not be loaded. Reason: {1}", new object[2]
                                {
                                name,
                                ex.Message
                                }));
                            }
                        }
                    }
                    Log.Information("Loaded settings.");
                }
                else
                {
                    SaveSettings();
                }
            }
            catch (Exception e)
            {
                ExceptionManager.ReportExceptionToUser("Loading settings failed.", e);
            }
        }

        public static void SaveSettings()
        {
            try
            {
                var xElement = new XElement("Settings");

                // 保存 LastAccessTokenChangeTime
                XmlUtils.AddElement(xElement, LastAccessTokenChangeTimeKey).Value = LastAccessTokenChangeTime.ToString();

                foreach (PropertyInfo item in from pi in typeof(SettingsManager).GetRuntimeProperties()
                                              where pi.GetMethod.IsStatic && pi.GetMethod.IsPublic && pi.SetMethod.IsPublic
                                              select pi)
                {
                    try
                    {
                        string value = HumanReadableConverter.ConvertToString(item.GetValue(null, null));
                        XElement node = XmlUtils.AddElement(xElement, "Setting");
                        XmlUtils.SetAttributeValue(node, "Name", item.Name);
                        XmlUtils.SetAttributeValue(node, "Value", value);
                    }
                    catch (Exception ex)
                    {
                        Log.Warning(string.Format("Setting \"{0}\" could not be saved. Reason: {1}", new object[2]
                        {
                        item.Name,
                        ex.Message
                        }));
                    }
                }

                var xElement1 = new XElement("DisableMods");
                var xElement2 = new XElement("ModSettings");
                foreach (ModEntity modEntity in ModsManager.ModListAll)
                {
                    if (ModsManager.DisabledMods.Contains(modEntity.modInfo))
                    {
                        var element = new XElement("Mod");
                        element.SetAttributeValue("PackageName", modEntity.modInfo.PackageName);
                        element.SetAttributeValue("Version", modEntity.modInfo.Version);
                        xElement1.Add(element);
                    }
                }
                xElement.Add(xElement1);
                ModsManager.SaveSettings(xElement);
                ModsManager.SaveModSettings(xElement2);

                using (Stream stream = Storage.OpenFile(ModsManager.SettingPath, OpenFileMode.Create))
                {
                    XmlUtils.SaveXmlToStream(xElement, stream, null, throwOnError: true);
                }

                using (Stream stream = Storage.OpenFile(ModsManager.ModsSetPath, OpenFileMode.Create))
                {
                    XmlUtils.SaveXmlToStream(xElement2, stream, null, throwOnError: true);
                }

                Log.Information("Saved settings");
            }
            catch (Exception e)
            {
                ExceptionManager.ReportExceptionToUser("Saving settings failed.", e);
            }
        }
    }
}
