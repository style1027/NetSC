using Engine.Media;
using OpenTK.Graphics.ES20;
using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Engine.Graphics
{
	public sealed class RenderTarget2D : Texture2D
	{
        private DepthFormat m_depthFormat;

        internal int m_frameBuffer;

		internal int m_depthBuffer;

		public DepthFormat DepthFormat
		{
            get
            {
                return m_depthFormat;
            }
            set
            {
                m_depthFormat = value;
            }
        }

		public RenderTarget2D(int width, int height, int mipLevelsCount, ColorFormat colorFormat, DepthFormat depthFormat)
			: base(width, height, mipLevelsCount, colorFormat)
		{
			try
			{
				InitializeRenderTarget2D(width, height, mipLevelsCount, colorFormat, depthFormat);
				AllocateRenderTarget();
			}
			catch
			{
				Dispose();
				throw;
			}
		}

		public override void Dispose()
		{
			base.Dispose();
			DeleteRenderTarget();
		}

		public void GetData<T>(T[] target, int targetStartIndex, Rectangle sourceRectangle) where T : struct
		{
			VerifyParametersGetData(target, targetStartIndex, sourceRectangle);
			GCHandle gCHandle = GCHandle.Alloc(target, GCHandleType.Pinned);
			try
			{
                GLWrapper.BindFramebuffer(m_frameBuffer);
                GL.ReadPixels(sourceRectangle.Left, sourceRectangle.Top, sourceRectangle.Width, sourceRectangle.Height, All.Rgba, All.UnsignedByte, gCHandle.AddrOfPinnedObject());
            }
			finally
			{
				gCHandle.Free();
			}
		}

		public void GenerateMipMaps()
		{
			GLWrapper.BindTexture(All.Texture2D, m_texture, forceBind: false);
			GL.GenerateMipmap(All.Texture2D);
		}

		internal override void HandleDeviceLost()
		{
			DeleteRenderTarget();
		}

        internal override void HandleDeviceReset()
		{
			AllocateRenderTarget();
		}

		private void AllocateRenderTarget()
		{
			GL.GenFramebuffers(1, out m_frameBuffer);
			GLWrapper.BindFramebuffer(m_frameBuffer);
			GL.FramebufferTexture2D(All.Framebuffer, All.ColorAttachment0, All.Texture2D, m_texture, 0);
			if (DepthFormat != 0)
			{
				GL.GenRenderbuffers(1, out m_depthBuffer);
				GL.BindRenderbuffer(All.Renderbuffer, m_depthBuffer);
				GL.RenderbufferStorage(All.Renderbuffer, GLWrapper.TranslateDepthFormat(DepthFormat), base.Width, base.Height);
				GL.FramebufferRenderbuffer(All.Framebuffer, All.DepthAttachment, All.Renderbuffer, m_depthBuffer);
				GL.FramebufferRenderbuffer(All.Framebuffer, All.StencilAttachment, All.Renderbuffer, 0);
			}
			else
			{
				GL.FramebufferRenderbuffer(All.Framebuffer, All.DepthAttachment, All.Renderbuffer, 0);
				GL.FramebufferRenderbuffer(All.Framebuffer, All.StencilAttachment, All.Renderbuffer, 0);
			}
			FramebufferErrorCode framebufferErrorCode = GL.CheckFramebufferStatus(All.Framebuffer);
			if (framebufferErrorCode != FramebufferErrorCode.FramebufferComplete)
			{
				throw new InvalidOperationException($"Error creating framebuffer ({framebufferErrorCode.ToString()}).");
			}
		}

		private void DeleteRenderTarget()
		{
			if (m_depthBuffer != 0)
			{
				GL.DeleteRenderbuffers(1, ref m_depthBuffer);
				m_depthBuffer = 0;
			}
			if (m_frameBuffer != 0)
			{
				GLWrapper.DeleteFramebuffer(m_frameBuffer);
				m_frameBuffer = 0;
			}
		}

		public static void Save(RenderTarget2D renderTarget, Stream stream, ImageFileFormat format, bool saveAlpha)
		{
			if (renderTarget.ColorFormat != 0)
			{
				throw new InvalidOperationException("Unsupported color format.");
			}
			Image image = new Image(renderTarget.Width, renderTarget.Height);
			renderTarget.GetData(image.Pixels, 0, new Rectangle(0, 0, renderTarget.Width, renderTarget.Height));
			Image.Save(image, stream, format, saveAlpha);
		}

        public static RenderTarget2D Load(Color color, int width, int height)
        {
            RenderTarget2D renderTarget2D = new RenderTarget2D(width, height, 1, ColorFormat.Rgba8888, DepthFormat.None);
            Color[] array = new Color[width * height];
            for (int i = 0; i < array.Length; i++)
            {
                array[i] = color;
            }
            renderTarget2D.SetData(0, array);
            return renderTarget2D;
        }

        public new static RenderTarget2D Load(Image image, int mipLevelsCount = 1)
        {
            RenderTarget2D renderTarget2D = new RenderTarget2D(image.Width, image.Height, mipLevelsCount, ColorFormat.Rgba8888, DepthFormat.None);
            if (mipLevelsCount > 1)
            {
                throw new InvalidOperationException("In this version, mipLevelsCount is not supported to be greater than 1");
            }
            else
            {
                renderTarget2D.SetData(0, image.Pixels);
            }
            return renderTarget2D;
        }

        public new static RenderTarget2D Load(Stream stream, bool premultiplyAlpha = false, int mipLevelsCount = 1)
        {
            Image image = Image.Load(stream);
            if (premultiplyAlpha)
            {
                Image.PremultiplyAlpha(image);
            }
            return Load(image, mipLevelsCount);
        }

        public new static RenderTarget2D Load(string fileName, bool premultiplyAlpha = false, int mipLevelsCount = 1)
        {
            Stream stream = Storage.OpenFile(fileName, OpenFileMode.Read);
            return Load(stream, premultiplyAlpha, mipLevelsCount);
        }

		/*
        public static Image Save(RenderTarget2D renderTarget)
        {
            if (renderTarget.ColorFormat != ColorFormat.Rgba8888)
            {
                throw new InvalidOperationException("Unsupported color format.");
            }
            return renderTarget.GetData(new Rectangle(0, 0, renderTarget.Width, renderTarget.Height));
        }
		*/

        public override int GetGpuMemoryUsage()
		{
			return base.GetGpuMemoryUsage() + DepthFormat.GetSize() * base.Width * base.Height;
		}

		private void InitializeRenderTarget2D(int width, int height, int mipLevelsCount, ColorFormat colorFormat, DepthFormat depthFormat)
		{
			DepthFormat = depthFormat;
		}

        public static void Save(RenderTarget2D renderTarget, string fileName, ImageFileFormat format, bool saveAlpha)
        {
            using (Stream stream = Storage.OpenFile(fileName, OpenFileMode.Create))
            {
                Save(renderTarget, stream, format, saveAlpha);
            }
        }

        private void VerifyParametersGetData<T>(T[] target, int targetStartIndex, Rectangle sourceRectangle) where T : struct
		{
			VerifyNotDisposed();
			int size = base.ColorFormat.GetSize();
			int num = Utilities.SizeOf<T>();
			if (target == null)
			{
				throw new ArgumentNullException("target");
			}
			if (num > size)
			{
				throw new ArgumentNullException("Target array element size is larger than pixel size.");
			}
			if (size % num != 0)
			{
				throw new ArgumentNullException("Pixel size is not an integer multiple of target array element size.");
			}
			if (sourceRectangle.Left < 0 || sourceRectangle.Width <= 0 || sourceRectangle.Top < 0 || sourceRectangle.Height <= 0 || sourceRectangle.Left + sourceRectangle.Width > base.Width || sourceRectangle.Top + sourceRectangle.Height > base.Height)
			{
				throw new ArgumentOutOfRangeException("sourceRectangle");
			}
			if (targetStartIndex < 0 || targetStartIndex >= target.Length)
			{
				throw new ArgumentOutOfRangeException("targetStartIndex");
			}
			if ((target.Length - targetStartIndex) * num < sourceRectangle.Width * sourceRectangle.Height * size)
			{
				throw new InvalidOperationException("Not enough space in target array.");
			}
		}

		/*
        public void VerifyParametersGetData(nint target, Rectangle sourceRectangle)
        {
            VerifyNotDisposed();
            if (target == IntPtr.Zero)
            {
                throw new ArgumentNullException("target");
            }
            if (sourceRectangle.Left < 0 || sourceRectangle.Width <= 0 || sourceRectangle.Top < 0 || sourceRectangle.Height <= 0 || sourceRectangle.Left + sourceRectangle.Width > base.Width || sourceRectangle.Top + sourceRectangle.Height > base.Height)
            {
                throw new ArgumentOutOfRangeException("sourceRectangle");
            }
        }
		*/

        public static void VerifyParametersSwap(RenderTarget2D renderTarget1, RenderTarget2D renderTarget2)
        {
            if (renderTarget1 == null)
            {
                throw new ArgumentNullException("renderTarget1");
            }
            if (renderTarget1 == null)
            {
                throw new ArgumentNullException("renderTarget2");
            }
            renderTarget1.VerifyNotDisposed();
            renderTarget2.VerifyNotDisposed();
        }
    }
}
