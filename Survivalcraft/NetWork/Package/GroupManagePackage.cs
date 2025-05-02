using Engine;
using System;
using System.Collections.Generic;

namespace Game.NetWork.Packages
{
    public class GroupManagePackage : IPackage
    {
        public byte ID => (byte)PackageType.GroupManage;
        public enum CommandType
        {
            CreateGroup,
            RequestJoinGroup,
            InviteJoinGroup,
            JoinGroup,
            ExitGroup,
            RenameGroup
        }

        public Client To { get; set; }
        public Client Except { get; set; }
        public Client From { get; set; }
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
        /// 申请加入队伍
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
        /// <summary>
        /// 邀请加入队伍
        /// </summary>
        /// <param name="groupKey">队伍ID</param>
        /// <param name="from">邀请人ID</param>
        /// <param name="to">被邀请人ID</param>
        /// <param name="isInvite">true 邀请 false 申请</param>
        public GroupManagePackage(Guid groupKey, Guid from, Guid to,bool isInvite = true)
        {
            Command = isInvite ? CommandType.InviteJoinGroup : CommandType.RequestJoinGroup;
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
                case CommandType.InviteJoinGroup:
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
                case CommandType.InviteJoinGroup:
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
                    if (flag) DialogsManager.Alert(msg, pl.GameWidget.GuiWidget);
                }
                else
                {
                    string msg = "创建队伍成功";
                    subsystemPlayers.CreateGroup(pl, groupName);
                    if (isServer)
                    {
                        netNode.QueuePackage(new GroupManagePackage(fromPlayer, groupName, true));
                    }
                    if (flag) DialogsManager.Alert(msg, pl.GameWidget.GuiWidget);
                }
            }
            else
            {
                string msg = "服务器上不存在玩家" + fromPlayer;
                if (isServer && pl != null && pl.Client != null)
                {
                    netNode.QueuePackage(new GroupManagePackage(fromPlayer, groupName, false) { To = pl.Client });
                }
                if (flag) DialogsManager.Alert(msg, pl.GameWidget.GuiWidget);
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
                {//队长退出队伍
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
                {//队员退出队伍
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
                    DialogsManager.Alert("退出队伍成功", pl.GameWidget.GuiWidget);
                }
                foreach (var m in notifyList)
                {
                    var pl2 = subsystemPlayers.PlayersData.Find(p => p.IsMainPlayer);
                    //刷新列表
                    if (pl2 != null)
                    {
                        pl2.GameWidget.NetPanelWidget.RefreshView();
                    }
                }
            }
            else
            {
                string msg = "不存在队伍" + groupKey;
                if (flag) DialogsManager.Alert(msg, pl.GameWidget.GuiWidget);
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
                    if (flag) DialogsManager.Alert(msg, pl.GameWidget.GuiWidget);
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
                        DialogsManager.Alert(msg, pl.GameWidget.GuiWidget);
                    }
                    foreach (var m in group.members)
                    {
                        var pl2 = subsystemPlayers.PlayersData.Find(p => p.IsMainPlayer);
                        //刷新列表
                        if (pl2 != null)
                        {
                            pl2.GameWidget.NetPanelWidget.RefreshView();
                        }
                    }
                }
            }
            else
            {
                string msg = "不存在队伍" + groupKey;
                if (flag) DialogsManager.Alert(msg, pl.GameWidget.GuiWidget);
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
                    if (subsystemPlayers.ServerGroups.TryGetValue(groupKey.ToString(), out var fromGroup2))
                    {
                        var fromPlayerData = subsystemPlayers.PlayersData.Find(p => p.PlayerGUID == fromPlayer);
                        var toPlayerData = subsystemPlayers.PlayersData.Find(p => p.PlayerGUID == toPlayer);
                        if (fromPlayerData != null && toPlayerData != null)
                        {
                            if (toPlayerData.IsMainPlayer)
                            {
                                CheckboxWidget checkbox = new CheckboxWidget() { Text = "不再接收此消息", HorizontalAlignment = WidgetAlignment.Center, Margin = new Vector2(0f, 40f) };
                                DialogsManager.Confirm(string.Format("{0}申请加入你的队伍，是否同意?", fromPlayerData.Name), btn => {
                                    if (btn == MessageDialogButton.Button1)
                                    {
                                        //同意
                                        if (isServer)
                                        {
                                            JoinGroup(isServer, subsystemPlayers, netNode, fromPlayerData.PlayerGUID, groupKey);
                                        }
                                        else
                                        {
                                            toPlayerData.GameWidget.NetPanelWidget.RefreshView();
                                            netNode.QueuePackage(new GroupManagePackage(groupKey, fromPlayerData.PlayerGUID, true));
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
                case CommandType.InviteJoinGroup:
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
                                            toPlayerData.GameWidget.NetPanelWidget.RefreshView();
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
