#if android
using Android.Media;
#endif
using OpenTK.Audio.OpenAL;
using System;

namespace Engine.Audio
{
    public abstract class BaseSound : IDisposable
    {
        private float m_volume = 1f;

        private float m_pitch = 1f;

        private float m_pan;

        internal object m_stateSync = new object();

        internal bool m_isLooped;

        internal bool m_disposeOnStop;

        internal int m_source;
#if android
        internal AudioTrack m_audioTrack;
#endif
        internal int m_stopPosition = -1;

        public SoundState State
        {
            get;
            internal set;
        }

        public int ChannelsCount
        {
            get;
            internal set;
        }

        public int SamplingFrequency
        {
            get;
            internal set;
        }

        public float Volume
        {
            get
            {
                return m_volume;
            }
            set
            {
                value = MathUtils.Saturate(value);
                if (value != m_volume)
                {
                    InternalSetVolume(value);
                    m_volume = value;
                }
            }
        }

        public float Pitch
        {
            get
            {
                return m_pitch;
            }
            set
            {
                value = MathUtils.Clamp(value, 0.5f, 2f);
                if (value != m_pitch)
                {
                    InternalSetPitch(value);
                    m_pitch = value;
                }
            }
        }

        public float Pan
        {
            get
            {
                return m_pan;
            }
            set
            {
                if (ChannelsCount == 1)
                {
                    value = MathUtils.Clamp(value, -1f, 1f);
                    if (value != m_pan)
                    {
                        InternalSetPan(value);
                        m_pan = value;
                    }
                }
            }
        }

        public bool IsLooped
        {
            get
            {
                return m_isLooped;
            }
            set
            {
                lock (m_stateSync)
                {
                    if (State == SoundState.Stopped)
                    {
                        m_isLooped = value;
                    }
                }
            }
        }

        public bool DisposeOnStop
        {
            get
            {
                return m_disposeOnStop;
            }
            set
            {
                lock (m_stateSync)
                {
                    if (State == SoundState.Stopped)
                    {
                        m_disposeOnStop = value;
                    }
                }
            }
        }

        public void Play()
        {
#if !NOGUI
            if (!GUIManager.IsNoGUIMode)
            {
                lock (m_stateSync)
                {
                    if (State == SoundState.Stopped || State == SoundState.Paused)
                    {
                        State = SoundState.Playing;
                        InternalPlay();
                    }
                }
            }
#endif
        }

        public void Pause()
        {
            lock (m_stateSync)
            {
                if (State == SoundState.Playing)
                {
                    State = SoundState.Paused;
                    InternalPause();
                }
            }
        }

        public void Stop()
        {
            if (m_disposeOnStop)
            {
                Dispose();
            }
            lock (m_stateSync)
            {
                if (State == SoundState.Playing || State == SoundState.Paused)
                {
                    State = SoundState.Stopped;
                    InternalStop();
                }
            }
        }

        public virtual void Dispose()
        {
            if (State != SoundState.Disposed)
            {
                State = SoundState.Disposed;
                InternalDispose();
            }
        }

        internal BaseSound()
        {
#if android
            if (Mixer.UseAudioCrack)
            {
                Mixer.m_soundsToStopPoll.Add(this);
            }
#endif
            if (!Mixer.UseAudioCrack)
            {
                if (Mixer.IsAudioInitilized)
                {
                    m_source = AL.GenSource();
                    Mixer.CheckALError();
                    AL.DistanceModel(ALDistanceModel.None);
                    Mixer.CheckALError();
                }
            }
        }
        public static void CalculateStereoVolumes(float volume, float pan, out float left, out float right)
        {
            left = volume * MathUtils.Saturate(0f - pan + 1f);
            right = volume * MathUtils.Saturate(pan + 1f);
        }

        public void InternalSetVolume(float volume)
        {
#if android
            if (m_audioTrack != null)
            {
                CalculateStereoVolumes(volume * Mixer.MasterVolume, Pan, out float left, out float right);//
				Mixer.CheckTrackStatus(m_audioTrack.SetStereoVolume(left, right));
			}
#endif
            if (m_source != 0)
            {
                AL.Source(m_source, ALSourcef.Gain, volume);
                Mixer.CheckALError();
            }
        }

        protected void InternalSetPitch(float pitch)
        {
#if android
            if (m_audioTrack != null)
            {
                int x = (int)((float)SamplingFrequency * pitch);
                x = MathUtils.Min(x, 2 * AudioTrack.GetNativeOutputSampleRate(Stream.Music));
                Mixer.CheckTrackStatus((TrackStatus)m_audioTrack.SetPlaybackRate(x));
			}
#endif
            if (m_source != 0)
            {
                AL.Source(m_source, ALSourcef.Pitch, pitch);
                Mixer.CheckALError();
            }
        }

        protected void InternalSetPan(float pan)
        {
#if android
            if (m_audioTrack != null)
            {
                CalculateStereoVolumes(Volume, pan, out float left, out float right);
                Mixer.CheckTrackStatus(m_audioTrack.SetStereoVolume(left, right));
			}
#endif
            if (m_source != 0)
            {
                float value = 0f;
                float value2 = -0.1f;
                AL.Source(m_source, ALSource3f.Position, pan, value, value2);
                Mixer.CheckALError();
            }
        }

        internal abstract void InternalPlay();

        internal abstract void InternalPause();

        internal abstract void InternalStop();

        internal virtual void InternalDispose()
        {
#if android
			if (m_audioTrack != null)
            {
                m_audioTrack.Pause();
                m_audioTrack.Release();
                m_audioTrack.Dispose();
                m_audioTrack = null;
                Mixer.m_soundsToStopPoll.Remove(this);
            }
#endif
            if (m_source != 0)
            {
                AL.SourceStop(m_source);
                Mixer.CheckALError();
                AL.DeleteSource(m_source);
                Mixer.CheckALError();
                m_source = 0;
            }
        }
    }
}
