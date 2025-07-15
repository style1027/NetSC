using Engine;
using Engine.Audio;
using System.Collections.Generic;

namespace Game
{
	public static class AudioManager
	{
		public static float MinAudibleVolume => 0.05f * SettingsManager.SoundsVolume;
		public static Dictionary<string, SoundBuffer> BufferCaches = new Dictionary<string, SoundBuffer>();
		public static void PlaySound(string name, float volume, float pitch, float pan)
		{
            if (Program.NoGuiMode)
            {
                return;
            }
#if !NOGUI
            if (SettingsManager.SoundsVolume > 0f)
            {
                if (volume * SettingsManager.SoundsVolume > MinAudibleVolume)
                {
                    if (!BufferCaches.TryGetValue(name, out var buffer))
                    {
                        buffer = ContentManager.Get<SoundBuffer>(name);
                        BufferCaches.Add(name, buffer);
                    }
                    new Sound(buffer, volume * SettingsManager.SoundsVolume, ToEnginePitch(pitch), pan, isLooped: false, disposeOnStop: true).Play();
                }
            }
#endif
        }
        public static void Initialize()
        {
            BufferCaches.Clear();
        }
        public static float ToEnginePitch(float pitch)
		{
			return MathUtils.Pow(2f, pitch);
		}
	}
}
