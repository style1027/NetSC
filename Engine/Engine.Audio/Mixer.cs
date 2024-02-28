#if !NOGUI
using OpenTK.Audio;
using OpenTK.Audio.OpenAL;
#endif
using System;
using System.Collections.Generic;
#if !android
using System.IO;
using System.Reflection;
#endif
namespace Engine.Audio
{
    public static class Mixer
    {
        private static float m_masterVolume = 1f;

        private static List<Sound> m_soundsToStop = new List<Sound>();

        internal static HashSet<Sound> m_soundsToStopPoll = new HashSet<Sound>();

        public static bool IsAudioInitilized
        {
            get;
            private set;
        }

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

        internal static void Initialize()
        {
            try
            {
#if android
                new AudioContext();
#else
#if !NOGUI
                string environmentVariable = Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.Process);
                string fullPath = Path.GetFullPath(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));
                string path = Environment.Is64BitProcess ? "x64" : "x86";
                string str = Path.Combine(fullPath, "OpenAL", path);
                Environment.SetEnvironmentVariable("PATH", str + ";" + environmentVariable, EnvironmentVariableTarget.Process);
                new AudioContext();
#endif
#endif
                IsAudioInitilized = true;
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
#if !NOGUI
            foreach (Sound item in m_soundsToStopPoll)
            {
                if (item.m_source != 0 && item.State == SoundState.Playing && AL.GetSourceState(item.m_source) == ALSourceState.Stopped)
                {
                    m_soundsToStop.Add(item);
                }
            }
            foreach (Sound item2 in m_soundsToStop)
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
            AL.Listener(ALListenerf.Gain, volume);
#endif
        }

        internal static void CheckALError()
        {
#if !NOGUI
            ALError error = AL.GetError();
            if (error != 0)
            {
                throw new InvalidOperationException(AL.GetErrorString(error));
            }
#endif
        }
    }
}
