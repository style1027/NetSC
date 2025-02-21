using Engine;
using Engine.Audio;
using Game.NetWork;
using GameEntitySystem;
using System;
using System.Collections.Generic;
using System.Globalization;
using TemplatesDatabase;

namespace Game;

public class ComponentVitalStats : Component, IUpdateable
{
    public SubsystemGameInfo m_subsystemGameInfo;

    public SubsystemTime m_subsystemTime;

    public SubsystemAudio m_subsystemAudio;

    public SubsystemMetersBlockBehavior m_subsystemMetersBlockBehavior;

    public SubsystemWeather m_subsystemWeather;

    public ComponentPlayer m_componentPlayer;

    public Random m_random = new Random();

    public Sound m_pantingSound;

    private SafeFloat m_food = new SafeFloat();

    private SafeFloat m_stamina=new SafeFloat();

    private SafeFloat m_sleep=new SafeFloat();

    private SafeFloat m_temperature = new SafeFloat();

    private SafeFloat m_wetness = new SafeFloat();

    public float m_lastFood;

    public float m_lastStamina;

    public float m_lastSleep;

    public float m_lastTemperature;

    public float m_lastWetness;

    public Dictionary<int, float> m_satiation = new Dictionary<int, float>();

    public List<KeyValuePair<int, float>> m_satiationList = new List<KeyValuePair<int, float>>();

    public float m_densityModifierApplied;

    public double? m_lastAttackedTime;

    public float m_sleepBlackoutFactor;

    public float m_sleepBlackoutDuration;

    public float m_environmentTemperature;

    public float m_environmentTemperatureFlux;

    public float m_temperatureBlackoutFactor;

    public float m_temperatureBlackoutDuration;

    public static string fName = "ComponentVitalStats";

    public float Food
    {
        get
        {
            return m_food.Get();
        }
        set
        {
            m_food.Set(MathUtils.Saturate(value));
        }
    }

    public float Stamina
    {
        get
        {
            return m_stamina.Get();
        }
        set
        {
            m_stamina.Set(MathUtils.Saturate(value));
        }
    }

    public float Sleep
    {
        get
        {
            return m_sleep.Get();
        }
        set
        {
            m_sleep.Set(MathUtils.Saturate(value));
        }
    }

    public float Temperature
    {
        get
        {
            return m_temperature.Get();
        }
        set
        {
            m_temperature.Set(MathUtils.Clamp(value, 0f, 24f));
        }
    }

    public float Wetness
    {
        get
        {
            return m_wetness.Get();
        }
        set
        {
            m_wetness.Set(MathUtils.Saturate(value));
        }
    }

    public UpdateOrder UpdateOrder => UpdateOrder.Default;

    public bool Eat(IInventory inventory,int slotIndex, int value)
    {
/*            if (CommonLib.WorkType == WorkType.Client)
        {
            CommonLib.Net.QueuePackage(new NetWork.Packages.ComponentVitalStatPackage(this, inventory, slotIndex, value));
        }*/
        return NetEat(inventory, slotIndex, value);
    }

    public bool NetEat(IInventory inventory, int slotIndex, int value)
    {
        int num = Terrain.ExtractContents(value);
        Block obj = BlocksManager.Blocks[num];
        float num2 = obj.GetNutritionalValue(value);
        float sicknessProbability = obj.GetSicknessProbability(value);
        if (num2 > 0f)
        {
            if (m_componentPlayer.ComponentSickness.IsSick && sicknessProbability > 0f)
            {
                m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 1), Color.White, blinking: true, playNotificationSound: true);
                return false;
            }
            if (Food >= 0.98f)
            {
                m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 2), Color.White, blinking: true, playNotificationSound: true);
                return false;
            }
            m_subsystemAudio.PlayRandomSound("Audio/Creatures/HumanEat", 1f, m_random.Float(-0.2f, 0.2f), m_componentPlayer.ComponentBody.Position, 2f, 0f);
            if (m_componentPlayer.ComponentSickness.IsSick)
            {
                num2 *= 0.75f;
            }
            Food += num2;
            m_satiation.TryGetValue(num, out float value2);
            value2 += MathUtils.Max(num2, 0.5f);
            m_satiation[num] = value2;
            if (m_componentPlayer.ComponentSickness.IsSick)
            {
                m_componentPlayer.ComponentSickness.NauseaEffect();
            }
            else if (sicknessProbability >= 0.5f)
            {
                m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 3), Color.White, blinking: true, playNotificationSound: true);
            }
            else if (sicknessProbability > 0f)
            {
                m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 4), Color.White, blinking: true, playNotificationSound: true);
            }
            else if (value2 > 2.5f)
            {
                m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 5), Color.White, blinking: true, playNotificationSound: true);
            }
            else if (value2 > 2f)
            {
                m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 6), Color.White, blinking: true, playNotificationSound: true);
            }
            else if (Food > 0.85f)
            {
                m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 7), Color.White, blinking: true, playNotificationSound: true);
            }
            else
            {
                m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 8), Color.White, blinking: true, playNotificationSound: false);
            }
            if (m_random.Bool(sicknessProbability) || value2 > 3.5f)
            {
                m_componentPlayer.ComponentSickness.StartSickness();
            }
            m_componentPlayer.PlayerStats.FoodItemsEaten++;
            return true;
        }
        return false;
    }

    public void MakeSleepy(float sleepValue)
    {
        Sleep = MathUtils.Min(Sleep, sleepValue);
    }

    public void Update(float dt)
    {
        if (m_componentPlayer.ComponentHealth.Health > 0f)
        {
            UpdateFood();
            UpdateStamina();
            UpdateSleep();
            UpdateTemperature();
            UpdateWetness();
            if (CommonLib.WorkType == WorkType.Client)
            {
                //本地计算耐力同步到服务器
                if (Time.PeriodicEvent(1.0, 0.5))
                {
                    CommonLib.Net.QueuePackage(new NetWork.Packages.ComponentVitalStatPackage(this));
                }
            }
            else
            {
                if (Time.PeriodicEvent(1.0, 0.5))
                {
                    CommonLib.Net.QueuePackage(new NetWork.Packages.ComponentVitalStatPackage(this));
                }
            }
        }
        else
        {
            DisposeSound();
        }
    }

    public void DisposeSound()
    {
        if (m_pantingSound != null)
        {
            m_pantingSound.Stop();
            m_pantingSound.Dispose();
            m_pantingSound = null;
        }
    }

    public override void Load(ValuesDictionary valuesDictionary, IdToEntityMap idToEntityMap)
    {
        m_subsystemGameInfo = Project.FindSubsystem<SubsystemGameInfo>(throwOnError: true);
        m_subsystemTime = Project.FindSubsystem<SubsystemTime>(throwOnError: true);
        m_subsystemAudio = Project.FindSubsystem<SubsystemAudio>(throwOnError: true);
        m_subsystemMetersBlockBehavior = Project.FindSubsystem<SubsystemMetersBlockBehavior>(throwOnError: true);
        m_subsystemWeather = Project.FindSubsystem<SubsystemWeather>(throwOnError: true);
        m_componentPlayer = Entity.FindComponent<ComponentPlayer>(throwOnError: true);
        Food = valuesDictionary.GetValue<float>("Food");
        Stamina = valuesDictionary.GetValue<float>("Stamina");
        Sleep = valuesDictionary.GetValue<float>("Sleep");
        Temperature = valuesDictionary.GetValue<float>("Temperature");
        Wetness = valuesDictionary.GetValue<float>("Wetness");
        m_lastFood = Food;
        m_lastStamina = Stamina;
        m_lastSleep = Sleep;
        m_lastTemperature = Temperature;
        m_lastWetness = Wetness;
        m_environmentTemperature = Temperature;
        m_pantingSound = m_subsystemAudio.CreateSound("Audio/HumanPanting");
        m_pantingSound.IsLooped = true;
        foreach (KeyValuePair<string, object> item in valuesDictionary.GetValue<ValuesDictionary>("Satiation"))
        {
            m_satiation[int.Parse(item.Key, CultureInfo.InvariantCulture)] = (float)item.Value;
        }
        m_componentPlayer.ComponentHealth.Attacked += delegate
        {
            m_lastAttackedTime = m_subsystemTime.GameTime;
        };
    }

    public override void Save(ValuesDictionary valuesDictionary, EntityToIdMap entityToIdMap)
    {
        valuesDictionary.SetValue("Food", Food);
        valuesDictionary.SetValue("Stamina", Stamina);
        valuesDictionary.SetValue("Sleep", Sleep);
        valuesDictionary.SetValue("Temperature", Temperature);
        valuesDictionary.SetValue("Wetness", Wetness);
        var valuesDictionary2 = new ValuesDictionary();
        valuesDictionary.SetValue("Satiation", valuesDictionary2);
        foreach (KeyValuePair<int, float> item in m_satiation)
        {
            if (item.Value > 0f)
            {
                valuesDictionary2.SetValue(item.Key.ToString(CultureInfo.InvariantCulture), item.Value);
            }
        }
    }

    public override void OnEntityRemoved()
    {
        DisposeSound();
    }

    public override void Dispose()
    {
        base.Dispose();
        DisposeSound();
    }

    public void UpdateFood()
    {
        float gameTimeDelta = m_subsystemTime.GameTimeDelta;
        float num = m_componentPlayer.ComponentLocomotion.LastWalkOrder.HasValue ? m_componentPlayer.ComponentLocomotion.LastWalkOrder.Value.Length() : 0f;
        float lastJumpOrder = m_componentPlayer.ComponentLocomotion.LastJumpOrder;
        float num2 = m_componentPlayer.ComponentCreatureModel.EyePosition.Y - m_componentPlayer.ComponentBody.Position.Y;
        bool flag = m_componentPlayer.ComponentBody.ImmersionDepth > num2;
        bool flag2 = m_componentPlayer.ComponentBody.ImmersionFactor > 0.33f && !m_componentPlayer.ComponentBody.StandingOnValue.HasValue;
        bool flag3 = m_subsystemTime.PeriodicGameTimeEvent(240.0, 13.0) && !m_componentPlayer.ComponentSickness.IsSick;
        if (m_subsystemGameInfo.WorldSettings.GameMode != GameMode.Creative && m_subsystemGameInfo.WorldSettings.AreAdventureSurvivalMechanicsEnabled)
        {
            float hungerFactor = m_componentPlayer.ComponentLevel.HungerFactor;
            //开服后，睡觉饥饿速度加快5倍
            if (CommonLib.WorkType == WorkType.Server && m_componentPlayer.ComponentSleep.m_subsystemUpdate.UpdatesPerFrame == 1 && m_componentPlayer.ComponentSleep.IsSleeping) hungerFactor *= m_subsystemGameInfo.WorldSettings.RecoverFator;
            Food -= hungerFactor * gameTimeDelta / 2880f;
            if (flag2 | flag)
            {
                Food -= hungerFactor * gameTimeDelta * num / 1440f;
            }
            else
            {
                Food -= hungerFactor * gameTimeDelta * num / 2880f;
            }
            Food -= hungerFactor * lastJumpOrder / 1200f;
            if (m_componentPlayer.ComponentMiner.DigCellFace.HasValue)
            {
                Food -= hungerFactor * gameTimeDelta / 2880f;
            }
            if (!m_componentPlayer.ComponentSleep.IsSleeping)
            {
                if (Food <= 0f)
                {
                    if (m_subsystemTime.PeriodicGameTimeEvent(50.0, 0.0))
                    {
                        m_componentPlayer.ComponentHealth.Injure(0.05f, null, ignoreInvulnerability: false, LanguageControl.Get(fName, 9));
                        m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 10), Color.White, blinking: true, playNotificationSound: false);
                        m_componentPlayer.ComponentGui.FoodBarWidget.Flash(10);
                    }
                }
                else if (Food < 0.1f && ((m_lastFood >= 0.1f) | flag3))
                {
                    m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 11), Color.White, blinking: true, playNotificationSound: true);
                }
                else if (Food < 0.25f && ((m_lastFood >= 0.25f) | flag3))
                {
                    m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 12), Color.White, blinking: true, playNotificationSound: true);
                }
                else if (Food < 0.5f && ((m_lastFood >= 0.5f) | flag3))
                {
                    m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 13), Color.White, blinking: true, playNotificationSound: false);
                }
            }
        }
        else
        {
            Food = 0.9f;
        }
        if (m_subsystemTime.PeriodicGameTimeEvent(1.0, -0.01))
        {
            m_satiationList.Clear();
            m_satiationList.AddRange(m_satiation);
            m_satiation.Clear();
            foreach (KeyValuePair<int, float> satiation in m_satiationList)
            {
                float num3 = MathUtils.Max(satiation.Value - 0.000416666677f, 0f);
                if (num3 > 0f)
                {
                    m_satiation.Add(satiation.Key, num3);
                }
            }
        }
        m_lastFood = Food;
        m_componentPlayer.ComponentGui.FoodBarWidget.Value = Food;
    }

    public void UpdateStamina()
    {
        float gameTimeDelta = m_subsystemTime.GameTimeDelta;
        float num = m_componentPlayer.ComponentLocomotion.LastWalkOrder.HasValue ? m_componentPlayer.ComponentLocomotion.LastWalkOrder.Value.Length() : 0f;
        float lastJumpOrder = m_componentPlayer.ComponentLocomotion.LastJumpOrder;
        float num2 = m_componentPlayer.ComponentCreatureModel.EyePosition.Y - m_componentPlayer.ComponentBody.Position.Y;
        bool flag = m_componentPlayer.ComponentBody.ImmersionDepth > num2;
        bool flag2 = m_componentPlayer.ComponentBody.ImmersionFactor > 0.33f && !m_componentPlayer.ComponentBody.StandingOnValue.HasValue;
        _ = m_componentPlayer.ComponentSickness.IsPuking;
        if (m_subsystemGameInfo.WorldSettings.GameMode >= GameMode.Survival && m_subsystemGameInfo.WorldSettings.AreAdventureSurvivalMechanicsEnabled)
        {
            float num3 = 1f / MathUtils.Max(m_componentPlayer.ComponentLevel.SpeedFactor, 0.75f);
            if (m_componentPlayer.ComponentSickness.IsSick || m_componentPlayer.ComponentFlu.HasFlu)
            {
                num3 *= 5f;
            }
            Stamina += gameTimeDelta * 0.07f;
            Stamina -= 0.025f * lastJumpOrder * num3;
            if (flag2 | flag)
            {
                Stamina -= gameTimeDelta * (0.07f + 0.006f * num3 + 0.008f * num);
            }
            else
            {
                Stamina -= gameTimeDelta * (0.07f + 0.006f * num3) * num;
            }
            if (!flag2 && !flag && Stamina < 0.33f && m_lastStamina >= 0.33f)
            {
                m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 14), Color.White, blinking: true, playNotificationSound: false);
            }
            if ((flag2 | flag) && Stamina < 0.4f && m_lastStamina >= 0.4f)
            {
                m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 15), Color.White, blinking: true, playNotificationSound: true);
            }
            if (Stamina < 0.1f)
            {
                if (flag2 | flag)
                {
                    if (m_subsystemTime.PeriodicGameTimeEvent(5.0, 0.0))
                    {
                        m_componentPlayer.ComponentHealth.Injure(0.05f, null, ignoreInvulnerability: false, LanguageControl.Get(fName, 16));
                        m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 17), Color.White, blinking: true, playNotificationSound: false);
                    }
                    if (m_random.Float(0f, 1f) < 1f * gameTimeDelta)
                    {
                        m_componentPlayer.ComponentLocomotion.JumpOrder = 1f;
                    }
                }
                else if (m_subsystemTime.PeriodicGameTimeEvent(5.0, 0.0))
                {
                    m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 18), Color.White, blinking: true, playNotificationSound: true);
                }
            }
            m_lastStamina = Stamina;
            float num4 = MathUtils.Saturate(2f * (0.5f - Stamina));
            if (!flag && num4 > 0f)
            {
                if(m_pantingSound == null)
                {
                    m_pantingSound = m_subsystemAudio.CreateSound("Audio/HumanPanting");
                    m_pantingSound.IsLooped = true;
                }
                float num5 = (m_componentPlayer.PlayerData.PlayerClass == PlayerClass.Female) ? 0.2f : 0f;
                m_pantingSound.Volume = 1f * SettingsManager.SoundsVolume * MathUtils.Saturate(1f * num4) * MathUtils.Lerp(0.8f, 1f, SimplexNoise.Noise((float)MathUtils.Remainder(3.0 * Time.RealTime + 100.0, 1000.0)));
                m_pantingSound.Pitch = AudioManager.ToEnginePitch(num5 + MathUtils.Lerp(-0.15f, 0.05f, num4) * MathUtils.Lerp(0.8f, 1.2f, SimplexNoise.Noise((float)MathUtils.Remainder(3.0 * Time.RealTime + 200.0, 1000.0))));
                m_pantingSound.Play();
            }
            else
            {
                DisposeSound();
            }
            float num6 = MathUtils.Saturate(3f * (0.33f - Stamina));
            if (num6 > 0f && SimplexNoise.Noise((float)MathUtils.Remainder(Time.RealTime, 1000.0)) < num6)
            {
                ApplyDensityModifier(0.6f);
            }
            else
            {
                ApplyDensityModifier(0f);
            }
        }
        else
        {
            Stamina = 1f;
            ApplyDensityModifier(0f);
            DisposeSound();
        }
    }

    public void UpdateSleep()
    {
        float gameTimeDelta = m_subsystemTime.GameTimeDelta;
        bool flag = m_componentPlayer.ComponentBody.ImmersionFactor > 0.05f;
        bool flag2 = m_subsystemTime.PeriodicGameTimeEvent(240.0, 9.0);
        if (m_subsystemGameInfo.WorldSettings.GameMode != GameMode.Creative && m_subsystemGameInfo.WorldSettings.AreAdventureSurvivalMechanicsEnabled)
        {
            if (m_componentPlayer.ComponentSleep.SleepFactor == 1f)
            {
                Sleep += 0.05f * gameTimeDelta;
            }
            else if (!flag && (!m_lastAttackedTime.HasValue || m_subsystemTime.GameTime - m_lastAttackedTime > 10.0))
            {
                float amount = gameTimeDelta / 1800f;
                Sleep -= amount;
                if (Sleep < 0.075f && ((m_lastSleep >= 0.075f) | flag2))
                {
                    m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 19), Color.White, blinking: true, playNotificationSound: true);
                    m_componentPlayer.ComponentCreatureSounds.PlayMoanSound();
                }
                else if (Sleep < 0.2f && ((m_lastSleep >= 0.2f) | flag2))
                {
                    m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 20), Color.White, blinking: true, playNotificationSound: true);
                    m_componentPlayer.ComponentCreatureSounds.PlayMoanSound();
                }
                else if (Sleep < 0.33f && ((m_lastSleep >= 0.33f) | flag2))
                {
                    m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 21), Color.White, blinking: true, playNotificationSound: false);
                }
                else if (Sleep < 0.5f && ((m_lastSleep >= 0.5f) | flag2))
                {
                    m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 22), Color.White, blinking: true, playNotificationSound: false);
                }
                if (Sleep < 0.075f)
                {
                    float num = MathUtils.Lerp(0.05f, 0.2f, (0.075f - Sleep) / 0.075f);
                    float x = (Sleep < 0.0375f) ? m_random.Float(3f, 6f) : m_random.Float(2f, 4f);
                    if (m_random.Float(0f, 1f) < num * gameTimeDelta)
                    {
                        m_sleepBlackoutDuration = MathUtils.Max(m_sleepBlackoutDuration, x);
                        m_componentPlayer.ComponentCreatureSounds.PlayMoanSound();
                    }
                }
                if (Sleep <= 0f && !m_componentPlayer.ComponentSleep.IsSleeping)
                {
                    m_componentPlayer.ComponentSleep.Sleep(allowManualWakeup: false);
                    m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 23), Color.White, blinking: true, playNotificationSound: true);
                    m_componentPlayer.ComponentCreatureSounds.PlayMoanSound();
                }
            }
        }
        else
        {
            Sleep = 0.9f;
        }
        m_lastSleep = Sleep;
        m_sleepBlackoutDuration -= gameTimeDelta;
        float num2 = MathUtils.Saturate(0.5f * m_sleepBlackoutDuration);
        m_sleepBlackoutFactor = MathUtils.Saturate(m_sleepBlackoutFactor + 2f * gameTimeDelta * (num2 - m_sleepBlackoutFactor));
        if (!m_componentPlayer.ComponentSleep.IsSleeping)
        {
            m_componentPlayer.ComponentScreenOverlays.BlackoutFactor = MathUtils.Max(m_sleepBlackoutFactor, m_componentPlayer.ComponentScreenOverlays.BlackoutFactor);
            if (m_sleepBlackoutFactor > 0.01)
            {
                m_componentPlayer.ComponentScreenOverlays.FloatingMessage = LanguageControl.Get(fName, 24);
                m_componentPlayer.ComponentScreenOverlays.FloatingMessageFactor = MathUtils.Saturate(10f * (m_sleepBlackoutFactor - 0.9f));
            }
        }
    }

    public void UpdateTemperature()
    {
        float gameTimeDelta = m_subsystemTime.GameTimeDelta;
        bool flag = m_subsystemTime.PeriodicGameTimeEvent(300.0, 17.0);
//            gameTimeDelta：当前帧的时间增量，用于控制温度变化的速度。
//flag：一个周期性事件标志，每隔 300 秒触发一次，用于控制某些逻辑的执行（如提示信息）。
        float num = m_componentPlayer.ComponentClothing.Insulation * MathUtils.Lerp(1f, 0.05f, MathUtils.Saturate(4f * Wetness));
//            m_componentPlayer.ComponentClothing.Insulation：玩家当前穿戴的衣物提供的绝缘值。
//Wetness：湿度，范围为[0, 1]，表示衣物的潮湿程度。
//MathUtils.Lerp(1f, 0.05f, MathUtils.Saturate(4f * Wetness))：根据湿度动态调整绝缘值，当湿度越高时，绝缘值会降低。
//如果当前游戏模式是生存模式（Survival），则额外提高绝缘值。
        if (m_subsystemGameInfo.WorldSettings.GameMode <= GameMode.Survival)
        {
            num = num * 1.5f + 1f;
        }
        string arg;
        switch (m_componentPlayer.ComponentClothing.LeastInsulatedSlot)
        {
            case ClothingSlot.Head:
                arg = LanguageControl.Get(fName, 41);
                break;
            case ClothingSlot.Torso:
                arg = LanguageControl.Get(fName, 42);
                break;
            case ClothingSlot.Legs:
                arg = LanguageControl.Get(fName, 43);
                break;
            default:
                arg = LanguageControl.Get(fName, 44);
                break;
        }
//            m_componentPlayer.ComponentClothing.LeastInsulatedSlot：获取玩家当前衣物中绝缘性最差的部位。
//根据部位（如头部、躯干、腿部）获取相应的提示信息（arg）。
        if (m_subsystemTime.PeriodicGameTimeEvent(2.0, 2.0 * GetHashCode() % 1000.0 / 1000.0))
        {
            int x = Terrain.ToCell(m_componentPlayer.ComponentBody.Position.X);
            int y = Terrain.ToCell(m_componentPlayer.ComponentBody.Position.Y + 0.1f);
            int z = Terrain.ToCell(m_componentPlayer.ComponentBody.Position.Z);
            m_subsystemMetersBlockBehavior.CalculateTemperature(x, y, z, 12f, num, out m_environmentTemperature, out m_environmentTemperatureFlux);
        }
//            每隔 2 秒，计算玩家当前位置的环境温度和温度波动值。
//CalculateTemperature 方法的参数：
//(x, y, z)：玩家的当前位置。
//12f：基础温度。
//num：衣物绝缘值。
//输出参数 m_environmentTemperature 和 m_environmentTemperatureFlux 分别表示环境温度和温度波动值。
        if (m_subsystemGameInfo.WorldSettings.GameMode != GameMode.Creative && m_subsystemGameInfo.WorldSettings.AreAdventureSurvivalMechanicsEnabled)
        {
            float num2 = m_environmentTemperature - Temperature;// 环境温度与玩家体温的差值
            float num3 = 0.01f + 0.005f * m_environmentTemperatureFlux;// 基础体温流逝速度
                                                                       // 根据玩家的保温值调整体温流逝速度
            float numOrigin = m_componentPlayer.ComponentClothing.Insulation;
            if (num2<0)//如果是低温环境
            {
                if (numOrigin >= 6f) // 保温值大于6，极大减缓体温流逝
                {
                    num3 *= 0.1f; // 原版速度的1/10
                }
                else if (numOrigin > 4f) // 保温值大于4，显著减缓体温流逝
                {
                    num3 *= 0.25f; // 原版速度的1/4
                }
            }
            
            Temperature += MathUtils.Saturate(num3 * gameTimeDelta) * num2;
        }
        else
        {
            Temperature = 12f;
        }
//            如果当前游戏模式不是创造模式，并且启用了生存机制：
//计算环境温度与玩家体温的差值 num2。
//根据环境温度波动值 m_environmentTemperatureFlux 和时间增量 gameTimeDelta，逐步调整玩家体温，使其逐渐接近环境温度。
//如果是创造模式，则直接将玩家体温设为默认值 12f。
        if (Temperature <= 0f)
        {
            m_componentPlayer.ComponentHealth.Injure(1f, null, ignoreInvulnerability: false, LanguageControl.Get(fName, 25));//如果0度，你被冻死了
        }
        else if (Temperature < 3f)
        {
//                当体温低于 3 时：
//每隔 10 秒对玩家造成轻微伤害（0.05f）。
//根据湿度和绝缘值，显示不同的提示信息。
            if (m_subsystemTime.PeriodicGameTimeEvent(10.0, 0.0))
            {
                m_componentPlayer.ComponentHealth.Injure(0.05f, null, ignoreInvulnerability: false, LanguageControl.Get(fName, 26));//体温过低
                string text;

                if (Wetness > 0f)
                {
                    text = string.Format(LanguageControl.Get(fName, 27), arg);//"你的{0}冻僵了,弄干你的衣服",
                }
                else if (num >= 1f) // 等价于 !(num < 1f) 有衣服，但依然受冻的时候
                {
                    text = string.Format(LanguageControl.Get(fName, 28), arg);// "你的{0}冻僵了,寻找庇护所",
                }
                else
                {
                    text = string.Format(LanguageControl.Get(fName, 29), arg);//"你的{0}冻僵了,快穿上衣服",
                }
                m_componentPlayer.ComponentGui.DisplaySmallMessage(text, Color.White, blinking: true, playNotificationSound: false);
                m_componentPlayer.ComponentGui.TemperatureBarWidget.Flash(10);
            }
        }
        else if (Temperature < 6f && ((m_lastTemperature >= 6f) | flag))//当体温低于 6 时：
        {
            string text2;

            if (Wetness > 0f)
            {
                text2 = string.Format(LanguageControl.Get(fName, 30), arg);// "你的{0}有点冷,弄干你的衣服",
            }
            else if (num >= 1f) // 等价于 !(num < 1f)
            {
                text2 = string.Format(LanguageControl.Get(fName, 31), arg);//"你的{0}有点冷,寻找庇护所",
            }
            else
            {
                text2 = string.Format(LanguageControl.Get(fName, 32), arg);//"你的{0}有点冷,快穿上衣服",
            }
            m_componentPlayer.ComponentGui.DisplaySmallMessage(text2, Color.White, blinking: true, playNotificationSound: true);
            m_componentPlayer.ComponentGui.TemperatureBarWidget.Flash(10);
        }
        else if (Temperature < 8f && ((m_lastTemperature >= 8f) | flag))//当体温低于 8 时："33": "你觉得有点冷",
        {

            m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 33), Color.White, blinking: true, playNotificationSound: false);
            m_componentPlayer.ComponentGui.TemperatureBarWidget.Flash(10);
        }
        if (Temperature >= 24f)//体温大于24
        {
            if (m_subsystemTime.PeriodicGameTimeEvent(10.0, 0.0))
            {
                m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 34), Color.White, blinking: true, playNotificationSound: false);//"34": "这里非常热，快离开这里",
                m_componentPlayer.ComponentHealth.Injure(0.05f, null, ignoreInvulnerability: false, LanguageControl.Get(fName, 35));//被热死了
                m_componentPlayer.ComponentGui.TemperatureBarWidget.Flash(10);
            }
            if (m_subsystemTime.PeriodicGameTimeEvent(8.0, 0.0))
            {
                m_temperatureBlackoutDuration = MathUtils.Max(m_temperatureBlackoutDuration, 6f);
                m_componentPlayer.ComponentCreatureSounds.PlayMoanSound();
            }
        }
        else if (Temperature > 20f && m_subsystemTime.PeriodicGameTimeEvent(10.0, 0.0))//温度大于20
        {
            m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 36), Color.White, blinking: true, playNotificationSound: false);//"36": "你觉得热",
            m_temperatureBlackoutDuration = MathUtils.Max(m_temperatureBlackoutDuration, 3f);
            m_componentPlayer.ComponentGui.TemperatureBarWidget.Flash(10);
            m_componentPlayer.ComponentCreatureSounds.PlayMoanSound();
        }
        m_lastTemperature = Temperature;
        m_componentPlayer.ComponentScreenOverlays.IceFactor = MathUtils.Saturate(1f - Temperature / 6f);
        m_temperatureBlackoutDuration -= gameTimeDelta;
        float num4 = MathUtils.Saturate(0.5f * m_temperatureBlackoutDuration);
        m_temperatureBlackoutFactor = MathUtils.Saturate(m_temperatureBlackoutFactor + 2f * gameTimeDelta * (num4 - m_temperatureBlackoutFactor));
        m_componentPlayer.ComponentScreenOverlays.BlackoutFactor = MathUtils.Max(m_temperatureBlackoutFactor, m_componentPlayer.ComponentScreenOverlays.BlackoutFactor);
        if (m_temperatureBlackoutFactor > 0.01)
        {
            m_componentPlayer.ComponentScreenOverlays.FloatingMessage = LanguageControl.Get(fName, 37);
            m_componentPlayer.ComponentScreenOverlays.FloatingMessageFactor = MathUtils.Saturate(10f * (m_temperatureBlackoutFactor - 0.9f));
        }
        if (m_environmentTemperature > 22f)
        {
            m_componentPlayer.ComponentGui.TemperatureBarWidget.BarSubtexture = ContentManager.Get<Subtexture>("Textures/Atlas/Temperature6");
        }
        else if (m_environmentTemperature > 18f)
        {
            m_componentPlayer.ComponentGui.TemperatureBarWidget.BarSubtexture = ContentManager.Get<Subtexture>("Textures/Atlas/Temperature5");
        }
        else if (m_environmentTemperature > 14f)
        {
            m_componentPlayer.ComponentGui.TemperatureBarWidget.BarSubtexture = ContentManager.Get<Subtexture>("Textures/Atlas/Temperature4");
        }
        else if (m_environmentTemperature > 10f)
        {
            m_componentPlayer.ComponentGui.TemperatureBarWidget.BarSubtexture = ContentManager.Get<Subtexture>("Textures/Atlas/Temperature3");
        }
        else if (m_environmentTemperature > 6f)
        {
            m_componentPlayer.ComponentGui.TemperatureBarWidget.BarSubtexture = ContentManager.Get<Subtexture>("Textures/Atlas/Temperature2");
        }
        else
        {
            m_componentPlayer.ComponentGui.TemperatureBarWidget.BarSubtexture = m_environmentTemperature > 2f
                ? ContentManager.Get<Subtexture>("Textures/Atlas/Temperature1")
                : ContentManager.Get<Subtexture>("Textures/Atlas/Temperature0");
        }
    }

    public void UpdateWetness()
    {
        float gameTimeDelta = m_subsystemTime.GameTimeDelta;
        if (m_componentPlayer.ComponentBody.ImmersionFactor > 0.2f && m_componentPlayer.ComponentBody.ImmersionFluidBlock is WaterBlock)
        {
            float num = 2f * m_componentPlayer.ComponentBody.ImmersionFactor;
            Wetness += MathUtils.Saturate(3f * gameTimeDelta) * (num - Wetness);
        }
        int x = Terrain.ToCell(m_componentPlayer.ComponentBody.Position.X);
        int num2 = Terrain.ToCell(m_componentPlayer.ComponentBody.Position.Y + 0.1f);
        int z = Terrain.ToCell(m_componentPlayer.ComponentBody.Position.Z);
        PrecipitationShaftInfo precipitationShaftInfo = m_subsystemWeather.GetPrecipitationShaftInfo(x, z);
        if (num2 >= precipitationShaftInfo.YLimit && precipitationShaftInfo.Type == PrecipitationType.Rain)
        {
            Wetness += 0.05f * precipitationShaftInfo.Intensity * gameTimeDelta;
        }
        float num3 = 180f;
        if (m_environmentTemperature > 8f)
        {
            num3 = 120f;
        }
        if (m_environmentTemperature > 16f)
        {
            num3 = 60f;
        }
        if (m_environmentTemperature > 24f)
        {
            num3 = 30f;
        }
        Wetness -= gameTimeDelta / num3;
        if (Wetness > 0.8f && m_lastWetness <= 0.8f)
        {
            Time.QueueTimeDelayedExecution(Time.FrameStartTime + 2.0, delegate
            {
                if (Wetness > 0.8f)
                {
                    m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 38), Color.White, blinking: true, playNotificationSound: true);
                }
            });
        }
        else if (Wetness > 0.2f && m_lastWetness <= 0.2f)
        {
            Time.QueueTimeDelayedExecution(Time.FrameStartTime + 2.0, delegate
            {
                if (Wetness > 0.2f && Wetness <= 0.8f && Wetness > m_lastWetness)
                {
                    m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 39), Color.White, blinking: true, playNotificationSound: true);
                }
            });
        }
        else if (Wetness <= 0f && m_lastWetness > 0f)
        {
            Time.QueueTimeDelayedExecution(Time.FrameStartTime + 2.0, delegate
            {
                if (Wetness <= 0f)
                {
                    m_componentPlayer.ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 40), Color.White, blinking: true, playNotificationSound: true);
                }
            });
        }
        m_lastWetness = Wetness;
    }

    public void ApplyDensityModifier(float modifier)
    {
        float num = modifier - m_densityModifierApplied;
        if (num != 0f)
        {
            m_densityModifierApplied = modifier;
            m_componentPlayer.ComponentBody.Density += num;
        }
    }
}
