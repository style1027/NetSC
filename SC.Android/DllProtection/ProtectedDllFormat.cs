using System;
using System.IO;
using System.Text;

namespace SC.Android.DllProtection
{
    /// <summary>
    /// 受保护的DLL文件格式处理类
    /// 文件格式：[魔数8字节][版本4字节][原始长度4字节][保留字段4字节][数据变长]
    /// </summary>
    public static class ProtectedDllFormat
    {
        // 魔数："SC2ENCRY"
        private static readonly byte[] MAGIC_HEADER = { 0x53, 0x43, 0x32, 0x45, 0x4E, 0x43, 0x52, 0x59 };
        
        // 当前格式版本
        private const uint FORMAT_VERSION = 0x00000001;
        
        // 文件头总长度：魔数8 + 版本4 + 原始长度4 + 保留4 = 20字节
        private const int HEADER_SIZE = 20;

        /// <summary>
        /// 受保护DLL文件的头部信息
        /// </summary>
        public class ProtectedDllHeader
        {
            public byte[] MagicHeader { get; set; }
            public uint Version { get; set; }
            public uint OriginalLength { get; set; }
            public uint Reserved { get; set; }

            public ProtectedDllHeader()
            {
                MagicHeader = new byte[8];
                Version = FORMAT_VERSION;
                OriginalLength = 0;
                Reserved = 0;
            }

            /// <summary>
            /// 验证魔数是否正确
            /// </summary>
            public bool IsValidMagic()
            {
                if (MagicHeader == null || MagicHeader.Length != 8)
                    return false;

                for (int i = 0; i < 8; i++)
                {
                    if (MagicHeader[i] != MAGIC_HEADER[i])
                        return false;
                }
                return true;
            }

            /// <summary>
            /// 验证版本是否支持
            /// </summary>
            public bool IsSupportedVersion()
            {
                return Version == FORMAT_VERSION;
            }
        }

        /// <summary>
        /// 检查文件是否为受保护的DLL格式
        /// </summary>
        /// <param name="filePath">文件路径</param>
        /// <returns>如果是受保护格式返回true</returns>
        public static bool IsProtectedDll(string filePath)
        {
            try
            {
                using (var stream = File.OpenRead(filePath))
                {
                    return IsProtectedDll(stream);
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 检查流是否为受保护的DLL格式
        /// </summary>
        /// <param name="stream">输入流</param>
        /// <returns>如果是受保护格式返回true</returns>
        public static bool IsProtectedDll(Stream stream)
        {
            try
            {
                if (stream.Length < HEADER_SIZE)
                    return false;

                long originalPosition = stream.Position;
                stream.Position = 0;

                byte[] magicBuffer = new byte[8];
                int bytesRead = stream.Read(magicBuffer, 0, 8);
                
                stream.Position = originalPosition;

                if (bytesRead != 8)
                    return false;

                for (int i = 0; i < 8; i++)
                {
                    if (magicBuffer[i] != MAGIC_HEADER[i])
                        return false;
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 读取受保护DLL文件的头部信息
        /// </summary>
        /// <param name="stream">输入流</param>
        /// <returns>头部信息，失败返回null</returns>
        public static ProtectedDllHeader ReadHeader(Stream stream)
        {
            try
            {
                if (stream.Length < HEADER_SIZE)
                    return null;

                long originalPosition = stream.Position;
                stream.Position = 0;

                var header = new ProtectedDllHeader();

                // 读取魔数
                stream.Read(header.MagicHeader, 0, 8);

                // 读取版本（小端序）
                byte[] versionBytes = new byte[4];
                stream.Read(versionBytes, 0, 4);
                header.Version = BitConverter.ToUInt32(versionBytes, 0);

                // 读取原始长度（小端序）
                byte[] lengthBytes = new byte[4];
                stream.Read(lengthBytes, 0, 4);
                header.OriginalLength = BitConverter.ToUInt32(lengthBytes, 0);

                // 读取保留字段（小端序）
                byte[] reservedBytes = new byte[4];
                stream.Read(reservedBytes, 0, 4);
                header.Reserved = BitConverter.ToUInt32(reservedBytes, 0);

                stream.Position = originalPosition;

                return header;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 从受保护的DLL文件中提取原始数据
        /// </summary>
        /// <param name="stream">输入流</param>
        /// <returns>原始DLL数据，失败返回null</returns>
        public static byte[] ExtractOriginalData(Stream stream)
        {
            try
            {
                var header = ReadHeader(stream);
                if (header == null || !header.IsValidMagic() || !header.IsSupportedVersion())
                    return null;

                // 验证文件长度
                long expectedFileSize = HEADER_SIZE + header.OriginalLength;
                if (stream.Length != expectedFileSize)
                    return null;

                // 读取数据部分
                stream.Position = HEADER_SIZE;
                byte[] data = new byte[header.OriginalLength];
                int bytesRead = stream.Read(data, 0, (int)header.OriginalLength);

                if (bytesRead != header.OriginalLength)
                    return null;

                return data;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 创建受保护的DLL文件
        /// </summary>
        /// <param name="originalData">原始DLL数据</param>
        /// <param name="outputStream">输出流</param>
        /// <returns>成功返回true</returns>
        public static bool CreateProtectedDll(byte[] originalData, Stream outputStream)
        {
            try
            {
                if (originalData == null || originalData.Length == 0)
                    return false;

                // 写入魔数
                outputStream.Write(MAGIC_HEADER, 0, 8);

                // 写入版本（小端序）
                byte[] versionBytes = BitConverter.GetBytes(FORMAT_VERSION);
                outputStream.Write(versionBytes, 0, 4);

                // 写入原始长度（小端序）
                byte[] lengthBytes = BitConverter.GetBytes((uint)originalData.Length);
                outputStream.Write(lengthBytes, 0, 4);

                // 写入保留字段（小端序）
                byte[] reservedBytes = BitConverter.GetBytes((uint)0);
                outputStream.Write(reservedBytes, 0, 4);

                // 写入数据（当前阶段直接写入原始数据）
                outputStream.Write(originalData, 0, originalData.Length);

                outputStream.Flush();
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 获取格式信息的字符串表示
        /// </summary>
        /// <param name="header">头部信息</param>
        /// <returns>格式信息字符串</returns>
        public static string GetFormatInfo(ProtectedDllHeader header)
        {
            if (header == null)
                return "无效的头部信息";

            var sb = new StringBuilder();
            sb.AppendLine($"魔数: {Encoding.ASCII.GetString(header.MagicHeader)}");
            sb.AppendLine($"版本: 0x{header.Version:X8}");
            sb.AppendLine($"原始长度: {header.OriginalLength} 字节");
            sb.AppendLine($"保留字段: 0x{header.Reserved:X8}");
            sb.AppendLine($"魔数有效: {header.IsValidMagic()}");
            sb.AppendLine($"版本支持: {header.IsSupportedVersion()}");

            return sb.ToString();
        }
    }
}
