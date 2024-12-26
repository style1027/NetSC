using Engine;
using System;
using System.Linq;
using System.Xml.Linq;

namespace Game
{
    public class MessageWidget : CanvasWidget
    {
        public string m_message;

        public double m_messageStartTime;

        public float m_duration;

        public Color m_color;

        public bool m_blinking;

        public AutoCanvasWidget m_autoCanvasWidget;

        public MessageWidget()
        {
            m_autoCanvasWidget = new AutoCanvasWidget() { Size = new Vector2(660, 180) };
        }

        public void DisplayMessage(string text, Color color, bool blinking)
        {
            m_message = text;
            Children.Clear();
            m_autoCanvasWidget.ContentText = text;
            Children.Add(m_autoCanvasWidget);
            m_autoCanvasWidget.HorizontalAlignment = WidgetAlignment.Center;
            m_autoCanvasWidget.VerticalAlignment = WidgetAlignment.Far;
            m_messageStartTime = Time.RealTime;
            m_duration = blinking ? 6f : (4f + MathUtils.Min(1f * m_message.Count((char c) => c == '\n'), 4f));
            m_color = color;
            m_blinking = blinking;
        }

        public override void Update()
        {
            if (m_autoCanvasWidget == null) return;
            double realTime = Time.RealTime;
            if (!string.IsNullOrEmpty(m_message))
            {
                float num;
                if (m_blinking)
                {
                    num = MathUtils.Saturate(1f * (float)(m_messageStartTime + m_duration - realTime));
                    if (realTime - m_messageStartTime < 0.417)
                    {
                        num *= MathUtils.Lerp(0.25f, 1f, 0.5f * (1f - MathUtils.Cos((float)Math.PI * 12f * (float)(realTime - m_messageStartTime))));
                    }
                }
                else
                {
                    num = MathUtils.Saturate(MathUtils.Min(3f * (float)(realTime - m_messageStartTime), 1f * (float)(m_messageStartTime + m_duration - realTime)));
                }
                m_autoCanvasWidget.ColorTransform = m_color * num;
                m_autoCanvasWidget.IsVisible = true;
                //m_labelWidget.Text = m_message;
                if (realTime - m_messageStartTime > m_duration)
                {
                    m_message = null;
                }
            }
            else
            {
                m_autoCanvasWidget.IsVisible = false;
            }
        }
    }
}
