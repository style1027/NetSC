namespace Game.NetWork.Packages
{
    /// <summary>
    /// 基础包模板复制
    /// </summary>
    public class BasePacket : IPackage
    {
        public byte ID { get; set; }
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }
        
        public ClientState MinNeedState => ClientState.ProjectLoaded;

        public BasePacket() { }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer) { }

        public void ReadData(PackageStreamReader reader) { }

        public void WriteData(PackageStreamWriter writer) { }

    }
}
