using Engine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Game.NetWork;

namespace Game
{
	public class FurnitureInventoryPanel : CanvasWidget
	{
		public CreativeInventoryWidget m_creativeInventoryWidget;

		public ComponentPlayer m_componentPlayer;

		public ListPanelWidget m_furnitureSetList;

		public GridPanelWidget m_inventoryGrid;

		public ButtonWidget m_addButton;

		public ButtonWidget m_moreButton;

		public int m_pagesCount;

		public int m_assignedPage;

		public bool m_ignoreSelectionChanged;

		public bool m_populateNeeded;
		public static string fName = "FurnitureInventoryPanel";
		public SubsystemTerrain SubsystemTerrain
		{
			get;
			set;
		}

		public SubsystemFurnitureBlockBehavior SubsystemFurnitureBlockBehavior
		{
			get;
			set;
		}

		public ComponentFurnitureInventory ComponentFurnitureInventory
		{
			get;
			set;
		}

		public FurnitureInventoryPanel(CreativeInventoryWidget creativeInventoryWidget)
		{
			m_creativeInventoryWidget = creativeInventoryWidget;
			ComponentFurnitureInventory = creativeInventoryWidget.Entity.FindComponent<ComponentFurnitureInventory>(throwOnError: true);
			m_componentPlayer = creativeInventoryWidget.Entity.FindComponent<ComponentPlayer>(throwOnError: true);
			SubsystemFurnitureBlockBehavior = ComponentFurnitureInventory.Project.FindSubsystem<SubsystemFurnitureBlockBehavior>(throwOnError: true);
			SubsystemTerrain = ComponentFurnitureInventory.Project.FindSubsystem<SubsystemTerrain>(throwOnError: true);
			XElement node = ContentManager.Get<XElement>("Widgets/FurnitureInventoryPanel");
			LoadContents(this, node);
			m_furnitureSetList = Children.Find<ListPanelWidget>("FurnitureSetList");
			m_inventoryGrid = Children.Find<GridPanelWidget>("InventoryGrid");
			m_addButton = Children.Find<ButtonWidget>("AddButton");
			m_moreButton = Children.Find<ButtonWidget>("MoreButton");
			for (int i = 0; i < m_inventoryGrid.RowsCount; i++)
			{
				for (int j = 0; j < m_inventoryGrid.ColumnsCount; j++)
				{
					var widget = new InventorySlotWidget();
					m_inventoryGrid.Children.Add(widget);
					m_inventoryGrid.SetWidgetCell(widget, new Point2(j, i));
				}
			}
			ListPanelWidget furnitureSetList = m_furnitureSetList;
			furnitureSetList.ItemWidgetFactory = (Func<object, Widget>)Delegate.Combine(furnitureSetList.ItemWidgetFactory, (Func<object, Widget>)((object item) => new FurnitureSetItemWidget(this, (FurnitureSet)item)));
			m_furnitureSetList.SelectionChanged += delegate
			{
				if (!m_ignoreSelectionChanged && ComponentFurnitureInventory.FurnitureSet != m_furnitureSetList.SelectedItem as FurnitureSet)
				{
					ComponentFurnitureInventory.PageIndex = 0;
					ComponentFurnitureInventory.FurnitureSet = m_furnitureSetList.SelectedItem as FurnitureSet;
					if (ComponentFurnitureInventory.FurnitureSet == null)
					{
						m_furnitureSetList.SelectedIndex = 0;
					}
					AssignInventorySlots();
				}
			};
			m_populateNeeded = true;
		}

		public override void Update()
		{
			if (m_populateNeeded)
			{
				Populate();
				m_populateNeeded = false;
			}
			if (ComponentFurnitureInventory.PageIndex != m_assignedPage)
			{
				AssignInventorySlots();
			}
			m_creativeInventoryWidget.PageUpButton.IsEnabled = ComponentFurnitureInventory.PageIndex > 0;
			m_creativeInventoryWidget.PageDownButton.IsEnabled = ComponentFurnitureInventory.PageIndex < m_pagesCount - 1;
			m_creativeInventoryWidget.PageLabel.Text = (m_pagesCount > 0) ? $"{ComponentFurnitureInventory.PageIndex + 1}/{m_pagesCount}" : string.Empty;
			m_moreButton.IsEnabled = ComponentFurnitureInventory.FurnitureSet != null;
			if (Input.Scroll.HasValue)
			{
				Widget widget = HitTestGlobal(Input.Scroll.Value.XY);
				if (widget != null && widget.IsChildWidgetOf(m_inventoryGrid)) ComponentFurnitureInventory.PageIndex -= (int)Input.Scroll.Value.Z;
			}
			if (m_creativeInventoryWidget.PageUpButton.IsClicked)
			{
				int num = --ComponentFurnitureInventory.PageIndex;
			}
			if (m_creativeInventoryWidget.PageDownButton.IsClicked)
			{
				int num = ++ComponentFurnitureInventory.PageIndex;
			}
			ComponentFurnitureInventory.PageIndex = (m_pagesCount > 0) ? MathUtils.Clamp(ComponentFurnitureInventory.PageIndex, 0, m_pagesCount - 1) : 0;
			if (m_addButton.IsClicked)
			{
                var list = new List<Tuple<string, Action>>
                {
                    new Tuple<string, Action>(LanguageControl.Get(fName, 6), delegate
                    {
                        if (SubsystemFurnitureBlockBehavior.FurnitureSets.Count < 32)
                        {
                            NewFurnitureSet();
                        }
                        else
                        {
                            DialogsManager.ShowDialog(m_componentPlayer.GuiWidget, new MessageDialog(LanguageControl.Get(fName, 24), LanguageControl.Get(fName, 25), LanguageControl.Get("Usual", "ok"), null, null));
                        }
                    }),
                    new Tuple<string, Action>(LanguageControl.Get(fName, 7), delegate
                    {
                        ImportFurnitureSet(SubsystemTerrain);
                    })
                };
                DialogsManager.ShowDialog(m_componentPlayer.GuiWidget, new ListSelectionDialog(LanguageControl.Get(fName, 8), list, 64f, (object t) => ((Tuple<string, Action>)t).Item1, delegate (object t)
				{
					((Tuple<string, Action>)t).Item2();
				}));
			}
			if (m_moreButton.IsClicked && ComponentFurnitureInventory.FurnitureSet != null)
			{
                var list2 = new List<Tuple<string, Action>>
                {
                    new Tuple<string, Action>(LanguageControl.Get(fName, 9), delegate
                    {
                        RenameFurnitureSet();
                    }),
                    new Tuple<string, Action>(LanguageControl.Get(fName, 28), delegate
                    {
                        if (SubsystemFurnitureBlockBehavior.GetFurnitureSetDesigns(ComponentFurnitureInventory.FurnitureSet).Count() > 0)
                        {
                            DialogsManager.ShowDialog(m_componentPlayer.GuiWidget, new MessageDialog(LanguageControl.Get("Usual", "warning"), LanguageControl.Get(fName, 26), LanguageControl.Get(fName, 27), LanguageControl.Get(fName, 28), delegate (MessageDialogButton b)
                            {
                                if (b == MessageDialogButton.Button1)
                                {
                                    DeleteFurnitureSet();
                                }
                            }));
                        }
                        else
                        {
                            DeleteFurnitureSet();
                        }
                    }),
                    new Tuple<string, Action>(LanguageControl.Get(fName, 11), delegate
                    {
                        MoveFurnitureSet(-1);
                    }),
                    new Tuple<string, Action>(LanguageControl.Get(fName, 12), delegate
                    {
                        MoveFurnitureSet(1);
                    }),
                    new Tuple<string, Action>(LanguageControl.Get(fName, 13), delegate
                    {
                        ExportFurnitureSet();
                    })
                };
                DialogsManager.ShowDialog(m_componentPlayer.GuiWidget, new ListSelectionDialog(LanguageControl.Get(fName, 14), list2, 64f, (object t) => ((Tuple<string, Action>)t).Item1, delegate (object t)
				{
					((Tuple<string, Action>)t).Item2();
				}));
			}
		}

		public override void UpdateCeases()
		{
			base.UpdateCeases();
			ComponentFurnitureInventory.ClearSlots();
			m_populateNeeded = true;
		}

		public void Invalidate()
		{
			m_populateNeeded = true;
		}

		public void Populate()
		{
			ComponentFurnitureInventory.FillSlots();
			try
			{
				m_ignoreSelectionChanged = true;
				m_furnitureSetList.ClearItems();
				m_furnitureSetList.AddItem(null);
				foreach (FurnitureSet furnitureSet in SubsystemFurnitureBlockBehavior.FurnitureSets)
				{
					m_furnitureSetList.AddItem(furnitureSet);
				}
			}
			finally
			{
				m_ignoreSelectionChanged = false;
			}
			m_furnitureSetList.SelectedItem = ComponentFurnitureInventory.FurnitureSet;
			AssignInventorySlots();
		}

		public void AssignInventorySlots()
		{
			var list = new List<int>();
			for (int i = 0; i < ComponentFurnitureInventory.SlotsCount; i++)
			{
				int slotValue = ComponentFurnitureInventory.GetSlotValue(i);
				int slotCount = ComponentFurnitureInventory.GetSlotCount(i);
				if (slotValue != 0 && slotCount > 0 && Terrain.ExtractContents(slotValue) == 227)
				{
					int designIndex = FurnitureBlock.GetDesignIndex(Terrain.ExtractData(slotValue));
					FurnitureDesign design = SubsystemFurnitureBlockBehavior.GetDesign(designIndex);
					if (design != null && design.FurnitureSet == ComponentFurnitureInventory.FurnitureSet)
					{
						list.Add(i);
					}
				}
			}
			var list2 = new List<InventorySlotWidget>((from w in m_inventoryGrid.Children
																			 select w as InventorySlotWidget into w
																			 where w != null
																			 select w).Cast<InventorySlotWidget>());
			int num = ComponentFurnitureInventory.PageIndex * list2.Count;
			for (int j = 0; j < list2.Count; j++)
			{
				if (num < list.Count)
				{
					list2[j].AssignInventorySlot(ComponentFurnitureInventory, list[num]);
				}
				else
				{
					list2[j].AssignInventorySlot(null, 0);
				}
				num++;
			}
			m_pagesCount = (list.Count + list2.Count - 1) / list2.Count;
			m_assignedPage = ComponentFurnitureInventory.PageIndex;
		}

		public static void RecieveFurniturePacket(Package p, SubsystemFurnitureBlockBehavior fb, FurnitureInventoryPanel fip)
        {
			var r = p.Reader;
			switch (p.Flag)
			{
				case PackageFlag.NewFurnitureSetRequest:
				case PackageFlag.NewFurnitureSet:
                    {
						var s = r.GetString();
						var importFrom = r.EndOfData ? null : r.GetString();
						FurnitureSet furnitureSet = fb.NewFurnitureSet(s, importFrom);
						if (fip != null)
                        {
							fip.ComponentFurnitureInventory.FurnitureSet = furnitureSet;
							fip.Populate();
							if (p.FromClient == CommonLib.Net.Self)
							{
								fip.m_furnitureSetList.ScrollToItem(furnitureSet);
							}
						}
						if (p.Flag == PackageFlag.NewFurnitureSetRequest && CommonLib.WorkType == WorkType.Server)
						{
							CommonLib.Net.SendToAllExcept(CommonLib.Net.MakePackage(PackageFlag.NewFurnitureSet, w =>
							{
								w.Put(s);
							}), p.FromClient);
						}
						break;
					}
				case PackageFlag.DeleteFurnitureSetRequest:
				case PackageFlag.DeleteFurnitureSet:
					{
						var name = r.GetString();

						var furnitureSet = fb.m_furnitureSets.FirstOrDefault(f => f.Name == name);
						if (furnitureSet != null)
						{
							int num = fb.FurnitureSets.IndexOf(furnitureSet);
							fb.DeleteFurnitureSet(furnitureSet);
							fb.GarbageCollectDesigns();
							if (fip != null)
							{
								if (fip.ComponentFurnitureInventory.FurnitureSet?.Name == name)
									fip.ComponentFurnitureInventory.FurnitureSet = (num > 0) ? fb.FurnitureSets[num - 1] : null;
								fip.Invalidate();
							}
						}
						if (p.Flag == PackageFlag.DeleteFurnitureSetRequest && CommonLib.WorkType == WorkType.Server)
						{
							CommonLib.Net.SendToAllExcept(CommonLib.Net.MakePackage(PackageFlag.DeleteFurnitureSet, w =>
							{
								w.Put(name);
							}), p.FromClient);
						}
						break;
					}
				case PackageFlag.RenameFurnitureSetRequest:
				case PackageFlag.RenameFurnitureSet:
                    {
						var name = r.GetString();
						var s = r.GetString();

						var furnitureSet = fb.m_furnitureSets.FirstOrDefault(f => f.Name == name);
						if (furnitureSet != null)
						{
							furnitureSet.Name = s;
							if (fip != null)
								fip.Invalidate();
						}
						if (p.Flag == PackageFlag.RenameFurnitureSetRequest && CommonLib.WorkType == WorkType.Server)
						{
							CommonLib.Net.SendToAllExcept(CommonLib.Net.MakePackage(PackageFlag.RenameFurnitureSet, w =>
							{
								w.Put(name);
								w.Put(s);
							}), p.FromClient);
						}
						break;
					}
				case PackageFlag.MoveFurnitureSetRequest:
				case PackageFlag.MoveFurnitureSet:
					{
						var name = r.GetString();
						var move = r.GetInt();

						var furnitureSet = fb.m_furnitureSets.FirstOrDefault(f => f.Name == name);
						if (furnitureSet != null)
						{
							fb.MoveFurnitureSet(furnitureSet, move);
							if (fip != null)
								fip.Invalidate();
						}
						if (p.Flag == PackageFlag.MoveFurnitureSetRequest && CommonLib.WorkType == WorkType.Server)
						{
							CommonLib.Net.SendToAllExcept(CommonLib.Net.MakePackage(PackageFlag.MoveFurnitureSet, w =>
							{
								w.Put(name);
								w.Put(move);
							}), p.FromClient);
						}
						break;
					}
				case PackageFlag.AddToFurnitureSetRequest:
				case PackageFlag.AddToFurnitureSet:
					{
						var index = r.GetInt();
						FurnitureSet furnitureSet;
						if (r.EndOfData)
                        {
							furnitureSet = null;
                        }
						else
                        {
							var name = r.GetString();
							furnitureSet = fb.m_furnitureSets.FirstOrDefault(f => f.Name == name);
						}

						var furniture = fb.m_furnitureDesigns.FirstOrDefault(f => f.Index == index);
						if (furniture != null)
						{
							fb.AddToFurnitureSet(furniture, furnitureSet);
							if (fip != null)
								fip.Invalidate();
						}
						if (p.Flag == PackageFlag.AddToFurnitureSetRequest && CommonLib.WorkType == WorkType.Server)
						{
							CommonLib.Net.SendToAllExcept(CommonLib.Net.MakePackage(PackageFlag.AddToFurnitureSet,
								WriteAddToFurnitureSet(furniture, furnitureSet)), p.FromClient);
						}
						break;
					}
			}
        }

		public static Action<LiteNetLib.Utils.NetDataWriter> WriteAddToFurnitureSet(FurnitureDesign design, FurnitureSet furnitureSet)
        {
			return w =>
			{
				w.Put(design.Index);
				if (furnitureSet != null)
                {
					w.Put(furnitureSet.Name);
				}
			};
        }

		public void NewFurnitureSet()
		{
			ComponentPlayer componentPlayer = ComponentFurnitureInventory.Entity.FindComponent<ComponentPlayer>(throwOnError: true);
#if DESKTOP
			DialogsManager.ShowDialog(componentPlayer.GameWidget, new TextBoxDialog(LanguageControl.Get(fName, 15), LanguageControl.Get(fName, 16), 20, delegate (string s)
#else
			base.Input.EnterText(componentPlayer.GuiWidget, LanguageControl.Get(fName, 15), LanguageControl.Get(fName, 16), 20, delegate (string s)
#endif
			{
				if (s != null)
				{
					var pack = CommonLib.Net.MakePackage(PackageFlag.NewFurnitureSetRequest, w => w.Put(s));
					if (CommonLib.WorkType == WorkType.Client)
                    {
						CommonLib.Net.Send(pack);
                    }
					RecieveFurniturePacket(pack.GetReadOnly(), SubsystemFurnitureBlockBehavior, this);
				}
#if DESKTOP
			}));
#else
			});
#endif
		}

		public void DeleteFurnitureSet()
		{
			var furnitureSet = m_furnitureSetList.SelectedItem as FurnitureSet;
			if (furnitureSet != null)
			{
				var pack = CommonLib.Net.MakePackage(PackageFlag.DeleteFurnitureSetRequest, w =>
				{
					w.Put(furnitureSet.Name);
				});
				if (CommonLib.WorkType == WorkType.Client)
				{
					CommonLib.Net.Send(pack);
				}
				RecieveFurniturePacket(pack.GetReadOnly(), SubsystemFurnitureBlockBehavior, this);
			}
		}

		public void RenameFurnitureSet()
		{
			var furnitureSet = m_furnitureSetList.SelectedItem as FurnitureSet;
			if (furnitureSet != null)
			{
				ComponentPlayer componentPlayer = ComponentFurnitureInventory.Entity.FindComponent<ComponentPlayer>(throwOnError: true);
                Input.EnterText(componentPlayer.GuiWidget, LanguageControl.Get(fName, 17), furnitureSet.Name, 20, delegate (string s)
				{
					if (s != null)
					{
						var pack = CommonLib.Net.MakePackage(PackageFlag.RenameFurnitureSetRequest, w =>
						{
							w.Put(furnitureSet.Name);
							w.Put(s);
						});
						if (CommonLib.WorkType == WorkType.Client)
						{
							CommonLib.Net.Send(pack);
						}
						RecieveFurniturePacket(pack.GetReadOnly(), SubsystemFurnitureBlockBehavior, this);
					}
				});
			}
		}

		public void MoveFurnitureSet(int move)
		{
			var furnitureSet = m_furnitureSetList.SelectedItem as FurnitureSet;
			if (furnitureSet != null)
			{
				var pack = CommonLib.Net.MakePackage(PackageFlag.MoveFurnitureSetRequest, w =>
				{
					w.Put(furnitureSet.Name);
					w.Put(move);
				});
				if (CommonLib.WorkType == WorkType.Client)
				{
					CommonLib.Net.Send(pack);
				}
				RecieveFurniturePacket(pack.GetReadOnly(), SubsystemFurnitureBlockBehavior, this);
			}
		}

		private void ImportFurnitureSet(SubsystemTerrain subsystemTerrain, string text)
		{
			int num = 0;
			int num2 = 0;
			List<List<FurnitureDesign>> list = FurnitureDesign.ListChains(FurniturePacksManager.LoadFurniturePack(subsystemTerrain, text));
			var list2 = new List<FurnitureDesign>();
			SubsystemFurnitureBlockBehavior.GarbageCollectDesigns();
			foreach (List<FurnitureDesign> item in list)
			{
				FurnitureDesign furnitureDesign = SubsystemFurnitureBlockBehavior.TryAddDesignChain(item[0], garbageCollectIfNeeded: false);
				if (furnitureDesign == item[0])
				{
					list2.Add(furnitureDesign);
				}
				else if (furnitureDesign == null)
				{
					num2++;
				}
				else
				{
					num++;
				}
			}
			if (list2.Count > 0)
			{
				FurnitureSet furnitureSet = SubsystemFurnitureBlockBehavior.NewFurnitureSet(FurniturePacksManager.GetDisplayName(text), text);
				if (CommonLib.WorkType == WorkType.Server)
                {
					CommonLib.Net.Send(CommonLib.Net.MakePackage(PackageFlag.NewFurnitureSet, w =>
					{
						w.Put(furnitureSet.Name);
						w.Put(furnitureSet.ImportedFrom);
					}));
				}
				foreach (FurnitureDesign item2 in list2)
				{
					SubsystemFurnitureBlockBehavior.AddToFurnitureSet(item2, furnitureSet);
					if (CommonLib.WorkType == WorkType.Server)
						CommonLib.Net.SendPackage(PackageFlag.AddToFurnitureSet, WriteAddToFurnitureSet(item2, furnitureSet));
				}
				ComponentFurnitureInventory.FurnitureSet = furnitureSet;
			}
			Invalidate();
			string text2 = string.Format(LanguageControl.Get(fName, 1), list2.Count);
			if (num > 0)
			{
				text2 += string.Format(LanguageControl.Get(fName, 2), num);
			}
			if (num2 > 0)
			{
				text2 += string.Format(LanguageControl.Get(fName, 3), num2, 65535);
			}
			DialogsManager.ShowDialog(m_componentPlayer.GuiWidget, new MessageDialog(LanguageControl.Get(fName, 4), text2.Trim(), LanguageControl.Get("Usual", "ok"), null, null));
		}

		public void ImportFurnitureSet(SubsystemTerrain subsystemTerrain)
		{
			FurniturePacksManager.UpdateFurniturePacksList();
			if (FurniturePacksManager.FurniturePackNames.Count() == 0)
			{
				DialogsManager.ShowDialog(m_componentPlayer.GuiWidget, new MessageDialog(LanguageControl.Get(fName, 18), LanguageControl.Get(fName, 19), LanguageControl.Get("Usual", "ok"), null, null));
			}
			else
			{
				DialogsManager.ShowDialog(m_componentPlayer.GuiWidget, new ListSelectionDialog(LanguageControl.Get(fName, 20), FurniturePacksManager.FurniturePackNames, 64f, (object s) => FurniturePacksManager.GetDisplayName((string)s), delegate (object s)
				{
					try
					{
						string text = (string)s;
						if (CommonLib.WorkType == WorkType.Client)
                        {
							CommonLib.Net.SendPackage(PackageFlag.ImportFurnitureSetRequest, w => w.Put(text));
							return;
						}
						ImportFurnitureSet(subsystemTerrain, text);
					}
					catch (Exception ex)
					{
						DialogsManager.ShowDialog(m_componentPlayer.GuiWidget, new MessageDialog(LanguageControl.Get(fName, 5), ex.Message, LanguageControl.Get("Usual", "ok"), null, null));
					}
				}));
			}
		}

		public void ExportFurnitureSet()
		{
			try
			{
				FurnitureDesign[] designs = SubsystemFurnitureBlockBehavior.GetFurnitureSetDesigns(ComponentFurnitureInventory.FurnitureSet).ToArray();
				string displayName = FurniturePacksManager.GetDisplayName(FurniturePacksManager.CreateFurniturePack(ComponentFurnitureInventory.FurnitureSet.Name, designs));
				DialogsManager.ShowDialog(m_componentPlayer.GuiWidget, new MessageDialog(LanguageControl.Get(fName, 21), string.Format(LanguageControl.Get(fName, 22), displayName), LanguageControl.Get("Usual", "ok"), null, null));
			}
			catch (Exception ex)
			{
				DialogsManager.ShowDialog(m_componentPlayer.GuiWidget, new MessageDialog(LanguageControl.Get(fName, 23), ex.Message, LanguageControl.Get("Usual", "ok"), null, null));
			}
		}
	}
}
