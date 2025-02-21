#if SERVER
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace Engine.Audio;

public static class Mixer
{
    private static float m_masterVolume = 1f;

    private static List<BaseSound> m_soundsToStop = new List<BaseSound>();

    internal static HashSet<BaseSound> m_soundsToStopPoll = new HashSet<BaseSound>();

    public static bool IsAudioInitilized { get; private set; }

    private static bool m_useAudioCrack;

    public static bool UseAudioCrack
    {
        get { return m_useAudioCrack; }
        set
        {
            bool tmp = m_useAudioCrack;
            m_useAudioCrack = value;
            if (tmp != value) Initialize();
        }
    }

    public static bool EnableAudioTrackCaching { get; set; } = true;


    public static float MasterVolume
    {
        get { return m_masterVolume; }
        set
        {
            value = MathUtils.Saturate(value);
            if (value != m_masterVolume)
            {
                m_masterVolume = value;
                InternalSetMasterVolume(value);
            }
        }
    }

    internal static void Initialize()
    {
        IsAudioInitilized = false;
    }

    internal static void Dispose()
    {
    }

    internal static void BeforeFrame()
    {
    }

    internal static void AfterFrame()
    {
    }

    internal static void InternalSetMasterVolume(float volume)
    {
    }

    internal static void CheckALError()
    {
    }
}

#endif
