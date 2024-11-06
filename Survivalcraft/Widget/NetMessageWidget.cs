using System.Collections.Generic;
using Engine;

namespace Game
{
    public class NetMessageWidget : CanvasWidget, IDragTargetWidget
    {
        private BevelledRectangleWidget rectangleWidget = new BevelledRectangleWidget() { CenterColor = new Color(0, 0, 0, 75), BevelColor = Color.White, BevelSize = 1f };
        private ResizableListWidget MessageList = new ResizableListWidget() { Direction = LayoutDirection.Vertical };
        private CanvasWidget canvas_msglist = new CanvasWidget { HorizontalAlignment = WidgetAlignment.Center };
        private PlayerData PlayerData { get; set; }
        private SubsystemGameWidgets m_subsystemGameWidgets;
        private SubsystemGameInfo m_gameInfo;
        private CanvasWidget canvas_inputerea = new CanvasWidget() { VerticalAlignment = WidgetAlignment.Far };
        private BevelledRectangleWidget Bevelled = new BevelledRectangleWidget() { CenterColor = new Color(0, 0, 0, 124), BevelColor = Color.White, VerticalAlignment = WidgetAlignment.Center, BevelSize = 2f };
        public TextBoxWidget EditText = new TextBoxWidget() { FontScale = 1f, Margin = new Vector2(5, 0), HideText = true };
        public AutoCanvasWidget autoWidget = new AutoCanvasWidget() { VerticalAlignment = WidgetAlignment.Center, HorizontalAlignment = WidgetAlignment.Near };
        private LabelWidget Hint = new LabelWidget() { FontScale = 1f, VerticalAlignment = WidgetAlignment.Center, Text = "输入...", Color = new Color(125, 125, 125), Margin = new Vector2(5, 0) };
        private BevelledButtonWidget SendMessageButton = new BevelledButtonWidget() { CenterColor = Color.SkyBlue, BevelColor = Color.White, HorizontalAlignment = WidgetAlignment.Center, VerticalAlignment = WidgetAlignment.Far, Text = "发送" };
        private BevelledButtonWidget AddEmojiButton = new BevelledButtonWidget() { CenterColor = Color.SkyBlue, BevelColor = Color.White, HorizontalAlignment = WidgetAlignment.Center, VerticalAlignment = WidgetAlignment.Far, Text = "更多" };
        private BevelledButtonWidget MessageTypeButton = new BevelledButtonWidget() { CenterColor = Color.SkyBlue, BevelColor = Color.White, HorizontalAlignment = WidgetAlignment.Center, VerticalAlignment = WidgetAlignment.Far, Text = "全服" };
        private ListPanelWidget VLine = new ListPanelWidget() { Direction = LayoutDirection.Vertical };
        private NetPanelWidget m_netPanelWidget;
        // private BevelledButtonWidget positionBtn = new BevelledButtonWidget() { Text = "位置", Size = new Vector2(64, 48), FontScale = 0.8f };

        //更多内容选项
        public CanvasWidget MoreCanvas = new CanvasWidget() { IsVisible = false };
        private byte MessageType = 0;
        public NetMessageWidget(PlayerData playerData, NetPanelWidget NetPanelWidget)
        {
            PlayerData = playerData;
            m_gameInfo = PlayerData.Project.FindSubsystem<SubsystemGameInfo>();
            m_netPanelWidget = NetPanelWidget;
            Size = new Vector2(660, 240);
            canvas_msglist.Size = new Vector2(Size.X, 188);
            MoreCanvas.Size = canvas_msglist.Size;
            canvas_msglist.Margin = new Vector2(5, 0);
            canvas_inputerea.Size = new Vector2(Size.X - 144, 48);
            Bevelled.Size = new Vector2(Size.X, 48);
            EditText.Size = Bevelled.Size;
            SendMessageButton.Size = new Vector2(60, 60);
            SendMessageButton.Margin = new Vector2(-6);
            AddEmojiButton.Size = new Vector2(60, 60);
            AddEmojiButton.Margin = new Vector2(-6);
            MessageTypeButton.Size = new Vector2(60, 60);
            MessageTypeButton.Margin = new Vector2(-6);
            HorizontalAlignment = WidgetAlignment.Center;
            VerticalAlignment = WidgetAlignment.Near;
            MoreCanvas.Children.Add(VLine);

            Children.Add(rectangleWidget);
            canvas_inputerea.AddChildren(Bevelled);
            canvas_inputerea.AddChildren(autoWidget);
            canvas_inputerea.AddChildren(EditText);
            canvas_inputerea.AddChildren(Hint);
            var stackP = new StackPanelWidget();
            stackP.Margin = Vector2.Zero;
            stackP.VerticalAlignment = WidgetAlignment.Far;
            stackP.Direction = LayoutDirection.Horizontal;
            stackP.Children.Add(canvas_inputerea);
            stackP.Children.Add(MessageTypeButton);
            stackP.Children.Add(AddEmojiButton);
            stackP.Children.Add(SendMessageButton);
            Children.Add(canvas_msglist);
            Children.Add(stackP);
            Children.Add(MoreCanvas);
            canvas_msglist.Children.Add(MessageList);
            MessageList.ItemWidgetFactory = delegate (object obj) {
                AutoCanvasWidget autoCanvasWidget = new AutoCanvasWidget() { Size = new Vector2(float.PositiveInfinity) };
                autoCanvasWidget.ContentText = obj.ToString();
                return autoCanvasWidget;
            };
            VLine.ItemWidgetFactory = (obj) => {
                return obj as Widget;
            };
            EditText.TextChanged += (widget) => {
                autoWidget.ContentText = widget.Text;
            };
            //EditText.DeleteOneText = (position, text) => {
            //    return autoWidget.RemoveEndChar();
            //};
            //EditText.MoveCursor += delegate (int position, string text)
            //{
            //    string[][] embs = { new string[]{ "<em>", "</em>" } };
            //    for(int k = 0; k < embs.Length; k++)
            //    {
            //        string[] ems = embs[k];
            //        try
            //        {
            //            if(position - ems[1].Length + 1 >= 0 && position + 1 <= text.Length)
            //            {
            //                if (text.Substring(position - ems[1].Length + 1, ems[1].Length) == ems[1])
            //                {
            //                    string s = text.Substring(0, position - ems[1].Length + 1);
            //                    int i = s.LastIndexOf(ems[0]);
            //                    EditText.CaretPosition = i;
            //                    break;
            //                }
            //            }
            //        }
            //        catch
            //        {
            //        }
            //        try
            //        {
            //            if(position - 1 >= 0 &&  text.Length >= position - 1 + ems[0].Length)
            //            {
            //                if (text.Substring(position - 1, ems[0].Length) == ems[0])
            //                {
            //                    string s = text.Substring(position + ems[0].Length - 1);
            //                    int i = s.IndexOf(ems[1]) + position + ems[0].Length - 1;
            //                    EditText.CaretPosition = i + ems[1].Length;
            //                    break;
            //                }
            //            }
            //        }
            //        catch
            //        {
            //        }
            //    }
            //};
            EditText.CalculateCharacterPosition = (text, position, scale, spacing) =>
            {
                //float offset = position > 0 ? 5f : 0;
                //return autoWidget.Size.X - offset;
                //if(position > 0 && !string.IsNullOrEmpty(text)) 
                //{
                //    string em = "<em>";
                //    string s = text.Substring(0, position);
                //    int i = s.IndexOf(em);
                //    int c = 0;
                //    try
                //    {
                //        while (i >= 0 && !string.IsNullOrEmpty(s))
                //        {
                //            c++;
                //            s = s.Substring(i + em.Length);
                //            i = s.IndexOf(em);
                //        }
                //    }
                //    catch
                //    {
                //    }
                //    offset += 118f * c;
                //}
                int characterIndex = MathUtils.Clamp(position, 0, text.Length);
                float offset = position > 0 ? 5f : 0;
                float p = EditText.Font.MeasureText(text, 0, characterIndex, new Vector2(scale), spacing).X - offset;
                return p;
            };
            /*
            var funcLine = new StackPanelWidget();
            positionBtn.IsVisible = m_gameInfo.WorldSettings.GameMode == GameMode.Creative;
            funcLine.AddChildren(positionBtn);
            VLine.AddItem(funcLine);
            */
            for (int i = 1; i < 9; i++)
            {
                var HLine = new StackPanelWidget() { Direction = LayoutDirection.Horizontal };
                for (int j = 0; j < 11; j++)
                {
                    int id = j + i * 10;
                    if (id > 90) break;
                    var bitmap = new BitmapButtonWidget();
                    bitmap.Size = new Vector2(54f);
                    bitmap.NormalSubtexture = new Subtexture(ContentManager.Get<Engine.Graphics.Texture2D>("Textures/emojis/" + id), Vector2.Zero, Vector2.One);
                    bitmap.ClickedSubtexture = bitmap.NormalSubtexture;
                    bitmap.m_clickableWidget.OnClick = () =>
                    {
                        EditText.Text += "<em>" + id + "</em>";
                        EditText.HasFocus = false;
                        MoreCanvas.IsVisible = false;
                    };
                    HLine.Children.Add(bitmap);
                }
                VLine.AddItem(HLine);
            }

            m_subsystemGameWidgets = playerData.SubsystemGameWidgets;
            m_subsystemGameWidgets.OnMessageRecieved += AddNetMsg;
        }

        private void AddNetMsg(string msg)
        {
            MessageList.AddItem(msg);
            if (MessageList.Items.Count > SubsystemGameWidgets.MaxMassageCount) MessageList.RemoveItemAt(0);
            MessageList.ScrollToItem(MessageList.Items[MessageList.Items.Count - 1]);
            PlayerData.ComponentPlayer?.ComponentGui.DisplaySmallMessage(msg, Color.White, true, false);
        }

        public override void Update()
        {
            //Enter发送消息
            if (EditText.HasFocus && Input.IsKeyDownOnce(Engine.Input.Key.Enter))
            {
                SendMessageButton.m_clickableWidget.IsClicked = true;
                EditText.HasFocus = true;
            }
            /*
            if (positionBtn.IsClicked)
            {
                if (PlayerData.Project.FindSubsystem<SubsystemGameInfo>().WorldSettings.GameMode == GameMode.Creative)
                {
                    MoreCanvas.IsVisible = false;
                    if (PlayerData.ComponentPlayer != null)
                    {
                        var p = PlayerData.ComponentPlayer.ComponentBody.Position;
                        EditText.Text += $"<p>{p.X:0},{p.Y:0},{p.Z:0}</p>";
                    }
                    else
                    {
                        AddNetMsg("<c=red>当前状态不可发送位置</c>");
                    }
                }
            }
            */
            if (PlayerData.ComponentPlayer != null) PlayerData.ComponentPlayer.ComponentInput.AllowHandleInput = !EditText.HasFocus;
            if (MessageTypeButton.IsClicked)
            {
                switch (MessageType)
                {
                    case 0: MessageType = 1; MessageTypeButton.Text = "队伍"; break;
                    case 1: MessageType = 2; MessageTypeButton.Text = "私聊"; break;
                    case 2: MessageType = 0; MessageTypeButton.Text = "全服"; break;
                }
            }
            if (AddEmojiButton.IsClicked)
            {
                MoreCanvas.IsVisible = !MoreCanvas.IsVisible;
            }
            if (SendMessageButton.IsClicked)
            {
                EditText.Text = EditText.Text.Replace("<c=red>", "");
                if (MessageType == 2 && m_netPanelWidget.PlayerListWidget.players.SelectedIndex == null)
                {
                    AddNetMsg("<c=red>请先在玩家列表选中要私聊的玩家</c>");
                }
                else if (MessageType == 1 && PlayerData.GroupKey == string.Empty)
                {
                    AddNetMsg("<c=red>你还没有创建或加入队伍</c>");
                }
                else
                {
                    List<byte> vs = new List<byte>();
                    switch (MessageType)
                    {
                        case 0: break;
                        case 1:
                            if (PlayerData.Project.FindSubsystem<SubsystemPlayers>().ServerGroups.TryGetValue(PlayerData.GroupKey, out var v))
                            {
                                foreach (var item in v.members)
                                {
                                    var x = PlayerData.SubsystemPlayers.FindPlayerData(p => p.PlayerGUID == item);
                                    if (x != null && x.ClientId.HasValue)
                                    {
                                        vs.Add(x.ClientId.Value);
                                    }
                                }
                            }
                            break;
                        case 2:
                            PlayerData data = m_netPanelWidget.PlayerListWidget.players.Items[m_netPanelWidget.PlayerListWidget.players.SelectedIndex.Value] as PlayerData;
                            if (data.ClientId.HasValue)
                            {
                                vs.Add(data.ClientId.Value);
                            }
                            break;
                    }
                    if (!string.IsNullOrEmpty(EditText.Text))
                    {
                        if (PlayerData.Project.FindSubsystem<SubsystemPlayers>().NoMsgPlayerGuidList.Contains(PlayerData.PlayerGUID.ToString()))
                        {
                            DialogsManager.Alert("你已被禁言，不可以发送消息");
                        }
                        else
                        {
                            m_subsystemGameWidgets.AddMessage(EditText.Text, PlayerData.Name, MessageType, vs);
                            EditText.Text = string.Empty;
                        }
                    }
                }
            }
            Hint.IsVisible = EditText.Text == string.Empty;
        }

        public void DragOver(Widget dragWidget, object data)
        {


        }

        public void DragDrop(Widget dragWidget, object data)
        {


        }

        public void DragOut(Widget dragWidget, object data)
        {
            var inventoryDragData = data as InventoryDragData;
            if (inventoryDragData != null)
            {
                int value = inventoryDragData.Inventory.GetSlotValue(inventoryDragData.SlotIndex);
                string str = $"<b>{value}</b>";
                if (EditText.Text.EndsWith(str)) EditText.Text = EditText.Text.Substring(0, EditText.Text.Length - str.Length);
            }
        }

        public void DragIn(Widget dragWidget, object data)
        {
            var inventoryDragData = data as InventoryDragData;
            if (inventoryDragData != null)
            {
                int value = inventoryDragData.Inventory.GetSlotValue(inventoryDragData.SlotIndex);
                EditText.Text += $"<b>{value}</b>";
            }
        }
    }
}
