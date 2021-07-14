using Engine;
using Engine.Serialization;
using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using XmlUtilities;
using System.Collections.Generic;
namespace Game
{
    public class VersionConverter22To221 : VersionConverter
    {
        public override string SourceVersion => "2.2";
        public override string TargetVersion => "2.21";
        public override void ConvertProjectXml(XElement projectNode)
        {
            projectNode.Attribute("Version").Value = TargetVersion;
        }
        public override void ConvertWorld(string directoryName)
        {
            string path = Storage.CombinePaths(directoryName, "Project.xml");
            string path2 = Storage.CombinePaths(directoryName, "Project.Old.xml");
            Storage.MoveFile(path, path2);
            var terrain = new Terrain();
            var terrain2 = new Terrain();
            var terrainSerializer22 = new TerrainSerializer22(terrain, directoryName);
            var terrainSerializer221 = new TerrainSerializer221(terrain2, directoryName);
            foreach (var key in terrainSerializer22.m_chunkOffsets)
            {
                var terrainChunk = terrain.AllocateChunk(key.Key.X, key.Key.Y);
                if (terrainSerializer22.LoadChunk(terrainChunk))
                {
                    terrainChunk.State = TerrainChunkState.Valid;
                    terrainChunk.ModificationCounter = 65535;
                    terrainSerializer221.SaveChunk(terrainChunk);
                }
            }
            terrainSerializer22.Dispose();
            terrainSerializer221.Dispose();

            using (Stream stream = Storage.OpenFile(path2, OpenFileMode.Read))
            {
                XElement xElement = XmlUtils.LoadXmlFromStream(stream, null, throwOnError: true);
                ConvertProjectXml(xElement);
                using (Stream stream2 = Storage.OpenFile(path, OpenFileMode.Create))
                {
                    XmlUtils.SaveXmlToStream(xElement, stream2, null, throwOnError: true);
                }
            }
            Storage.DeleteFile(path2);
            Storage.DeleteFile(Storage.CombinePaths(directoryName, "Chunks32h.dat"));
            Storage.DeleteFile(Storage.CombinePaths(directoryName, "Project.bak"));
            Storage.DeleteFile(Storage.CombinePaths(directoryName, "mod.dat"));
        }
    }
}
