using Engine;
using System;
using System.Collections.Generic;
using System.IO;

namespace Game.NetWork
{
	public class TerrainSerializerNet : TerrainSerializer22
	{

		public TerrainSerializerNet(Terrain terrain)
		{
			m_terrain = terrain;
			//仿造一个stream
			m_stream = new MemoryStream();
		}

	}
}
