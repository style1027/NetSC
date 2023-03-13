namespace Game.NetWork.Packages
{
    /// <summary>
    /// 基础包模板复制
    /// </summary>
    public abstract class BasePacket : IPackage
    {
        
        public Client To { get; set; }
        public Client Except { get; set; }
        public Client From { get; set; }
        
        public ClientState MinNeedState => ClientState.ProjectLoaded;

        public BasePacket() { }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer) { }

        public void ReadData(PackageStreamReader reader) { }

        public void WriteData(PackageStreamWriter writer) { }

    }
}
