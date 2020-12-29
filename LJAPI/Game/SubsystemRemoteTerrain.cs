using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Text;

using LiteNetLib;
using LiteNetLib.Utils;

using TemplatesDatabase;
using GameEntitySystem;
using Engine;

namespace Game
{
    public class RequestChunkPacket
    {
        public int ChunkX { get; set; }
        public int ChunkZ { get; set; }
    }

    public class ChunkDataPacket
    {
        public ChunkData Data { get; set; }
    }

    public class ChunkData : INetSerializable
    {
        public Point2 ChunkCoord;

        private int length;
        private byte[] buffer;

        public static ChunkData EmptyData(Point2 coord)
        {
            return new ChunkData { ChunkCoord = coord, buffer = null, length = 0 };
        }

        public bool IsEmpty => length == 0;

        public void Deserialize(NetDataReader reader)
        {
            ChunkCoord = new Point2(reader.GetInt(), reader.GetInt());
            length = reader.GetInt();
            if (length > 0)
            {
                buffer = new byte[length];
                reader.GetBytes(buffer, length);
            }
        }

        public void Serialize(NetDataWriter writer)
        {
            writer.Put(ChunkCoord.X);
            writer.Put(ChunkCoord.Y);
            writer.Put(length);
            if (length > 0)
            {
                writer.Put(buffer, 0, length);
            }
        }

        public ChunkData Clone()
        {
            byte[] buf;
            if (length > 0)
            {
                buf = new byte[length];
                Buffer.BlockCopy(buffer, 0, buf, 0, buf.Length);
            }
            else
            {
                buf = null;
            }    
            return new ChunkData
            {
                buffer = buf,
                length = length,
                ChunkCoord = ChunkCoord
            };
        }

        public void WriteTo(TerrainChunk chunk)
        {
            Log.Information("WriteTo: buffer.Length " + buffer.Length);
            if (buffer.Length == 0)
                return;
            var reader = new NetDataReader(buffer);
            for (int i = 0; i < chunk.Cells.Length;)
            {
                int count = reader.GetByte();
                int value = reader.GetInt();
                for (int j = 0; j < count; j++)
                {
                    chunk.Cells[i + j] = value;
                }
                i += count;
            }
            for (int i = 0; i < chunk.Shafts.Length;)
            {
                int count = reader.GetByte();
                int value = reader.GetInt();
                for (int j = 0; j < count; j++)
                {
                    chunk.Shafts[i + j] = value;
                }
                i += count;
            }
        }

        public void ReadFrom(NetDataWriter reusable, TerrainChunk chunk)
        {
            ChunkCoord = chunk.Coords;

            reusable.Reset();
            for (int i = 0; i < chunk.Cells.Length;)
            {
                int count = 1;
                int value = chunk.Cells[i];
                i++;
                while (i < chunk.Cells.Length && chunk.Cells[i] == value && count < byte.MaxValue)
                {
                    count++;
                    i++;
                }
                reusable.Put((byte)count);
                reusable.Put(value);
            }
            for (int i = 0; i < chunk.Shafts.Length;)
            {
                int count = 1;
                int value = chunk.Shafts[i];
                i++;
                while (i < chunk.Shafts.Length && chunk.Shafts[i] == value && count < byte.MaxValue)
                {
                    count++;
                    i++;
                }
                reusable.Put((byte)count);
                reusable.Put(value);
            }
            buffer = reusable.Data;
            length = reusable.Length;
        }
    }
     
    public class TerrainDownloader : ITerrainContentsGenerator
    {
        private const double MaxRequestTime = 5;

        private ConcurrentQueue<RequestChunkPacket> packetsToSend = new ConcurrentQueue<RequestChunkPacket>();
        private ConcurrentQueue<ChunkData> recivedPackets = new ConcurrentQueue<ChunkData>();

        private Dictionary<Point2, (double requestTime, TerrainChunk chunk)> chunksToLoad = new Dictionary<Point2, (double requestTime, TerrainChunk chunk)>();

        public ITerrainContentsGenerator Original { get; private set; }

        public int OceanLevel => Original.OceanLevel;

        public TerrainDownloader(ITerrainContentsGenerator original, Project project)
        {
            Original = original;
        }

        public float CalculateHeight(float x, float z)
        {
            return Original.CalculateHeight(x, z);
        }

        public int CalculateHumidity(float x, float z)
        {
            return Original.CalculateHumidity(x, z);
        }

        public float CalculateMountainRangeFactor(float x, float z)
        {
            return Original.CalculateMountainRangeFactor(x, z);
        }

        public float CalculateOceanShoreDistance(float x, float z)
        {
            return Original.CalculateOceanShoreDistance(x, z);
        }

        public int CalculateTemperature(float x, float z)
        {
            return Original.CalculateTemperature(x, z);
        }

        public Vector3 FindCoarseSpawnPosition()
        {
            return Original.FindCoarseSpawnPosition();
        }

        public void SendPendingPacket()
        {
            while (packetsToSend.Count > 0)
            {
                if (packetsToSend.TryDequeue(out RequestChunkPacket result))
                {
                    NetworkManager.SendPacketToAll(result, DeliveryMethod.ReliableOrdered, NetworkManager.PeerStage.Ready);
                }
            }
        }

        public void OnRecivedChunkData(ChunkDataPacket packet, NetPeer peer)
        {
            recivedPackets.Enqueue(packet.Data.Clone());
        }

        public void GenerateChunkContentsPass1(TerrainChunk chunk)
        {
            Log.Information("requesting chunk at: " + chunk.Coords);
            QueueChunkRequest(chunk);
        }

        public void GenerateChunkContentsPass2(TerrainChunk chunk)
        {
            while (recivedPackets.Count > 0)
            {
                if (recivedPackets.TryDequeue(out ChunkData data))
                {
                    if (chunksToLoad.ContainsKey(data.ChunkCoord))
                    {
                        var c = chunksToLoad[data.ChunkCoord].chunk;
                        try
                        {
                            if (data.IsEmpty)
                            {
                                Log.Error("recived empty chunk at: " + data.ChunkCoord);
                                chunksToLoad[data.ChunkCoord] = (double.NegativeInfinity, c);
                            }
                            else
                            {
                                data.WriteTo(c);
                                chunksToLoad[data.ChunkCoord] = (double.NaN, c);
                            }
                        }
                        catch (Exception e)
                        {
                            Log.Error(e);
                            chunksToLoad[data.ChunkCoord] = (double.NegativeInfinity, c);
                        }
                    }
                    else
                    {
                        Log.Error("recived unrequested chunk at: " + data.ChunkCoord);
                    }
                }
            }

            var result = chunksToLoad[chunk.Coords];
            if (double.IsNaN(result.requestTime))
            {
                Log.Information("chunk recived at: " + chunk.Coords);
                chunksToLoad.Remove(chunk.Coords);
                return;
            }
            else if (Time.RealTime - result.requestTime > MaxRequestTime)
            {
                chunksToLoad.Remove(chunk.Coords);
                Log.Information("request timeout for chunk at: " + chunk.Coords);
                QueueChunkRequest(chunk);
            }
            throw new Exception("waiting on chunk: " + chunk.Coords);
        }

        public void GenerateChunkContentsPass3(TerrainChunk chunk)
        {
        }

        public void GenerateChunkContentsPass4(TerrainChunk chunk)
        {
        }

        private void QueueChunkRequest(TerrainChunk chunk)
        {
            chunksToLoad[chunk.Coords] = (Time.RealTime, chunk);
            packetsToSend.Enqueue(new RequestChunkPacket
            {
                ChunkX = chunk.Coords.X,
                ChunkZ = chunk.Coords.Y
            });
        }
    }

    public class TerrainUploader
    {
        private NetDataWriter buffer = new NetDataWriter(true);
        private SubsystemTerrain terrain;
        public readonly Queue<(Point2, NetPeer)> pendingRequests = new Queue<(Point2, NetPeer)>();

        public TerrainUploader(SubsystemTerrain terrain)
        {
            this.terrain = terrain;
        }

        public void Update()
        {
            try
            {
                UploadTerrainStep();
            }
            catch (Exception e)
            {
                Log.Error(e);
            }
        }

        private void UploadTerrainStep()
        {
            if (pendingRequests.Count > 0)
            {
                var pair = pendingRequests.Dequeue();
                var point = pair.Item1;
                var c = terrain.Terrain.GetChunkAtCoords(point.X, point.Y);
                if (c == null)
                {
                    Log.Information("sending empty chunk to remote peer: " + point);
                    NetworkManager.SendPacket(pair.Item2, new ChunkDataPacket
                    {
                        Data = ChunkData.EmptyData(point)
                    }, DeliveryMethod.ReliableOrdered, NetworkManager.PeerStage.Ready);
                }
                else
                {
                    var chunkData = new ChunkData();
                    chunkData.ReadFrom(buffer, c);
                    var packet = new ChunkDataPacket
                    {
                        Data = chunkData
                    };
                    Log.Information("sending chunk to remote peer: " + chunkData.ChunkCoord);
                    NetworkManager.SendPacket(pair.Item2, packet, DeliveryMethod.ReliableOrdered, NetworkManager.PeerStage.Ready);
                }
            }
        }
    }

    public class SubsystemRemoteTerrainSender : Subsystem, IUpdateable
    {
        private SubsystemSky subsystemSky;
        private SubsystemRemotePlayers remotePlayers;
        private SubsystemTerrain terrain;
        public TerrainUploader TerrainUploader { get; private set; }

        public int UpdateOrder => 99;

        protected override void Load(ValuesDictionary valuesDictionary)
        {
            subsystemSky = Project.FindSubsystem<SubsystemSky>();
            remotePlayers = Project.FindSubsystem<SubsystemRemotePlayers>();
            terrain = Project.FindSubsystem<SubsystemTerrain>();
            TerrainUploader = new TerrainUploader(Project.FindSubsystem<SubsystemTerrain>());

            NetworkManager.RegisterPacketClass<ChunkData>();
            NetworkManager.SubscribeReusablePacket<RequestChunkPacket>((packet, peer) =>
            {
                TerrainUploader.pendingRequests.Enqueue((new Point2(packet.ChunkX, packet.ChunkZ), peer));
            });
        }

        public override void Dispose()
        {
            NetworkManager.RemoveSubscribtion<RequestChunkPacket>();
        }

        public void Update(float dt)
        {
            TerrainUploader.Update();
            foreach (var p in remotePlayers.AlivePlayers)
            {
                terrain.TerrainUpdater.SetUpdateLocation(p.PlayerData.PlayerIndex, p.ComponentBody.Position.XZ, subsystemSky.VisibilityRange, 64f);
            }
        }
    }

    public class SubsystemRemoteTerrainReciver : Subsystem, IUpdateable
    {
        private SubsystemTerrain subsystemTerrain;
        private TerrainDownloader terrainDownloader;

        public int UpdateOrder => 99;

        protected override void Load(ValuesDictionary valuesDictionary)
        {
            subsystemTerrain = Project.FindSubsystem<SubsystemTerrain>();
            terrainDownloader = new TerrainDownloader(subsystemTerrain.TerrainContentsGenerator, Project);
            subsystemTerrain.SetProperty("TerrainContentsGenerator", terrainDownloader);

            NetworkManager.RegisterPacketClass<ChunkData>();
            NetworkManager.SubscribeReusablePacket<ChunkDataPacket>(terrainDownloader.OnRecivedChunkData);
        }

        public override void Dispose()
        {
            NetworkManager.RemoveSubscribtion<ChunkDataPacket>();
        }

        public void Update(float dt)
        {
            terrainDownloader.SendPendingPacket();
        }
    }
}
