using Engine;
using System;
using System.Collections.Generic;

namespace Game.NetWork.Packages
{
    public class GroupManagePackage : IPackage
    {
        public enum CommandType
        {
            CreateGroup,
            RequestJoinGroup,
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
        private Guid toPlayer;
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
        public GroupManagePackage(Guid groupKey, Guid from,Guid to)
        {
            Command = CommandType.RequestJoinGroup;
            fromPlayer = from;
            toPlayer = to;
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
                case CommandType.RequestJoinGroup:
                    writer.Write(toPlayer);
                    writer.Write(fromPlayer);
                    writer.Write(groupKey);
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
                case CommandType.RequestJoinGroup:
                    toPlayer = reader.ReadGuid();
                    fromPlayer = reader.ReadGuid();
                    groupKey = reader.ReadGuid();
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

        public static void CreateGroup(bool isServer, SubsystemPlayers subsystemPlayers, NetNode netNode, Guid fromPlayer, string groupName)
        {
            var pl = subsystemPlayers.PlayersData.Find(p => p.PlayerGUID == fromPlayer);
            bool flag = pl != null && pl.IsMainPlayer;
            if (flag) DialogsManager.HideLoaddingDialogs();
            if (pl != null)
            {
                if (pl.GroupKey != string.Empty)
                {
                    string msg = "你已在队伍中!";
                    if (isServer && pl != null && pl.Client != null)
                    {
                        netNode.QueuePackage(new GroupManagePackage(fromPlayer, groupName, false) { To = pl.Client });
                    }
                    if (flag) DialogsManager.Alert(msg);
                }
                else
                {
                    string msg = "创建队伍成功";
                    subsystemPlayers.CreateGroup(pl, groupName);
                    if (isServer)
                    {
                        netNode.QueuePackage(new GroupManagePackage(fromPlayer, groupName, true));
                    }
                    if (flag) DialogsManager.Alert(msg);
                }
            }
            else
            {
                string msg = "服务器上不存在玩家" + fromPlayer;
                if (isServer && pl != null && pl.Client != null)
                {
                    netNode.QueuePackage(new GroupManagePackage(fromPlayer, groupName, false) { To = pl.Client });
                }
                if (flag) DialogsManager.Alert(msg);
            }
            if (flag)
            {
                //刷新列表
                pl.GameWidget.NetPanelWidget.RefreshView();
            }
        }

        public static void ExitGroup(bool isServer, SubsystemPlayers subsystemPlayers, NetNode netNode, Guid fromPlayer, Guid groupKey)
        {
            var pl = subsystemPlayers.PlayersData.Find(p => p.PlayerGUID == fromPlayer);
            bool flag = pl != null && pl.IsMainPlayer;
            if (flag) DialogsManager.HideLoaddingDialogs();
            if (subsystemPlayers.ServerGroups.TryGetValue(groupKey.ToString(), out var group))
            {
                List<Guid> notifyList = new List<Guid>();
                notifyList.AddRange(group.members);
                if (fromPlayer == groupKey)
                {
                    foreach (var g in group.members)
                    {
                        var pl2 = subsystemPlayers.PlayersData.Find(p => p.PlayerGUID == g);
                        if (pl2 != null)
                        {
                            pl2.GroupKey = string.Empty;
                        }
                    }
                    subsystemPlayers.ServerGroups.Remove(groupKey.ToString());
                }
                else
                {
                    if (pl != null)
                    {
                        pl.GroupKey = string.Empty;
                        group.members.Remove(fromPlayer);
                    }
                }
                if (isServer)
                {
                    netNode.QueuePackage(new GroupManagePackage(groupKey, fromPlayer, false));
                }
                if (flag)
                {
                    DialogsManager.Alert("退出队伍成功");
                    foreach (var m in notifyList)
                    {
                        var pl2 = subsystemPlayers.PlayersData.Find(p => p.PlayerGUID == fromPlayer && p.IsMainPlayer);
                        //刷新列表
                        if (pl2 != null)
                        {
                            pl2.GameWidget.NetPanelWidget.RefreshView();
                            break;
                        }
                    }
                }
            }
            else
            {
                string msg = "不存在队伍" + groupKey;
                if (flag) DialogsManager.Alert(msg);
                if (isServer && pl != null && pl.Client != null) netNode.QueuePackage(new GroupManagePackage(groupKey, fromPlayer, false) { To = pl.Client });
            }
        }

        public static void JoinGroup(bool isServer, SubsystemPlayers subsystemPlayers, NetNode netNode, Guid fromPlayer, Guid groupKey)
        {
            var pl = subsystemPlayers.PlayersData.Find(p => p.PlayerGUID == fromPlayer);
            bool flag = pl != null && pl.IsMainPlayer;
            if (flag) DialogsManager.HideLoaddingDialogs();
            if (subsystemPlayers.ServerGroups.TryGetValue(groupKey.ToString(), out var group))
            {
                if (group.members.Contains(fromPlayer))
                {
                    string msg = "你已在队伍[" + group.Name + "]中";
                    if (flag) DialogsManager.Alert(msg);
                    if (isServer && pl != null && pl.Client != null)
                    {
                        netNode.QueuePackage(new GroupManagePackage(groupKey, fromPlayer, true) { To = pl.Client });
                    }
                }
                else
                {
                    group.members.Add(fromPlayer);
                    pl.GroupKey = groupKey.ToString();
                    string msg = "你已成功加入队伍[" + group.Name + "]中";
                    if ((isServer && pl != null && pl.Client != null))
                    {
                        netNode.QueuePackage(new GroupManagePackage(groupKey, fromPlayer, true));
                    }
                    if (flag)
                    {
                        DialogsManager.Alert(msg);
                        foreach (var m in group.members)
                        {
                            var pl2 = subsystemPlayers.PlayersData.Find(p => p.PlayerGUID == fromPlayer && p.IsMainPlayer);
                            //刷新列表
                            if (pl2 != null)
                            {
                                pl2.GameWidget.NetPanelWidget.RefreshView();
                                break;
                            }
                        }
                    }

                }
            }
            else
            {
                string msg = "不存在队伍" + groupKey;
                if (flag) DialogsManager.Alert(msg);
                if (isServer && pl != null && pl.Client != null)
                {
                    netNode.QueuePackage(new GroupManagePackage(groupKey, fromPlayer, true) { To = pl.Client });
                }
            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            SubsystemPlayers subsystemPlayers = projectNet.FindSubsystem<SubsystemPlayers>();

            switch (Command)
            {
                case CommandType.CreateGroup:
                    CreateGroup(isServer, subsystemPlayers, netNode, fromPlayer, groupName);
                    break;
                case CommandType.RequestJoinGroup:
                    if (subsystemPlayers.ServerGroups.TryGetValue(groupKey.ToString(), out var fromGroup))
                    {
                        var fromPlayerData = subsystemPlayers.PlayersData.Find(p => p.PlayerGUID == fromPlayer);
                        var toPlayerData = subsystemPlayers.PlayersData.Find(p => p.PlayerGUID == toPlayer);
                        if (fromPlayerData != null && toPlayerData != null)
                        {
                            if (toPlayerData.IsMainPlayer)
                            {
                                CheckboxWidget checkbox = new CheckboxWidget() { Text = "不再接收此消息", HorizontalAlignment = WidgetAlignment.Center, Margin = new Vector2(0f, 40f) };
                                DialogsManager.Confirm(string.Format("{0}想邀请你加入队伍{1}，是否同意?", fromPlayerData.Name, fromGroup.Name), btn => {
                                    if (btn == MessageDialogButton.Button1)
                                    {
                                        //同意
                                        if (isServer)
                                        {
                                            JoinGroup(isServer, subsystemPlayers, netNode, toPlayer, groupKey);
                                        }
                                        else
                                        {
                                            netNode.QueuePackage(new GroupManagePackage(groupKey, toPlayer, true));
                                        }
                                    }
                                });
                            }
                        }
                        if (isServer)
                        {
                            Except = From;
                            netNode.QueuePackage(this);
                        }
                    }
                    break;
                case CommandType.JoinGroup:
                    JoinGroup(isServer, subsystemPlayers, netNode, fromPlayer, groupKey);
                    break;
                case CommandType.ExitGroup:
                    ExitGroup(isServer, subsystemPlayers, netNode, fromPlayer, groupKey);
                    break;
                case CommandType.RenameGroup:
                    break;
            }
        }
    }
}
