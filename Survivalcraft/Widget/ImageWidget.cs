using System;
using System.Collections.Generic;
using Engine.Graphics;
using Engine;
namespace Game
{
    public class ImageWidget : CanvasWidget
    {
        public Texture2D Texture { set; get; }
        public Vector2 startPoint = Vector2.Zero;
        public Vector2 endPoint = Vector2.One;
        public float RotateAngle { get; set; }
        public Color ColorTransForm { get; set; }
        public ImageWidget() {
            IsDrawRequired = true;
        }



        public override void Draw(DrawContext dc)
        {
            if (Texture != null)
            {
                TexturedBatch2D texturedBatch2D = dc.PrimitivesRenderer2D.TexturedBatch(Texture, useAlphaTest: false, 0, DepthStencilState.None, null, BlendState.NonPremultiplied, SamplerState.PointWrap);
                int count = texturedBatch2D.TriangleVertices.Count;
                texturedBatch2D.QueueQuad(Vector2.Zero, Size, 0f, startPoint, endPoint, ColorTransForm);
                texturedBatch2D.TransformTriangles(Matrix.CreateTranslation(-Size.X / 2f, -Size.Y / 2f, 0f) * Matrix.CreateRotationZ(RotateAngle) * Matrix.CreateTranslation(Size.X / 2f, Size.Y / 2f, 0f) * GlobalTransform, count);
            }
        }

    }
}
