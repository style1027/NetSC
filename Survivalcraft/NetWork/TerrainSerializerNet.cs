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
			/*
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
			*/
			m_terrain = terrain;
			string path = Storage.CombinePaths("app:/", "NetChunks.tmp");
			if (!Storage.FileExists(path))
			{
				using (Stream stream = Storage.OpenFile(path, OpenFileMode.Create))
				{
					for (int i = 0; i < 65537; i++)
					{
						WriteTOCEntry(stream, 0, 0, -1);
					}
				}
			}
			else {				
				using (Stream stream = Storage.OpenFile(path, OpenFileMode.ReadWrite))
				{
					stream.SetLength(0);
					for (int i = 0; i < 65537; i++)
					{
						WriteTOCEntry(stream, 0, 0, -1);
					}
				}
			}
		}


	}
}
