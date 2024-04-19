using OpenTK.Audio.OpenAL;
using System;

namespace Engine.Audio
{
    public sealed class Sound : BaseSound
    {
        private SoundBuffer m_soundBuffer;
        public bool m_audioTrackCreateAttempted;
        public SoundBuffer SoundBuffer => m_soundBuffer;

        public override void Dispose()
        {
            base.Dispose();
            if (m_soundBuffer != null)
            {
                m_soundBuffer = null;
            }
        }

        internal void Initialize(SoundBuffer soundBuffer)
        {
            if (soundBuffer == null)
            {
                throw new ArgumentNullException("soundBuffer");
            }
            m_soundBuffer = soundBuffer;
        }

        public Sound(SoundBuffer soundBuffer, float volume = 1f, float pitch = 1f, float pan = 0f, bool isLooped = false, bool disposeOnStop = false)
        {
            if (soundBuffer == null)
            {
                throw new ArgumentNullException("soundBuffer");
            }
            if (!Mixer.UseAudioCrack)
            {
                if (Mixer.IsAudioInitilized)
                {
                    AL.Source(m_source, ALSourcei.Buffer, soundBuffer.m_buffer);
                    Mixer.CheckALError();
                }
            }
            Initialize(soundBuffer);
            base.ChannelsCount = soundBuffer.ChannelsCount;
            base.SamplingFrequency = soundBuffer.SamplingFrequency;
            base.Volume = volume;
            base.Pitch = pitch;
            base.Pan = pan;
            base.IsLooped = isLooped;
            base.DisposeOnStop = disposeOnStop;
            Mixer.m_soundsToStopPoll.Add(this);
        }

        internal override void InternalPlay()
        {
#if ANDROID
            if (Mixer.UseAudioCrack)
            {
                if (m_audioTrack == null)
                {
                    if (!m_audioTrackCreateAttempted)
                    {
                        m_audioTrackCreateAttempted = true;
                        m_audioTrack = AudioTrackCache.GetAudioTrack(SoundBuffer, m_isLooped);
                        if (m_audioTrack != null)
                        {
                            m_stopPosition = (m_isLooped ? (-1) : (SoundBuffer.SamplesCount - 1));
                            InternalSetVolume(base.Volume);
                            InternalSetPitch(base.Pitch);
                            InternalSetPan(base.Pan);
                            m_audioTrack.Play();
                        }
                        else if (!m_isLooped)
                        {
                            Stop();
                        }
                    }
                }
                else
                {
                    m_audioTrack.SetPlaybackHeadPosition(m_audioTrack.PlaybackHeadPosition);
                    m_audioTrack.Play();
                }
            }
#endif
            if (!Mixer.UseAudioCrack)
            {
                if (Mixer.IsAudioInitilized)
                {
                    AL.Source(m_source, ALSourceb.Looping, m_isLooped);
                    AL.SourcePlay(m_source);
                    Mixer.CheckALError();
                }
            }
        }

        internal override void InternalPause()
        {
#if ANDROID
            if (Mixer.UseAudioCrack)
            {
                if (m_audioTrack != null)
                {
                    m_audioTrack.Pause();
                }
            }
#endif
            if(!Mixer.UseAudioCrack)
            {
                if (Mixer.IsAudioInitilized)
                {
                    AL.SourcePause(m_source);
                    Mixer.CheckALError();
                }
            }
        }

        internal override void InternalStop()
        {
#if ANDROID
            if (Mixer.UseAudioCrack)
            {
                if (m_audioTrack != null)
                {
                    AudioTrackCache.ReturnAudioTrack(m_audioTrack);
                    m_audioTrack = null;
                }
                m_audioTrackCreateAttempted = false;
            }
#endif
            if(!Mixer.UseAudioCrack)
            {
                if (Mixer.IsAudioInitilized)
                {
                    AL.SourceRewind(m_source);
                    Mixer.CheckALError();
                }
            }
        }

        internal override void InternalDispose()
        {
#if ANDROID
            if (Mixer.UseAudioCrack)
            {
                if (m_audioTrack != null)
                {
                    AudioTrackCache.ReturnAudioTrack(m_audioTrack);
                    m_audioTrack = null;
                }
            }
#endif
            if(!Mixer.UseAudioCrack)
            {
                if (Mixer.IsAudioInitilized)
                {
                    base.InternalDispose();
                    Mixer.m_soundsToStopPoll.Remove(this);
                }
            }
        }
    }
}
