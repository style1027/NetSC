using Engine;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
namespace Game.NetWork
{
	public class TerrainSerializerNet : TerrainSerializer221
	{
		public TerrainSerializerNet(Terrain terrain) : base(terrain, Storage.CombinePaths(ModsManager.ModsPath,"NetChunk"))
		{

		}
		public override void Dispose()
		{
			ModsManager.DeleteDirectory(DirectoryName, DirectoryName);
		}

	}
}
