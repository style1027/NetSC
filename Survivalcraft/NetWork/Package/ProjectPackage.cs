using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GameEntitySystem;

namespace Game.NetWork.Packages
{
    public class ProjectPackage : IPackage
    {

        public byte ID => (byte)PacketType.Entity;
        public Client To { get; set; }
        public Client Except { get; set; }

        public string m_projectXml;
        public byte[] m_blockTexture;
        public bool m_hasBlockTexture;

        public ProjectPackage()
        {
        }
        public ProjectPackage(string ProjectXml, byte[] BlockTexture)
        {
            m_projectXml = ProjectXml;
            m_blockTexture = BlockTexture;
            m_hasBlockTexture = m_blockTexture != null;
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_projectXml);
            writer.Write(m_hasBlockTexture);
            if (m_hasBlockTexture)
            {
                writer.Write(m_blockTexture.Length);
                writer.Write(m_blockTexture);
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_projectXml = reader.ReadString();
            m_hasBlockTexture = reader.ReadBoolean();
            if (m_hasBlockTexture)
            {
                int len = reader.ReadInt32();
                m_blockTexture = reader.ReadBytes(len);
            }
            else m_blockTexture = null;
            var loading = ScreensManager.FindScreen<GameLoadingScreen>("GameLoading");
            loading.SetLoadData(m_projectXml, m_blockTexture);
        }
    }
}
