using Engine;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
namespace Game.NetWork
{
	public class TerrainSerializerNet : TerrainSerializer22
	{

		public TerrainSerializerNet(Terrain terrain)
		{
			m_terrain = terrain;
			string path = Storage.CombinePaths("app:/", "NetChunks.tmp");
			if (!Storage.FileExists(path))
			{
				m_stream = Storage.OpenFile(path, OpenFileMode.Create);
			}
			else
			{
				m_stream = Storage.OpenFile(path, OpenFileMode.Create);
				m_stream.SetLength(0);
			}
			for (int i = 0; i < 65537; i++)
			{
				WriteTOCEntry(m_stream, 0, 0, -1);
			}
		}

		public void InvalidateChunk(int chunkX, int chunkZ)
        {
			m_chunkOffsets.Remove(new Point2(chunkX, chunkZ));
        }
	}
}
