#if !NOGUI
using OpenTK.Audio;
using OpenTK.Audio.OpenAL;
#endif

#if ANDROID
using Android.OS;
using Android.Media;
#endif
using System;
using System.Collections.Generic;

#if !ANDROID
using System.IO;
using System.Reflection;
#endif
namespace Engine.Audio
{
    public static class Mixer
    {
        private static float m_masterVolume = 1f;

        private static List<BaseSound> m_soundsToStop = new List<BaseSound>();

        internal static HashSet<BaseSound> m_soundsToStopPoll = new HashSet<BaseSound>();

#if !NOGUI
        internal static AudioContext m_audioContext;
#endif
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
#if ANDROID
        internal static void CheckTrackStatus(TrackStatus status)
        {
            if (status != 0)
            {
                throw new InvalidOperationException("AudioTrack error " + status.ToString() + ".");
            }
        }
#endif
        internal static void Initialize()
        {
            IsAudioInitilized = false;
            try
            {
#if ANDROID
                if (UseAudioCrack)
                {
                    Window.Activity.VolumeControlStream = Android.Media.Stream.Music;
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
#else
#if !NOGUI
                if (m_audioContext == null)
                {
                    string environmentVariable = Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.Process);
                    string fullPath = Path.GetFullPath(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));
                    string path = Environment.Is64BitProcess ? "x64" : "x86";
                    string str = Path.Combine(fullPath, "OpenAL", path);
                    Environment.SetEnvironmentVariable("PATH", str + ";" + environmentVariable, EnvironmentVariableTarget.Process);
                    new AudioContext();
                    IsAudioInitilized = true;
                }
#endif
#endif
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
#if ANDROID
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
#endif
        internal static void BeforeFrame()
        {
#if !NOGUI
            foreach (BaseSound item in m_soundsToStopPoll)
            {
#if ANDROID
                bool flag = UseAudioCrack ? (item.m_audioTrack != null && item.m_stopPosition >= 0 && item.m_audioTrack.PlaybackHeadPosition >= item.m_stopPosition) : (item.m_source != 0 && AL.GetSourceState(item.m_source) == ALSourceState.Stopped);
#else
                bool flag = AL.GetSourceState(item.m_source) == ALSourceState.Stopped;
#endif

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
#endif
            }
        internal static void AfterFrame()
        {
        }
        internal static void InternalSetMasterVolume(float volume)
        {
#if !NOGUI
#if ANDROID
            if (Mixer.UseAudioCrack)
            {
                foreach (BaseSound sound in m_soundsToStopPoll)
                {
                    sound.InternalSetVolume(sound.Volume);
                }
            }
#endif
            if (!Mixer.UseAudioCrack)
            {
                if (Mixer.IsAudioInitilized)
                {
                    AL.Listener(ALListenerf.Gain, volume);
                }
            }
#endif
        }

        internal static void CheckALError()
        {
#if !NOGUI
            if (Mixer.IsAudioInitilized)
            {
                ALError error = AL.GetError();
                if (error != 0)
                {
                    throw new InvalidOperationException(AL.GetErrorString(error));
                }
            }
#endif
        }
    }
}
