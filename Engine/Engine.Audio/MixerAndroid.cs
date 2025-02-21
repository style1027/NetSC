#if ANDROID
using OpenTK.Audio;
using OpenTK.Audio.OpenAL;
using Android.Media;
using Android.OS;
using Stream = Android.Media.Stream;

namespace Engine.Audio;

public static class Mixer
{
    private static float m_masterVolume = 1f;

    private static List<BaseSound> m_soundsToStop = new List<BaseSound>();

    internal static HashSet<BaseSound> m_soundsToStopPoll = new HashSet<BaseSound>();

    internal static AudioContext m_audioContext;

    public static bool IsAudioInitilized
    {
        get;
        private set;
    }

    private static bool m_useAudioCrack;
    public static bool UseAudioCrack
    {
        get { return m_useAudioCrack; }
        set { bool tmp = m_useAudioCrack; m_useAudioCrack = value; if (tmp != value) Initialize(); }
    }
    public static bool EnableAudioTrackCaching
    {
        get;
        set;
    } = true;


    public static float MasterVolume
    {
        get
        {
            return m_masterVolume;
        }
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

    internal static void CheckTrackStatus(TrackStatus status)
    {
        if (status != 0)
        {
            throw new InvalidOperationException("AudioTrack error " + status.ToString() + ".");
        }
    }

    internal static void Initialize()
    {
        IsAudioInitilized = false;
        try
        {
            if (UseAudioCrack)
            {
                Window.Activity.VolumeControlStream = Stream.Music;
                IsAudioInitilized = true;
            }
            else
            {
                try
                {
                    if (m_audioContext == null)
                    {
                        m_audioContext = new AudioContext();
                    }
                    IsAudioInitilized = true;
                }
                catch
                {
                    IsAudioInitilized = false;
                }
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

    internal static void Activate()
    {
        foreach (BaseSound pausedSound in m_soundsToStopPoll)
        {
            pausedSound.Play();
        }
    }

    internal static void Deactivate()
    {
        foreach (BaseSound sound in m_soundsToStopPoll)
        {
            if (sound.State == SoundState.Playing)
            {
                sound.Pause();
                m_soundsToStop.Add(sound);
            }
        }
    }
    internal static void BeforeFrame()
    {
        foreach (BaseSound item in m_soundsToStopPoll)
        {
            bool flag = UseAudioCrack ? (item.m_audioTrack != null && item.m_stopPosition >= 0 && item.m_audioTrack.PlaybackHeadPosition >= item.m_stopPosition) : (item.m_source != 0 && AL.GetSourceState(item.m_source) == ALSourceState.Stopped);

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
        if (Mixer.UseAudioCrack)
        {
            foreach (BaseSound sound in m_soundsToStopPoll)
            {
                sound.InternalSetVolume(sound.Volume);
            }
        }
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
