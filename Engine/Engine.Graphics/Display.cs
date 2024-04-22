#if !NOGUI
using OpenTK.Graphics.ES30;
#endif
using System;
using System.Runtime.InteropServices;

namespace Engine.Graphics
{
    public static class Display
    {
		private static bool m_useReducedZRange = false;

        private static RenderTarget2D m_renderTarget;

        private static RasterizerState m_rasterizerState = RasterizerState.CullCounterClockwise;

        private static DepthStencilState m_depthStencilState = DepthStencilState.Default;

        private static BlendState m_blendState = BlendState.Opaque;

		public static bool UseReducedZRange
		{
			get
			{
				return m_useReducedZRange;
			}
			set
			{
				if (value != m_useReducedZRange)
				{
					m_useReducedZRange = value;
					foreach (GraphicsResource resource in GraphicsResource.m_resources)
					{
						(resource as Shader)?.CompileShaders();
					}
				}
			}
		}

		public static Point2 BackbufferSize
        {
            get;
            private set;
        }

        public static Viewport Viewport
        {
            get;
            set;
        }

        public static Rectangle ScissorRectangle
        {
            get;
            set;
        }

        public static RasterizerState RasterizerState
        {
            get
            {
                return m_rasterizerState;
            }
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                m_rasterizerState = value;
                value.IsLocked = true;
            }
        }

        public static DepthStencilState DepthStencilState
        {
            get
            {
                return m_depthStencilState;
            }
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                m_depthStencilState = value;
                value.IsLocked = true;
            }
        }

        public static BlendState BlendState
        {
            get
            {
                return m_blendState;
            }
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                m_blendState = value;
                value.IsLocked = true;
            }
        }

        public static RenderTarget2D RenderTarget
        {
            get
            {
                return m_renderTarget;
            }
            set
            {
                m_renderTarget = value;
                if (value != null)
                {
                    Viewport = new Viewport(0, 0, value.Width, value.Height);
                    ScissorRectangle = new Rectangle(0, 0, value.Width, value.Height);
                }
                else
                {
                    Viewport = new Viewport(0, 0, BackbufferSize.X, BackbufferSize.Y);
                    ScissorRectangle = new Rectangle(0, 0, BackbufferSize.X, BackbufferSize.Y);
                }
            }
        }
        
        public static event Action DeviceLost;

        public static event Action DeviceReset;

		public static int DrawCallCount;

        public static int LastDrawCallCount;

		public static void DrawUser<T>(PrimitiveType primitiveType, Shader shader, VertexDeclaration vertexDeclaration, T[] vertexData, int startVertex, int verticesCount) where T : struct
		{
#if !NOGUI
			VerifyParametersDrawUser(primitiveType, shader, vertexDeclaration, vertexData, startVertex, verticesCount);
			GCHandle gCHandle = GCHandle.Alloc(vertexData, GCHandleType.Pinned);
			try
			{
				GLWrapper.ApplyRenderTarget(RenderTarget);
				GLWrapper.ApplyViewportScissor(Viewport, ScissorRectangle, RasterizerState.ScissorTestEnable);
				GLWrapper.ApplyShaderAndBuffers(shader, vertexDeclaration, gCHandle.AddrOfPinnedObject() + startVertex * vertexDeclaration.VertexStride, 0, null);
				GLWrapper.ApplyRasterizerState(RasterizerState);
				GLWrapper.ApplyDepthStencilState(DepthStencilState);
				GLWrapper.ApplyBlendState(BlendState);
				GL.DrawArrays(GLWrapper.TranslatePrimitiveType(primitiveType), startVertex, verticesCount);
			}
			finally
			{
				DrawCallCount++;
				gCHandle.Free();
			}
#endif
		}

		public static void DrawUserIndexed<T>(PrimitiveType primitiveType, Shader shader, VertexDeclaration vertexDeclaration, T[] vertexData, int startVertex, int verticesCount, int[] indexData, int startIndex, int indicesCount) where T : struct
		{
#if !NOGUI
			VerifyParametersDrawUserIndexed(primitiveType, shader, vertexDeclaration, vertexData, startVertex, verticesCount, indexData, startIndex, indicesCount);
			GCHandle gCHandle = GCHandle.Alloc(vertexData, GCHandleType.Pinned);
			GCHandle gCHandle2 = GCHandle.Alloc(indexData, GCHandleType.Pinned);
			try
			{
				GLWrapper.ApplyRenderTarget(RenderTarget);
				GLWrapper.ApplyViewportScissor(Viewport, ScissorRectangle, RasterizerState.ScissorTestEnable);
				GLWrapper.ApplyShaderAndBuffers(shader, vertexDeclaration, gCHandle.AddrOfPinnedObject(), 0, 0);
				GLWrapper.ApplyRasterizerState(RasterizerState);
				GLWrapper.ApplyDepthStencilState(DepthStencilState);
				GLWrapper.ApplyBlendState(BlendState);
				GL.DrawElements(GLWrapper.TranslatePrimitiveType(primitiveType), indicesCount, All.UnsignedInt, gCHandle2.AddrOfPinnedObject() + 2 * startIndex);
			}
			finally
			{
				DrawCallCount++;
				gCHandle.Free();
				gCHandle2.Free();
			}
#endif
		}

		public static void Draw(PrimitiveType primitiveType, Shader shader, VertexBuffer vertexBuffer, int startVertex, int verticesCount)
		{
#if !NOGUI
			VerifyParametersDraw(primitiveType, shader, vertexBuffer, startVertex, verticesCount);
			GLWrapper.ApplyRenderTarget(RenderTarget);
			GLWrapper.ApplyViewportScissor(Viewport, ScissorRectangle, RasterizerState.ScissorTestEnable);
			GLWrapper.ApplyShaderAndBuffers(shader, vertexBuffer.VertexDeclaration, IntPtr.Zero, vertexBuffer.m_buffer, null);
			GLWrapper.ApplyRasterizerState(RasterizerState);
			GLWrapper.ApplyDepthStencilState(DepthStencilState);
			GLWrapper.ApplyBlendState(BlendState);
			DrawCallCount++;
			GL.DrawArrays(GLWrapper.TranslatePrimitiveType(primitiveType), startVertex, verticesCount);
#endif
		}

		public static void DrawIndexed(PrimitiveType primitiveType, Shader shader, VertexBuffer vertexBuffer, IndexBuffer indexBuffer, int startIndex, int indicesCount)
		{
#if !NOGUI
			VerifyParametersDrawIndexed(primitiveType, shader, vertexBuffer, indexBuffer, startIndex, indicesCount);
			GLWrapper.ApplyRenderTarget(RenderTarget);
			GLWrapper.ApplyViewportScissor(Viewport, ScissorRectangle, RasterizerState.ScissorTestEnable);
			GLWrapper.ApplyShaderAndBuffers(shader, vertexBuffer.VertexDeclaration, IntPtr.Zero, vertexBuffer.m_buffer, indexBuffer.m_buffer);
			GLWrapper.ApplyRasterizerState(RasterizerState);
			GLWrapper.ApplyDepthStencilState(DepthStencilState);
			GLWrapper.ApplyBlendState(BlendState);
			DrawCallCount++;
			GL.DrawElements(GLWrapper.TranslatePrimitiveType(primitiveType), indicesCount, GLWrapper.TranslateIndexFormat(indexBuffer.IndexFormat), new IntPtr(startIndex * indexBuffer.IndexFormat.GetSize()));
#endif
		}

		public static void Clear(Vector4? color, float? depth = null, int? stencil = null)
		{
#if !NOGUI
			GLWrapper.Clear(RenderTarget, color, depth, stencil);
#endif
		}

		public static void ResetGLStateCache()
		{
#if !NOGUI
			GLWrapper.InitializeCache();
#endif
		}

		internal static void Initialize()
		{
#if !NOGUI
			GLWrapper.Initialize();
			GLWrapper.InitializeCache();
#endif
			Resize();
		}

		internal static void Dispose()
		{
		}

		internal static void BeforeFrame()
		{
		}

		internal static void AfterFrame()
		{
			LastDrawCallCount = DrawCallCount;
			DrawCallCount = 0;
		}

		internal static void Resize()
        {
            BackbufferSize = new Point2(Window.Size.X, Window.Size.Y);
            Viewport = new Viewport(0, 0, Window.Size.X, Window.Size.Y);
            ScissorRectangle = new Rectangle(0, 0, Window.Size.X, Window.Size.Y);
        }

        public static long GetGpuMemoryUsage()
        {
            long num = 8 * BackbufferSize.X * BackbufferSize.Y;
            foreach (GraphicsResource resource in GraphicsResource.m_resources)
            {
                num += resource.GetGpuMemoryUsage();
            }
            return num;
        }

        public static void Clear(Color? color, float? depth = null, int? stencil = null)
        {
            Clear(color.HasValue ? new Vector4?(new Vector4(color.Value)) : null, depth, stencil);
        }

        internal static void VerifyParametersDrawUser<T>(PrimitiveType primitiveType, Shader shader, VertexDeclaration vertexDeclaration, T[] vertexData, int startVertex, int verticesCount) where T : struct
        {
            shader.VerifyNotDisposed();
            int num = Utilities.SizeOf<T>();
            ArgumentNullException.ThrowIfNull(shader);
            ArgumentNullException.ThrowIfNull(vertexDeclaration);
            ArgumentNullException.ThrowIfNull(vertexData);
            if (vertexDeclaration.VertexStride / num * num != vertexDeclaration.VertexStride)
            {
                throw new InvalidOperationException($"Vertex is not an integer multiple of array element, vertex stride is {vertexDeclaration.VertexStride}, array element is {num}.");
            }
            if (startVertex < 0 || verticesCount < 0 || startVertex + verticesCount > vertexData.Length)
            {
                throw new ArgumentException("Vertices range is out of bounds.");
            }
        }

        internal static void VerifyParametersDrawUserIndexed<T>(PrimitiveType primitiveType, Shader shader, VertexDeclaration vertexDeclaration, T[] vertexData, int startVertex, int verticesCount, int[] indexData, int startIndex, int indicesCount) where T : struct
        {
            shader.VerifyNotDisposed();
            int num = Utilities.SizeOf<T>();
            ArgumentNullException.ThrowIfNull(shader);
            ArgumentNullException.ThrowIfNull(vertexDeclaration);
            ArgumentNullException.ThrowIfNull(vertexData);
            ArgumentNullException.ThrowIfNull(indexData);
            if (vertexDeclaration.VertexStride / num * num != vertexDeclaration.VertexStride)
            {
                throw new InvalidOperationException($"Vertex is not an integer multiple of array element, vertex stride is {vertexDeclaration.VertexStride}, array element is {num}.");
            }
            if (startVertex < 0 || verticesCount < 0 || startVertex + verticesCount > vertexData.Length)
            {
                throw new ArgumentException("Vertices range is out of bounds.");
            }
            if (startIndex < 0 || indicesCount < 0 || startIndex + indicesCount > indexData.Length)
            {
                throw new ArgumentException("Indices range is out of bounds.");
            }
        }

        internal static void VerifyParametersDraw(PrimitiveType primitiveType, Shader shader, VertexBuffer vertexBuffer, int startVertex, int verticesCount)
        {
            shader.VerifyNotDisposed();
            vertexBuffer.VerifyNotDisposed();
            ArgumentNullException.ThrowIfNull(shader);
            ArgumentNullException.ThrowIfNull(vertexBuffer);
            if (startVertex < 0 || verticesCount < 0 || startVertex + verticesCount > vertexBuffer.VerticesCount)
            {
                throw new ArgumentException("Vertices range is out of bounds.");
            }
        }

        internal static void VerifyParametersDrawIndexed(PrimitiveType primitiveType, Shader shader, VertexBuffer vertexBuffer, IndexBuffer indexBuffer, int startIndex, int indicesCount)
        {
            shader.VerifyNotDisposed();
            vertexBuffer.VerifyNotDisposed();
            indexBuffer.VerifyNotDisposed();
            ArgumentNullException.ThrowIfNull(shader);
            ArgumentNullException.ThrowIfNull(vertexBuffer);
            ArgumentNullException.ThrowIfNull(indexBuffer);
            if (startIndex < 0 || indicesCount < 0 || startIndex + indicesCount > indexBuffer.IndicesCount)
            {
                throw new ArgumentException("Indices range is out of bounds.");
            }
        }

        internal static void HandleDeviceLost()
        {
            foreach (GraphicsResource resource in GraphicsResource.m_resources)
            {
                resource.HandleDeviceLost();
            }
            Display.DeviceLost?.Invoke();
        }

        internal static void HandleDeviceReset()
        {
            foreach (GraphicsResource resource in GraphicsResource.m_resources)
            {
                resource.HandleDeviceReset();
            }
            Display.DeviceReset?.Invoke();
        }
    }
}
