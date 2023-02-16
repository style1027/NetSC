using System;

namespace Game.NetWork.Packages
{
    public class GroupManagePackage : IPackage
    {
        public enum CommandType
        {
            CreateGroup,
            JoinGroup,
            ExitGroup,
            RenameGroup
        }
        public byte ID { get; set; }
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }
        public ClientState MinNeedState => ClientState.ProjectLoaded;

        private CommandType Command;
        private string groupName;
        private Guid fromPlayer;
        private Guid groupKey;
        private bool result;
        public GroupManagePackage() { }

        public GroupManagePackage(Guid from, string name, bool r)
        {
            Command = CommandType.CreateGroup;
            fromPlayer = from;
            result = r;
            groupName = name;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="groupKey"></param>
        /// <param name="from"></param>
        /// <param name="joinOrExit">true加入 false退出</param>
        public GroupManagePackage(Guid groupKey, Guid from, bool joinOrExit)
        {
            Command = joinOrExit ? CommandType.JoinGroup : CommandType.ExitGroup;
            fromPlayer = from;
            this.groupKey = groupKey;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.WriteEnum(Command);
            switch (Command)
            {
                case CommandType.CreateGroup:
                    writer.Write(fromPlayer);
                    writer.Write(result);
                    writer.Write(groupName);
                    break;
                case CommandType.JoinGroup:
                case CommandType.ExitGroup:
                    writer.Write(fromPlayer);
                    writer.Write(groupKey);
                    break;
                case CommandType.RenameGroup:
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            Command = reader.ReadEnum<CommandType>();
            switch (Command)
            {
                case CommandType.CreateGroup:
                    fromPlayer = reader.ReadGuid();
                    result = reader.ReadBoolean();
                    groupName = reader.ReadString();
                    break;
                case CommandType.JoinGroup:
                case CommandType.ExitGroup:
                    fromPlayer = reader.ReadGuid();
                    groupKey = reader.ReadGuid();
                    break;
                case CommandType.RenameGroup:
                    break;
            }
        }

        public static void CreateGroup(bool isServer, bool isRequest, SubsystemPlayers subsystemPlayers, NetNode netNode, Guid fromPlayer, string groupName)
        {
            var pl = subsystemPlayers.PlayersData.Find(p => p.PlayerGUID == fromPlayer);
            if (!isRequest) DialogsManager.HideLoaddingDialogs();
            if (pl != null)
            {
                if (pl.GroupKey != string.Empty)
                {
                    string msg = "你已在队伍中!";
                    if (isServer && pl.Client != null)
                    {
                        netNode.QueuePackage(new GroupManagePackage(fromPlayer, groupName, false) { To = pl.Client });
                    }
                    if (!isRequest) DialogsManager.Alert(msg);
                }
                else
                {
                    string msg = "创建队伍成功";
                    subsystemPlayers.CreateGroup(pl, groupName);
                    if (isServer && pl.Client != null)
                    {
                        netNode.QueuePackage(new GroupManagePackage(fromPlayer, groupName, true) { To = pl.Client });
                    }
                    if (!isRequest) DialogsManager.Alert(msg);
                }
            }
            else
            {
                string msg = "服务器上不存在玩家" + fromPlayer;
                if (isServer && pl.Client != null)
                {
                    netNode.QueuePackage(new GroupManagePackage(fromPlayer, groupName, false));
                }
                if (!isRequest) DialogsManager.Alert(msg);
            }
            if (pl != null && !isRequest)
            {
                //刷新列表
                pl.GameWidget.NetPanelWidget.GroupPlayerListWidget.RefreshList();
            }
        }

        public static void ExitGroup(bool isServer, bool isRequest, SubsystemPlayers subsystemPlayers, NetNode netNode, Guid fromPlayer, Guid groupKey)
        {
            var pl = subsystemPlayers.PlayersData.Find(p => p.PlayerGUID == fromPlayer);
            if (!isRequest) DialogsManager.HideLoaddingDialogs();
            if (subsystemPlayers.ServerGroups.TryGetValue(groupKey.ToString(), out var group))
            {
                foreach (var g in group.members)
                {
                    var pl2 = subsystemPlayers.PlayersData.Find(p => p.PlayerGUID == g);
                    if (pl2 != null) pl2.GroupKey = string.Empty;
                }
                subsystemPlayers.ServerGroups.Remove(groupKey.ToString());
                if (isServer)
                {
                    netNode.QueuePackage(new GroupManagePackage(groupKey, fromPlayer, false));
                }
                if (!isRequest) DialogsManager.Alert("退出队伍成功");
            }
            else
            {
                string msg = "不存在队伍" + groupKey;
                if (!isRequest) DialogsManager.Alert(msg);
            }
            if (pl != null && !isRequest)
            {
                //刷新列表
                pl.GameWidget.NetPanelWidget.GroupPlayerListWidget.RefreshList();
            }
        }

        public static void JoinGroup(bool isServer, bool isRequest, SubsystemPlayers subsystemPlayers, NetNode netNode, Guid fromPlayer, Guid groupKey)
        {
            var pl = subsystemPlayers.PlayersData.Find(p => p.PlayerGUID == fromPlayer);
            if (!isRequest) DialogsManager.HideLoaddingDialogs();
            if (subsystemPlayers.ServerGroups.TryGetValue(groupKey.ToString(), out var group))
            {
                if (group.members.Contains(fromPlayer))
                {
                    string msg = "你已在队伍[" + group.Name + "]中";
                    if (isServer)
                    {
                        netNode.QueuePackage(new GroupManagePackage(groupKey, fromPlayer, true));
                    }
                    if (!isRequest) DialogsManager.Alert(msg);
                }
                else
                {
                    group.members.Add(fromPlayer);
                    pl.GroupKey = groupKey.ToString();
                    string msg = "你成功加入队伍[" + group.Name + "]中";
                    if (!isRequest) DialogsManager.Alert(msg);
                }
            }
            else
            {
                string msg = "不存在队伍" + groupKey;
                if (!isRequest) DialogsManager.Alert(msg);
            }
            if (pl != null && !isRequest)
            {
                //刷新列表
                pl.GameWidget.NetPanelWidget.GroupPlayerListWidget.RefreshList();
            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            SubsystemPlayers subsystemPlayers = projectNet.FindSubsystem<SubsystemPlayers>();

            switch (Command)
            {
                case CommandType.CreateGroup:
                    CreateGroup(isServer, isServer, subsystemPlayers, netNode, fromPlayer, groupName);
                    break;
                case CommandType.JoinGroup:
                    JoinGroup(isServer, isServer, subsystemPlayers, netNode, fromPlayer, groupKey);
                    break;
                case CommandType.ExitGroup:
                    ExitGroup(isServer, isServer, subsystemPlayers, netNode, fromPlayer, groupKey);
                    break;
                case CommandType.RenameGroup:
                    break;
            }
        }
    }
}
