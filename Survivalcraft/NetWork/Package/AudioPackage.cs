using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.NetWork.Packages
{
    public class AudioPackage : IPackage
    {
        public SubsystemAudio.SoundInfo soundInfo;
        public byte ID => (byte)PacketType.Audio;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }

        public AudioPackage()
        {

        }
        public AudioPackage(SubsystemAudio.SoundInfo m_info)
        {
            soundInfo = m_info;
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(soundInfo.Name);
            writer.Write(soundInfo.Pan);
            writer.Write(soundInfo.Pitch);
            writer.Write(soundInfo.Time);
            writer.Write(soundInfo.Volume);
        }
        public void ReadData(PackageStreamReader reader)
        {
            soundInfo = new SubsystemAudio.SoundInfo()
            {
                Name = reader.ReadString(),
                Pan = reader.ReadSingle(),
                Pitch = reader.ReadSingle(),
                Time = reader.ReadDouble(),
                Volume = reader.ReadSingle()
            };
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
        }
    }
}
