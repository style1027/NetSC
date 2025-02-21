#if DESKTOP
using OpenTK.Audio;
using OpenTK.Audio.OpenAL;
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

    internal static AudioContext m_audioContext;

    public static bool IsAudioInitilized { get; private set; }

    private static bool m_useAudioCrack;

    public static bool UseAudioCrack
    {
        get => m_useAudioCrack;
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
        try
        {
            if (m_audioContext == null)
            {
                string environmentVariable =
                    Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.Process);
                string fullPath = Path.GetFullPath(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));
                string path = Environment.Is64BitProcess ? "x64" : "x86";
                string str = Path.Combine(fullPath, "OpenAL", path);
                Environment.SetEnvironmentVariable("PATH", str + ";" + environmentVariable,
                    EnvironmentVariableTarget.Process);
                new AudioContext();
                IsAudioInitilized = true;
            }
        }
        catch
        {
            IsAudioInitilized = false;
            Log.Error("OpenAL Audio is unsupported in this device");
        }
    }

    internal static void Dispose()
    {
    }

    internal static void BeforeFrame()
    {
        foreach (BaseSound item in m_soundsToStopPoll)
        {
            bool flag = AL.GetSourceState(item.m_source) == ALSourceState.Stopped;

            if (item.State == SoundState.Playing && flag)
            {
                m_soundsToStop.Add(item);
            }
        }

        foreach (BaseSound item2 in m_soundsToStop)
        {
            item2.Stop();
        }

        m_soundsToStop.Clear();
    }

    internal static void AfterFrame()
    {
    }

    internal static void InternalSetMasterVolume(float volume)
    {
        if (!Mixer.UseAudioCrack)
        {
            if (Mixer.IsAudioInitilized)
            {
                AL.Listener(ALListenerf.Gain, volume);
            }
        }
    }

    internal static void CheckALError()
    {
        if (Mixer.IsAudioInitilized)
        {
            ALError error = AL.GetError();
            if (error != 0)
            {
                throw new InvalidOperationException(AL.GetErrorString(error));
            }
        }
    }
}
#endif
