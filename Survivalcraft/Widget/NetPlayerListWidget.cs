using Engine;
using GameEntitySystem;

namespace Game
{
    public class NetPlayerListWidget:CanvasWidget
    {
        
        public ListPanelWidget players = new ListPanelWidget() { Direction=LayoutDirection.Vertical};
        private PlayerData MainPlayer;
        private Project Project;
        public SubsystemPlayers SubsystemPlayers;
        public NetPlayerListWidget(PlayerData Main) {
            MainPlayer = Main;
            Project = Main.Project;
            Size = new Vector2(220, 120);
            Children.Add(players);
            VerticalAlignment = WidgetAlignment.Near;
            HorizontalAlignment = WidgetAlignment.Near;
            players.ItemSize = 30f;
            players.ItemWidgetFactory = (obj) => {
                return new PlayerItemWidget(obj as PlayerData, MainPlayer,this);
            };
            SubsystemPlayers = Project.FindSubsystem<SubsystemPlayers>();
            SubsystemPlayers.PlayerAdded += PlayerAdded;
            SubsystemPlayers.PlayerRemoved += PlayerRemoved;
            SortPlayerList();
        }
        public void SortPlayerList()
        {
            players.ClearItems();
            System.Collections.Generic.List<PlayerData> Firends = new System.Collections.Generic.List<PlayerData>();
            System.Collections.Generic.List<PlayerData> NFirends = new System.Collections.Generic.List<PlayerData>();
            foreach (PlayerData playerData in SubsystemPlayers.PlayersData)
            {
                if (playerData.Client == null) continue;
                if (!playerData.IsMainPlayer)
                {
                    if (MainPlayer.Friends.Contains(playerData.PlayerGUID)) Firends.Add(playerData);
                    else NFirends.Add(playerData);
                }
            }
            foreach (var item in Firends) players.AddItem(item);
            foreach (var item in NFirends) players.AddItem(item);
            Firends.Clear();
            NFirends.Clear();
            if (MainPlayer.ServerManager)
            {
                foreach (var xc in SubsystemPlayers.BlackPlayerGuidList)
                {
                    var guid = new System.Guid(xc);
                    var playerData = SubsystemPlayers.PlayersData.Find(x => x.PlayerGUID == guid);
                    if (playerData == null)
                    {
                        playerData = SubsystemPlayers.m_offlinePlayers.Find(x => x.PlayerGUID == guid);
                    }
                    if (playerData != null) players.AddItem(playerData);
                }
            }
        }
        public override void Dispose()
        {
            SubsystemPlayers.PlayerAdded -= PlayerAdded;
            SubsystemPlayers.PlayerRemoved -= PlayerRemoved;
        }
        public void PlayerAdded(PlayerData playerData)
        {
            SortPlayerList();
        }
        public void PlayerRemoved(PlayerData playerData)
        {
            SortPlayerList();
        }
        public override void Update()
        {
        }
    }
}
