using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Engine;

namespace Game;

public class TerrainSerializer23 : IDisposable
{
    public interface IStorage : IDisposable
    {
        void Open(string directoryName, string suffix);

        int Load(Point2 coords, byte[] buffer);

        void Save(Point2 coords, byte[] buffer, int size);

        bool Exists(Point2 coords);
    }

    public class RegionFileStorage : IStorage, IDisposable
    {
        private struct DirectoryEntry
        {
            public int Offset;

            public int Size;
        }

        private const int MaxOpenedStreams = 100;

        private const int ExtraSpaceBytes = 1024;

        private const int RegionDataOffset = 2052;

        private static uint RegionMagic = MakeFourCC("RGN1");

        private static uint RegionChunkMagic = MakeFourCC("CHK1");

        private string RegionsDirectoryName;

        private string TmpFilePath;

        private Dictionary<Point2, Stream> StreamsByRegion = new Dictionary<Point2, Stream>();

        private Queue<Stream> OpenedStreams = new Queue<Stream>();

        private TerrainSerializer23 terrainSerializer;

        private object m_lock = new object();

        public void Dispose()
        {
            while (OpenedStreams.Count > 0)
            {
                OpenedStreams.Dequeue().Dispose();
            }
        }

        public RegionFileStorage(TerrainSerializer23 terrainSerializer23)
        {
            terrainSerializer = terrainSerializer23;
        }

        public void Open(string directoryName, string suffix)
        {
            RegionsDirectoryName = Storage.CombinePaths(directoryName, "Regions" + suffix);
            Storage.CreateDirectory(RegionsDirectoryName);
            TmpFilePath = Storage.CombinePaths(RegionsDirectoryName, "tmp");
            Storage.DeleteFile(TmpFilePath);
            foreach (string item in Storage.ListFileNames(RegionsDirectoryName))
            {
                if (Storage.GetExtension(item) == ".new")
                {
                    string text = Storage.CombinePaths(RegionsDirectoryName, item);
                    string text2 = Storage.ChangeExtension(text, "");
                    if (!Storage.FileExists(text2))
                    {
                        Storage.MoveFile(text, text2);
                    }
                    else
                    {
                        Storage.DeleteFile(text);
                    }
                }
            }
        }

        /// <summary>
        /// 从 Region 文件中加载一个 Chunk 数据块
        /// </summary>
        /// <param name="coords"> 坐标 </param>
        /// <param name="buffer"> Chunk 数据块缓冲区 </param>
        /// <returns> 读取到的字节数, -1 代表加载错误 </returns>
        public int Load(Point2 coords, byte[] buffer)
        {
            lock (m_lock)
            {
                var region = new Point2(coords.X >> 4, coords.Y >> 4);
                var chunkPosition = new Point2(coords.X & 0xF, coords.Y & 0xF);
                using var regionStream = GetRegionStream(region, createNew: false);
                if (regionStream != null)
                {
                    using var reader = new BinaryReader(regionStream, Encoding.UTF8, leaveOpen: true);
                    var directoryEntry = ReadDirectoryEntry(reader, chunkPosition);

                    if (directoryEntry.Offset > 0)
                    {
                        ReadData(reader, directoryEntry.Offset, buffer, directoryEntry.Size);
                        return directoryEntry.Size;
                    }
                }

                return -1;
            }
        }

        /// <summary>
        /// 保存一个 Chunk 数据块到 Region 文件，如果文件不存在，则创建，存在则更新
        /// </summary>
        /// <param name="coords"> 坐标 </param>
        /// <param name="buffer"> Chunk 数据块缓冲区 </param>
        /// <param name="size"> 缓冲区大小 </param>
        public void Save(Point2 coords, byte[] buffer, int size)
        {
            var region = new Point2(coords.X >> 4, coords.Y >> 4);
            var chunkPosition = new Point2(coords.X & 0xF, coords.Y & 0xF);
            var regionStream = GetRegionStream(region, createNew: true);
            string newRegionFileName = null;

            using var reader = new BinaryReader(regionStream, Encoding.UTF8, leaveOpen: true);
            using var writer = new BinaryWriter(regionStream, Encoding.UTF8, leaveOpen: true);

            var chunkIndex = chunkPosition.X + 16 * chunkPosition.Y;
            var entries = ReadDirectoryEntries(reader);
            var directoryEntry = entries[chunkIndex];

            DirectoryEntry entry;
            // 如果 Offset > 0 说明已存在的 Chunk, 准备更新 Region 文件中的 Chunk 数据块
            if (directoryEntry.Offset > 0)
            {
                // 查找下一个 Chunk 数据块用于计算当前更新数据块的真实大小 realChunkSize
                var nextChunkIndex = FindNextEntryIndex(entries, chunkIndex);
                // 下一个数据块的索引如果 >= 0 说明当前数据块不是最后一个数据块, 准备更新当前数据块，
                if (nextChunkIndex >= 0)
                {
                    // 计算数据块的真实大小，下一个数据块 - 当前数据块 - Chunk魔数标识(4 Byte)
                    var realChunkSize = entries[nextChunkIndex].Offset - directoryEntry.Offset - 4;
                    // 如果新的数据的大小小于当前数据块的真实大小，直接覆盖原数据，并调整当前 Chunk 数据块的大小 Size
                    if (size <= realChunkSize)
                    {
                        WriteData(writer, directoryEntry.Offset, buffer, size);
                        entry = new DirectoryEntry
                        {
                            Offset = directoryEntry.Offset,
                            Size = size
                        };
                        WriteDirectoryEntry(writer, chunkPosition, entry);
                        regionStream.Flush();
                    }
                    // 如果更新数据块的尺寸大于当前数据块的真实大小，则创建新的 Region 文件并在处理完更新和复制
                    // 旧 Region 文件中的 Chunk 数据块之后，替换旧的 Region 文件
                    else
                    {
                        // 新的 Region 文件名
                        newRegionFileName = GetRegionPath(region);
                        using var stream = Storage.OpenFile(TmpFilePath, OpenFileMode.Create);
                        using var binaryWriter = new BinaryWriter(stream);

                        var newEntries = new DirectoryEntry[entries.Length];

                        // Region 文件 Chunk 数据块默认的最小偏移
                        var localRegionDataOffset = RegionDataOffset;
                        for (var i = 0; i < entries.Length; i++)
                        {
                            // 索引 i 等于当前 chunkIndex，更新当前的 Chunk 数据块映射条目的偏移和大小
                            if (i == chunkIndex)
                            {
                                newEntries[i].Offset = localRegionDataOffset;
                                newEntries[i].Size = size;
                                // 增加一定的余量的 Chunk 数据块的真实大小，以避免频繁的重建 Region 文件
                                localRegionDataOffset += CalculateIdealEntrySpace(newEntries[i].Size);
                            }
                            // 否则，将偏移 > 0 的数据块 Chunk 数据块映射条目的偏移和大小修正
                            else if (entries[i].Offset > 0)
                            {
                                newEntries[i].Offset = localRegionDataOffset;
                                newEntries[i].Size = entries[i].Size;
                                // 增加一定的余量的 Chunk 数据块的真实大小，以避免频繁的重建 Region 文件
                                localRegionDataOffset += CalculateIdealEntrySpace(newEntries[i].Size);
                            }
                        }

                        ResizeStream(stream, localRegionDataOffset);
                        binaryWriter.Write(RegionMagic);

                        // 写入 Chunk 数据块映射表
                        WriteDirectoryEntries(binaryWriter, newEntries);

                        var buffer2 = new byte[entries.Max(e => e.Size)];
                        for (var j = 0; j < entries.Length; j++)
                        {
                            // 索引 i 等于当前 chunkIndex，根据 Chunk 数据块映射条目的偏移和大小更新数据块
                            if (j == chunkIndex)
                            {
                                WriteData(binaryWriter, newEntries[j].Offset, buffer, size);
                            }
                            // 否则，将偏移 > 0 的数据块 Chunk 数据块根据映射条目的偏移和大小复制到新的 Region 文件
                            else if (entries[j].Offset > 0)
                            {
                                ReadData(reader, entries[j].Offset, buffer2, entries[j].Size);
                                WriteData(binaryWriter, newEntries[j].Offset, buffer2, newEntries[j].Size);
                            }
                        }
                    }
                }
                // 下一个数据 < 0，一般是 -1 代表是最后一个 Chunk 数据块，直接往 Region 文件的末尾写入数据，并更新数据块的 Size
                // 同时，增加最后一个数据块的真实大小备用
                else
                {
                    if (directoryEntry.Offset + 4 + size > regionStream.Length)
                    {
                        ResizeStream(regionStream, directoryEntry.Offset + CalculateIdealEntrySpace(size));
                    }

                    WriteData(writer, directoryEntry.Offset, buffer, size);
                    entry = new DirectoryEntry
                    {
                        Offset = directoryEntry.Offset,
                        Size = size
                    };

                    // 写入单个 Chunk 数据块映射条目
                    WriteDirectoryEntry(writer, chunkPosition, entry);
                    regionStream.Flush();
                }
            }
            // 如果 Offset <= 0 说明该 Chunk 数据块不存在，直接往 Region 文件的末尾写入新的 Region 数据块
            else
            {
                var regionSize = (int)regionStream.Length;
                ResizeStream(regionStream, regionSize + CalculateIdealEntrySpace(size));
                WriteData(writer, regionSize, buffer, size);
                entry = new DirectoryEntry
                {
                    Offset = regionSize,
                    Size = size
                };

                // 写入单个 Chunk 数据块映射条目
                WriteDirectoryEntry(writer, chunkPosition, entry);
                regionStream.Flush();
            }

            // 如果新的 Region 文件名称不为空，说明有新的 Region 文件生成，需要提替换旧的 Region 文件
            if (!string.IsNullOrEmpty(newRegionFileName))
            {
                regionStream.Dispose();
                var text2 = newRegionFileName + ".new";
                Storage.MoveFile(TmpFilePath, text2);
                Storage.MoveFile(text2, newRegionFileName);
            }
        }

        private string GetRegionPath(Point2 region)
        {
            return string.Format("{0}/Region {1},{2}.dat", new object[3] { RegionsDirectoryName, region.X, region.Y });
        }

        private Stream GetRegionStream(Point2 region, bool createNew)
        {
            if (!StreamsByRegion.TryGetValue(region, out var value) || value == null || !value.CanRead)
            {
                string regionPath = GetRegionPath(region);
                if (Storage.FileExists(regionPath))
                {
                    value = Storage.OpenFile(regionPath, OpenFileMode.ReadWrite);
                    using (BinaryReader binaryReader = new BinaryReader(value, Encoding.UTF8, leaveOpen: true))
                    {
                        if (binaryReader.ReadUInt32() != RegionMagic)
                        {
                            throw new InvalidOperationException($"Invalid region file {region} magic.");
                        }
                    }

                    OpenedStreams.Enqueue(value);
                }
                else if (createNew)
                {
                    value = Storage.OpenFile(regionPath, OpenFileMode.Create);
                    OpenedStreams.Enqueue(value);
                    using (BinaryWriter binaryWriter = new BinaryWriter(value, Encoding.UTF8, leaveOpen: true))
                    {
                        binaryWriter.Write(RegionMagic);
                        WriteDirectoryEntries(binaryWriter, new DirectoryEntry[512]);
                    }
                }
                else
                {
                    value = null;
                }

                StreamsByRegion[region] = value;
                while (OpenedStreams.Count > MaxOpenedStreams)
                {
                    OpenedStreams.Dequeue().Dispose();
                }
            }

            return value;
        }

        private static void ReadData(BinaryReader reader, int offset, byte[] buffer, int size)
        {
            reader.BaseStream.Position = offset;
            if (reader.ReadUInt32() != RegionChunkMagic)
            {
                throw new InvalidOperationException("Invalid region file chunk magic.");
            }

            if (reader.BaseStream.Read(buffer, 0, size) != size)
            {
                throw new InvalidOperationException("Region file is truncated.");
            }
        }

        private static DirectoryEntry ReadDirectoryEntry(BinaryReader reader)
        {
            DirectoryEntry result = default(DirectoryEntry);
            result.Offset = reader.ReadInt32();
            result.Size = reader.ReadInt32();
            if (result.Size < 0 || result.Size > 2097152)
            {
                throw new InvalidOperationException(
                    "Region file entry size out of bounds, likely corrupt region file.");
            }

            return result;
        }

        private static DirectoryEntry ReadDirectoryEntry(BinaryReader reader, Point2 chunk)
        {
            int num = chunk.X + 16 * chunk.Y;
            reader.BaseStream.Position = 4 + num * 8;
            return ReadDirectoryEntry(reader);
        }

        private static DirectoryEntry[] ReadDirectoryEntries(BinaryReader reader)
        {
            reader.BaseStream.Position = 4L;
            DirectoryEntry[] array = new DirectoryEntry[512];
            for (int i = 0; i < 256; i++)
            {
                //if (i == 253)
                //{
                //    int a = 1;
                //}
                array[i] = ReadDirectoryEntry(reader);
            }

            return array;
        }

        private static void WriteData(BinaryWriter writer, int offset, byte[] buffer, int size)
        {
            writer.BaseStream.Position = offset;
            writer.Write(RegionChunkMagic);
            writer.BaseStream.Write(buffer, 0, size);
        }

        private static void WriteDirectoryEntry(BinaryWriter writer, DirectoryEntry entry)
        {
            writer.Write(entry.Offset);
            writer.Write(entry.Size);
        }

        private static void WriteDirectoryEntry(BinaryWriter writer, Point2 chunk, DirectoryEntry entry)
        {
            int num = chunk.X + 16 * chunk.Y;
            writer.BaseStream.Position = 4 + num * 8;
            WriteDirectoryEntry(writer, entry);
        }

        private static void WriteDirectoryEntries(BinaryWriter writer, DirectoryEntry[] entries)
        {
            writer.BaseStream.Position = 4L;
            for (int i = 0; i < 256; i++)
            {
                WriteDirectoryEntry(writer, entries[i]);
            }
        }

        private static void ResizeStream(Stream stream, int size)
        {
            if (size > 268435456)
            {
                throw new InvalidOperationException("Region file too large.");
            }

            stream.SetLength(size);
        }

        private static int FindNextEntryIndex(DirectoryEntry[] entries, int index)
        {
            int result = -1;
            int num = int.MaxValue;
            for (int i = 0; i < entries.Length; i++)
            {
                int num2 = entries[i].Offset - entries[index].Offset;
                if (num2 > 0 && num2 < num)
                {
                    num = num2;
                    result = i;
                }
            }

            return result;
        }

        private static int CalculateIdealEntrySpace(int size)
        {
            return size + ExtraSpaceBytes + 4;
        }

        private static uint MakeFourCC(string s)
        {
            return ((uint)s[3] << 24) | ((uint)s[2] << 16) | ((uint)s[1] << 8) | s[0];
        }

        public bool Exists(Point2 coords)
        {
            lock (m_lock)
            {
                bool exists = false;
                Point2 region = new Point2(coords.X >> 4, coords.Y >> 4);
                Point2 chunk = new Point2(coords.X & 0xF, coords.Y & 0xF);
                Stream regionStream = GetRegionStream(region, createNew: false);
                if (regionStream != null)
                {
                    using (BinaryReader reader = new BinaryReader(regionStream, Encoding.UTF8, leaveOpen: true))
                    {
                        DirectoryEntry directoryEntry = ReadDirectoryEntry(reader, chunk);
                        if (directoryEntry.Offset > 0)
                        {
                            exists = true;
                        }
                    }
                }

                return exists;
            }
        }
    }


    private const int WorstCaseChunkDataSize = 1049600; //524800

    private object m_lock = new object();

    public IStorage m_storage;

    private byte[] m_storageBuffer = new byte[WorstCaseChunkDataSize];

    private byte[] m_compressBuffer = new byte[WorstCaseChunkDataSize];

    public TerrainSerializer23(string directoryName, string suffix = "")
    {
        m_storage = new RegionFileStorage(this);
        m_storage.Open(directoryName, suffix);
    }

    public TerrainSerializer23()
    {
    }

    public bool LoadChunk(TerrainChunk chunk)
    {
        return LoadChunkData(chunk);
    }

    public void SaveChunk(TerrainChunk chunk)
    {
        if (chunk.State > TerrainChunkState.InvalidContents4 && chunk.ModificationCounter > 0)
        {
            SaveChunkData(chunk);
            chunk.ModificationCounter = 0;
        }
    }

    public bool LoadChunkData(TerrainChunk chunk)
    {
        lock (m_lock)
        {
            _ = Time.RealTime;
            try
            {
                int num = m_storage.Load(chunk.Coords, m_storageBuffer);
                if (num < 0)
                {
                    return false;
                }

                DecompressChunkData(chunk, m_storageBuffer, num);
            }
            catch (Exception e)
            {
                Log.Error(ExceptionManager.MakeFullErrorMessage(string.Format("Error loading chunk ({0},{1},{2},{3}).",
                    new object[4]
                    {
                        chunk.Coords.X,
                        chunk.Coords.Y,
                        chunk.Origin.X,
                        chunk.Origin.Y
                    }), e));
            }

            _ = Time.RealTime;
            return true;
        }
    }

    public void SaveChunkData(TerrainChunk chunk)
    {
        lock (m_lock)
        {
            _ = Time.RealTime;
            try
            {
                int size = CompressChunkData(chunk, m_storageBuffer);
                m_storage.Save(chunk.Coords, m_storageBuffer, size);
            }
            catch (Exception e)
            {
                Log.Error(ExceptionManager.MakeFullErrorMessage(string.Format("Error saving chunk ({0},{1},{2},{3}).",
                    new object[4]
                    {
                        chunk.Coords.X,
                        chunk.Coords.Y,
                        chunk.Origin.X,
                        chunk.Origin.Y
                    }), e));
            }

            _ = Time.RealTime;
        }
    }

    public virtual void Dispose()
    {
        Utilities.Dispose(ref m_storage);
    }

    private int CompressChunkData(TerrainChunk chunk, byte[] buffer)
    {
        int num = 0;
        for (int i = 0; i < 16; i++)
        {
            for (int j = 0; j < 16; j++)
            {
                long shaftValueFast = chunk.GetShaftValueFast(i, j);
                m_compressBuffer[num++] = (byte)((Terrain.ExtractTemperature(shaftValueFast) << 4) |
                                                 Terrain.ExtractHumidity(shaftValueFast));
            }
        }

        if (num >= m_compressBuffer.Length)
        {
            throw new InvalidOperationException("Compression buffer overflow.");
        }

        int num2 = 0;
        int num3 = -1;
        for (int k = 0; k < 512; k++)
        {
            for (int l = 0; l < 16; l++)
            {
                for (int m = 0; m < 16; m++)
                {
                    int num4 = Terrain.ReplaceLight(chunk.GetCellValueFast(m, k, l), 0);
                    if (num2 == 0)
                    {
                        num3 = num4;
                        num2 = 1;
                        continue;
                    }

                    if (num4 != num3)
                    {
                        num = WriteRleValueToBuffer(m_compressBuffer, num, num3, num2);
                        num3 = num4;
                        num2 = 1;
                        continue;
                    }

                    num2++;
                    if (num2 == 271)
                    {
                        num = WriteRleValueToBuffer(m_compressBuffer, num, num3, num2);
                        num2 = 0;
                    }
                }
            }
        }

        if (num2 > 0)
        {
            num = WriteRleValueToBuffer(m_compressBuffer, num, num3, num2);
        }

        using (MemoryStream memoryStream = new MemoryStream(buffer))
        {
            using (DeflateStream deflateStream =
                   new DeflateStream(memoryStream, CompressionLevel.Fastest, leaveOpen: true))
            {
                deflateStream.Write(m_compressBuffer, 0, num);
            }

            return (int)memoryStream.Position;
        }
    }

    private void DecompressChunkData(TerrainChunk chunk, byte[] buffer, int size)
    {
        using (DeflateStream deflateStream =
               new DeflateStream(new MemoryStream(buffer, 0, size), CompressionMode.Decompress))
        {
            size = deflateStream.Read(m_compressBuffer, 0, m_compressBuffer.Length);
            if (size == m_compressBuffer.Length)
            {
                throw new InvalidOperationException("Deflate buffer overflow.");
            }
        }

        int num = 0;
        for (int i = 0; i < 16; i++)
        {
            for (int j = 0; j < 16; j++)
            {
                byte b = m_compressBuffer[num++];
                long value = Terrain.ReplaceTemperature(Terrain.ReplaceHumidity(0, b & 0xF), b >> 4);
                chunk.SetShaftValueFast(i, j, value);
            }
        }

        int num2 = 0;
        int num3 = 0;
        int num4 = 0;
        while (num < size)
        {
            num = ReadRleValueFromBuffer(m_compressBuffer, num, out var value2, out var count);
            for (int k = 0; k < count; k++)
            {
                chunk.SetCellValueFast(num2, num3, num4, value2);
                num2++;
                if (num2 >= 16)
                {
                    num2 = 0;
                    num4++;
                    if (num4 >= 16)
                    {
                        num4 = 0;
                        num3++;
                    }
                }
            }
        }

        if (num2 != 0 || (num3 != 512 && num3 != 256) || num4 != 0)
        {
            throw new InvalidOperationException("Corrupt chunk data.");
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ReadIntFromBuffer(byte[] buffer, int i)
    {
        return buffer[i] + (buffer[i + 1] << 8) + (buffer[i + 2] << 16) + (buffer[i + 3] << 24);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ReadRleValueFromBuffer(byte[] buffer, int i, out int value, out int count)
    {
        int value2 = ReadIntFromBuffer(buffer, i);
        int num = Terrain.ExtractLight(value2);
        value = Terrain.ReplaceLight(value2, 0);
        if (num < 15)
        {
            count = num + 1;
            return i + 4;
        }

        count = buffer[i + 4] + 16;
        return i + 5;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void WriteIntToBuffer(byte[] buffer, int i, int data)
    {
        buffer[i] = (byte)data;
        buffer[i + 1] = (byte)(data >> 8);
        buffer[i + 2] = (byte)(data >> 16);
        buffer[i + 3] = (byte)(data >> 24);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int WriteRleValueToBuffer(byte[] buffer, int i, int value, int count)
    {
        if (count < 16)
        {
            int data = Terrain.ReplaceLight(value, count - 1);
            WriteIntToBuffer(buffer, i, data);
            return i + 4;
        }

        if (count <= 271)
        {
            int data2 = Terrain.ReplaceLight(value, 15);
            WriteIntToBuffer(buffer, i, data2);
            buffer[i + 4] = (byte)(count - 16);
            return i + 5;
        }

        throw new InvalidOperationException("Count too large.");
    }
}
