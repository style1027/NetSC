using Engine;
using System;
using System.Collections.Generic;
using System.IO;

namespace Game
{
    public class TerrainSerializer221 : IDisposable
    {
        public Terrain m_terrain;
        public string DirectoryName;

        public TerrainSerializer221(Terrain terrain, string directoryName)
        {
            m_terrain = terrain;
            directoryName = Storage.CombinePaths(directoryName, "Chunks");
            if (!Storage.DirectoryExists(directoryName))
            {
                Storage.CreateDirectory(directoryName);
            }
            DirectoryName = directoryName;

        }
        public bool LoadChunk(TerrainChunk chunk)
        {
            return LoadChunkBlocks(chunk);
        }
        public void SaveChunk(TerrainChunk chunk)
        {
            if (chunk.State > TerrainChunkState.InvalidContents4 && chunk.ModificationCounter > 0)
            {
                SaveChunkBlocks(chunk);
                chunk.ModificationCounter = 0;
            }
        }
        /// <summary>
        /// 让区块无效化
        /// </summary>
        /// <param name="CoordX"></param>
        /// <param name="CoordY"></param>
        public void InvalidateChunk(int CoordX,int CoordY) {
            if (IsChunkGenerated(new Point2(CoordX, CoordY), out string readfile)) {
                Storage.DeleteFile(readfile);
            }
        }
        public virtual void Dispose()
        {

        }
        public bool IsChunkGenerated(Point2 point,out string readFile) {
            readFile = Storage.CombinePaths(DirectoryName, $"{Locker.Encrypt(point.ToString())}.dat");
            return Storage.FileExists(readFile);
        }

        /// <summary>
        /// StreamΪChunk
        /// </summary>
        /// <param name="chunk"></param>
        /// <returns></returns>
        public bool LoadChunkBlocks(TerrainChunk chunk)
        {
            try
            {
                if (IsChunkGenerated(chunk.Coords,out string readFile))
                {
                    using (Stream stream = Storage.OpenFile(readFile, OpenFileMode.CreateOrOpen))
                    {
                        using (Stream memory = ModsManager.StreamDecompress(stream))
                        {
                            var binaryReader = new BinaryReader(memory);
                            int CellsCount = binaryReader.ReadInt32();
                            for (int i = 0; i < CellsCount; i++)
                            {
                                chunk.Cells[i] = binaryReader.ReadInt32();
                            }
                            int ShaftsCount = binaryReader.ReadInt32();

                            for (int i = 0; i < ShaftsCount; i++)
                            {
                                chunk.Shafts[i] = binaryReader.ReadInt32();
                            }

                        }
                    }
                    return true;
                }
                else
                {
                    return false;
                }

            }
            catch (Exception e)
            {
                return false;
            }

        }
        /// <summary>
        /// ChunkΪStream
        /// </summary>
        /// <param name="chunk"></param>
        public void SaveChunkBlocks(TerrainChunk chunk)
        {
            string saveFile = Storage.CombinePaths(DirectoryName, $"{Locker.Encrypt(chunk.Coords.ToString())}.dat");
            bool fileExists = Storage.FileExists(saveFile);
            try
            {

                if (fileExists == false)
                {
                    Stream stream = Storage.OpenFile(saveFile, OpenFileMode.Create);
                    stream.Close();
                }
                using (Stream stream = Storage.OpenFile(saveFile, OpenFileMode.ReadWrite))
                {
                    using (var streamSave = new MemoryStream())
                    {
                        var binaryWriter = new BinaryWriter(streamSave);
                        binaryWriter.Write(chunk.Cells.Length);
                        for (int i = 0; i < chunk.Cells.Length; i++)
                        {
                            binaryWriter.Write(chunk.Cells[i]);
                        }
                        binaryWriter.Write(chunk.Shafts.Length);
                        for (int i = 0; i < chunk.Shafts.Length; i++)
                        {
                            binaryWriter.Write(chunk.Shafts[i]);
                        }
                        ModsManager.StreamCompress(stream, streamSave);
                    }
                }


            }
            catch (Exception e)
            {
                if (fileExists) Storage.DeleteFile(saveFile);
            }
        }

    }
}
