using Engine;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
namespace Game.NetWork
{
	public class TerrainSerializerNet : TerrainSerializer22
	{

		public TerrainSerializerNet(Terrain terrain,byte[] data)
		{
			m_terrain = terrain;
			MemoryStream memoryStream = new MemoryStream(data);
			m_stream = memoryStream;


			while (true)
			{
				ReadTOCEntry(m_stream, out int cx, out int cz, out int index);
				if (index >= 0)
				{
					m_chunkOffsets[new Point2(cx, cz)] = 786444 + 263184L * (long)index;
					continue;
				}
				break;
			}
		}

	}
}
