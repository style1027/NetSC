using Engine;
using GameEntitySystem;
using System;
using System.Collections.Generic;

namespace Game
{
    public class NetPlayerListWidget : CanvasWidget
    {
        public ListPanelWidget players = new ListPanelWidget() { Direction = LayoutDirection.Vertical };
        private PlayerData MainPlayer;
        private byte m_showType;
        /// <summary>
        /// 
        /// </summary>
        /// <param name="Main"></param>
        /// <param name="showType">0在线玩家列表 1队伍列表 2黑名单列表</param>
        public NetPlayerListWidget(PlayerData Main, byte showType)
        {
            m_showType = showType;
            MainPlayer = Main;
            Size = new Vector2(220, 120);
            Children.Add(players);
            VerticalAlignment = WidgetAlignment.Near;
            HorizontalAlignment = WidgetAlignment.Near;
            players.ItemSize = 30f;
            players.ItemWidgetFactory = (obj) => {
                return new PlayerItemWidget(obj as PlayerData, MainPlayer, this, showType);
            };
            Main.SubsystemPlayers.PlayerAdded += PlayerDataChange;
            Main.SubsystemPlayers.PlayerRemoved += PlayerDataChange;
            Main.EntityRemoved += () => {
                Main.SubsystemPlayers.PlayerAdded -= PlayerDataChange;
                Main.SubsystemPlayers.PlayerRemoved -= PlayerDataChange;
            };
            RefreshList();
        }

        public void PlayerDataChange(PlayerData player)
        {
            RefreshList();
        }

        public void RefreshList()
        {
            switch (m_showType)
            {
                case 0:
                    SortOnlinePlayerList();
                    break;
                case 1:
                    SortGroupPlayerList();
                    break;
                case 2:
                    SortBlackPlayerList();
                    break;
            }
        }

        public void SortGroupPlayerList()
        {
            if (MainPlayer.GroupKey == string.Empty) return;
            MainPlayer.SubsystemPlayers.ServerGroups.TryGetValue(MainPlayer.GroupKey, out var group);
            if(group == null)
            {
                MainPlayer.GroupKey = string.Empty;
                return;
            }
            players.ClearItems();
            players.AddItem(MainPlayer);
            foreach (PlayerData playerData in MainPlayer.SubsystemPlayers.PlayersData)
            {
                if (playerData.Client != null && !playerData.IsMainPlayer && group.members.Contains(playerData.PlayerGUID))
                {
                    players.AddItem(playerData);
                }
            }
        }

        public void SortBlackPlayerList()
        {
            players.ClearItems();
            var l = new List<string>();
            foreach (var xc in MainPlayer.SubsystemPlayers.BlackPlayerGuidList)
            {
                try
                {
                    PlayerData playerData = new PlayerData(new Guid(xc.Key), xc.Value);
                    players.AddItem(playerData);
                }
                catch
                {
                    l.Add(xc.Key);
                }
            }
            foreach (var c in l) MainPlayer.SubsystemPlayers.BlackPlayerGuidList.Remove(c);
        }

        public void SortOnlinePlayerList()
        {
            players.ClearItems();
            foreach (PlayerData playerData in MainPlayer.SubsystemPlayers.PlayersData)
            {
                if (playerData.Client == null) continue;
                if (!playerData.IsMainPlayer)
                {
                    players.AddItem(playerData);
                }
            }
        }
    }
}
