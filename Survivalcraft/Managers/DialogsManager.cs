using Engine;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Game
{
    public static class DialogsManager
    {
        public class AnimationData
        {
            public float Factor;
            public int Direction;
            public RectangleWidget CoverRectangle = new RectangleWidget
            {
                OutlineColor = Color.Transparent,
                FillColor = new Color(0, 0, 0, 192),
                IsHitTestVisible = true
            };
        }

        public static Dictionary<Dialog, AnimationData> m_animationData = new Dictionary<Dialog, AnimationData>();
        public static List<Dialog> m_dialogs = new List<Dialog>();
        private static List<Dialog> m_loadingDialogs = new List<Dialog>();
        public static List<Dialog> m_toRemove = new List<Dialog>();
        public static ReadOnlyList<Dialog> Dialogs => new ReadOnlyList<Dialog>(m_dialogs);

        public static bool HasDialogs(Widget parentWidget)
        {
            if (parentWidget == null)
            {
                parentWidget = ScreensManager.CurrentScreen ?? ScreensManager.RootWidget;
            }
            foreach (Dialog dialog in m_dialogs)
            {
                if (dialog.ParentWidget == parentWidget)
                {
                    return true;
                }
            }
            return false;
        }

        public static void ShowDialog(ContainerWidget parentWidget, Dialog dialog)
        {
            Dispatcher.Dispatch(delegate
            {
                if (!m_dialogs.Contains(dialog))
                {
                    if (parentWidget == null)
                    {
                        parentWidget = ScreensManager.CurrentScreen ?? ScreensManager.RootWidget;
                    }

                   

                    dialog.WidgetsHierarchyInput = null;
                    m_dialogs.Add(dialog);
                    var animationData = new AnimationData
                    {
                        Direction = 1
                    };
                    m_animationData[dialog] = animationData;
                    parentWidget.Children.Add(animationData.CoverRectangle);
                    if (dialog.ParentWidget != null)
                    {
                        dialog.ParentWidget.Children.Remove(dialog);
                    }
                    parentWidget.Children.Add(dialog);
                    UpdateDialog(dialog, animationData);
                    dialog.Input.Clear();
                }
               
            });
        }

        public static void HideDialog(Dialog dialog)
        {
            Dispatcher.Dispatch(delegate
            {
                if (m_dialogs.Contains(dialog))
                {
                   
                    dialog.ParentWidget.Input.Clear();
                    dialog.WidgetsHierarchyInput = new WidgetInput(WidgetInputDevice.None);
                    m_dialogs.Remove(dialog);
                    m_animationData[dialog].Direction = -1;

                   
                    }
               
            });
        }

        public static void HideLoaddingDialogs()
        {
            Dialog[] array = m_loadingDialogs.ToArray();
            for (int i = 0; i < array.Length; i++)
            {
              
                HideDialog(array[i]);
            }
            m_loadingDialogs.Clear();
        }

        public static void HideAllDialogs()
        {
            Dialog[] array = m_dialogs.ToArray();
            for (int i = 0; i < array.Length; i++)
            {
              
                HideDialog(array[i]);
            }
        }

        public static void Alert(string title, string msg, ContainerWidget parentWidget = null)
        {
            Console.WriteLine($"显示警告对话框: 标题={title}, 消息={msg}");
            ShowDialog(parentWidget, new MessageDialog(title, msg, LanguageControl.Ok, null, null));
        }

        public static void Alert(string msg, ContainerWidget parentWidget = null)
        {
            Alert("提示", msg, parentWidget);
        }

        public static void Confirm(string msg, Action<MessageDialogButton> clickEvent, ContainerWidget parentWidget = null)
        {
            MessageDialog dialog = null;
            dialog = new MessageDialog("提示", msg, LanguageControl.Yes, LanguageControl.No, e => { HideDialog(dialog); clickEvent(e); });
            Console.WriteLine($"显示确认对话框: 消息={msg}");
            ShowDialog(parentWidget, dialog);
        }

        public static void Promit(string title, string defaultValue, Action<string> Ok, int maxTextLength = 64, ContainerWidget parentWidget = null)
        {
            Console.WriteLine($"显示输入框对话框: 标题={title}, 默认值={defaultValue}");
            ShowDialog(parentWidget, new TextBoxDialog(title, defaultValue, maxTextLength, Ok));
        }

        public static void Loading(string title, string msg)
        {
            var dialog = new BusyDialog(title, msg);
            Console.WriteLine($"显示加载对话框: 标题={title}, 消息={msg}");
            ShowDialog(null, dialog);
            m_loadingDialogs.Add(dialog);
        }

        public static void Loading(string msg)
        {
            Loading(string.Empty, msg);
        }

        public static void Update()
        {
            
            foreach (KeyValuePair<Dialog, AnimationData> animationDatum in m_animationData)
            {
                Dialog key = animationDatum.Key;
                AnimationData value = animationDatum.Value;
                if (value.Direction > 0)
                {
                    value.Factor = MathUtils.Min(value.Factor + 6f * Time.FrameDuration, 1f);
                }
                else if (value.Direction < 0)
                {
                    value.Factor = MathUtils.Max(value.Factor - 6f * Time.FrameDuration, 0f);
                    if (value.Factor <= 0f)
                    {
                        m_toRemove.Add(key);
                    }
                }
                UpdateDialog(key, value);
            }
            foreach (Dialog item in m_toRemove)
            {
                AnimationData animationData = m_animationData[item];
                m_animationData.Remove(item);
                item.ParentWidget.Children.Remove(item);
                animationData.CoverRectangle.ParentWidget.Children.Remove(animationData.CoverRectangle);
            }
            m_toRemove.Clear();
        }

        public static void UpdateDialog(Dialog dialog, AnimationData animationData)
        {
            if (animationData.Factor < 1f)
            {
                float factor = animationData.Factor;
                float num = 0.75f + 0.25f * MathUtils.Pow(animationData.Factor, 0.25f);
                dialog.RenderTransform = Matrix.CreateTranslation((0f - dialog.ActualSize.X) / 2f, (0f - dialog.ActualSize.Y) / 2f, 0f) * Matrix.CreateScale(num, num, 1f) * Matrix.CreateTranslation(dialog.ActualSize.X / 2f, dialog.ActualSize.Y / 2f, 0f);
                dialog.ColorTransform = Color.White * factor;
                animationData.CoverRectangle.ColorTransform = Color.White * factor;
            }
            else
            {
                dialog.RenderTransform = Matrix.Identity;
                dialog.ColorTransform = Color.White;
                animationData.CoverRectangle.ColorTransform = Color.White;
            }
        }
    }
}
