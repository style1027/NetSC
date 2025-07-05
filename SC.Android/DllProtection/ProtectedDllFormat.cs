using System;
using System.IO;
using System.Text;

namespace SC.Android.DllProtection
{
    /// <summary>
    /// 受保护的DLL文件格式处理类
    /// 文件格式：
    /// V1: [魔数8字节][版本4字节][原始长度4字节][保留字段4字节][数据变长]
    /// V2: [魔数8字节][版本4字节][原始长度4字节][加密标志4字节][盐值长度4字节][盐值变长][IV长度4字节][IV变长][加密数据变长]
    /// </summary>
    public static class ProtectedDllFormat
    {
        // 魔数："SC2ENCRY"
        private static readonly byte[] MAGIC_HEADER = { 0x53, 0x43, 0x32, 0x45, 0x4E, 0x43, 0x52, 0x59 };

        // 格式版本
        private const uint FORMAT_VERSION_V1 = 0x00000001; // 无加密版本
        private const uint FORMAT_VERSION_V2 = 0x00000002; // AES加密版本

        // 加密标志
        private const uint ENCRYPTION_NONE = 0x00000000;   // 无加密
        private const uint ENCRYPTION_AES256 = 0x00000001; // AES-256-CBC加密

        // 基础头部长度：魔数8 + 版本4 + 原始长度4 + 加密标志4 = 20字节
        private const int BASE_HEADER_SIZE = 20;

        // 获取默认密码
        private static string GetDefaultPassword()
        {
            return KeyManager.GetDefaultKey();
        }

        /// <summary>
        /// 受保护DLL文件的头部信息
        /// </summary>
        public class ProtectedDllHeader
        {
            public byte[] MagicHeader { get; set; }
            public uint Version { get; set; }
            public uint OriginalLength { get; set; }
            public uint EncryptionFlags { get; set; }
            public byte[] Salt { get; set; }
            public byte[] IV { get; set; }

            public ProtectedDllHeader()
            {
                MagicHeader = new byte[8];
                Version = FORMAT_VERSION_V2;
                OriginalLength = 0;
                EncryptionFlags = ENCRYPTION_AES256;
                Salt = null;
                IV = null;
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
                return Version == FORMAT_VERSION_V1 || Version == FORMAT_VERSION_V2;
            }

            /// <summary>
            /// 检查是否使用加密
            /// </summary>
            public bool IsEncrypted()
            {
                return Version == FORMAT_VERSION_V2 && EncryptionFlags == ENCRYPTION_AES256;
            }

            /// <summary>
            /// 检查是否为V1格式（无加密）
            /// </summary>
            public bool IsV1Format()
            {
                return Version == FORMAT_VERSION_V1;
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
                if (stream.Length < BASE_HEADER_SIZE)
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
                if (stream.Length < BASE_HEADER_SIZE)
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

                // 读取加密标志（小端序）
                byte[] encryptionBytes = new byte[4];
                stream.Read(encryptionBytes, 0, 4);
                header.EncryptionFlags = BitConverter.ToUInt32(encryptionBytes, 0);

                // 如果是V2格式且使用加密，读取盐值和IV
                if (header.Version == FORMAT_VERSION_V2 && header.EncryptionFlags == ENCRYPTION_AES256)
                {
                    // 读取盐值长度
                    byte[] saltLengthBytes = new byte[4];
                    stream.Read(saltLengthBytes, 0, 4);
                    uint saltLength = BitConverter.ToUInt32(saltLengthBytes, 0);

                    // 读取盐值
                    header.Salt = new byte[saltLength];
                    stream.Read(header.Salt, 0, (int)saltLength);

                    // 读取IV长度
                    byte[] ivLengthBytes = new byte[4];
                    stream.Read(ivLengthBytes, 0, 4);
                    uint ivLength = BitConverter.ToUInt32(ivLengthBytes, 0);

                    // 读取IV
                    header.IV = new byte[ivLength];
                    stream.Read(header.IV, 0, (int)ivLength);
                }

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

                // 计算数据开始位置
                long dataStartPosition;
                if (header.IsV1Format())
                {
                    // V1格式：基础头部后直接是数据
                    dataStartPosition = BASE_HEADER_SIZE;
                }
                else if (header.IsEncrypted())
                {
                    // V2加密格式：基础头部 + 盐值长度4 + 盐值 + IV长度4 + IV
                    dataStartPosition = BASE_HEADER_SIZE + 4 + header.Salt.Length + 4 + header.IV.Length;
                }
                else
                {
                    // V2非加密格式：基础头部后直接是数据
                    dataStartPosition = BASE_HEADER_SIZE;
                }

                // 计算数据长度
                long dataLength = stream.Length - dataStartPosition;

                // 读取数据部分
                stream.Position = dataStartPosition;
                byte[] data = new byte[dataLength];
                int bytesRead = stream.Read(data, 0, (int)dataLength);

                if (bytesRead != dataLength)
                    return null;

                // 如果数据是加密的，进行解密
                if (header.IsEncrypted())
                {
                    try
                    {
                        // 使用AES解密
                        byte[] key = AesEncryption.GenerateKey(GetDefaultPassword(), header.Salt);
                        byte[] decryptedData = AesEncryption.Decrypt(data, key, header.IV);

                        // 验证解密后的数据长度是否与头部记录的原始长度一致
                        if (decryptedData.Length != header.OriginalLength)
                        {
                            return null;
                        }

                        return decryptedData;
                    }
                    catch
                    {
                        return null;
                    }
                }
                else
                {
                    // 非加密数据直接返回
                    return data;
                }
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 创建受保护的DLL文件（使用AES加密）
        /// </summary>
        /// <param name="originalData">原始DLL数据</param>
        /// <param name="outputStream">输出流</param>
        /// <returns>成功返回true</returns>
        public static bool CreateProtectedDll(byte[] originalData, Stream outputStream)
        {
            return CreateProtectedDll(originalData, outputStream, true);
        }

        /// <summary>
        /// 创建受保护的DLL文件
        /// </summary>
        /// <param name="originalData">原始DLL数据</param>
        /// <param name="outputStream">输出流</param>
        /// <param name="useEncryption">是否使用加密</param>
        /// <returns>成功返回true</returns>
        public static bool CreateProtectedDll(byte[] originalData, Stream outputStream, bool useEncryption)
        {
            try
            {
                if (originalData == null || originalData.Length == 0)
                    return false;

                // 写入魔数
                outputStream.Write(MAGIC_HEADER, 0, 8);

                // 写入版本（小端序）
                uint version = useEncryption ? FORMAT_VERSION_V2 : FORMAT_VERSION_V1;
                byte[] versionBytes = BitConverter.GetBytes(version);
                outputStream.Write(versionBytes, 0, 4);

                // 写入原始长度（小端序）
                byte[] lengthBytes = BitConverter.GetBytes((uint)originalData.Length);
                outputStream.Write(lengthBytes, 0, 4);

                if (useEncryption)
                {
                    // 写入加密标志（小端序）
                    byte[] encryptionBytes = BitConverter.GetBytes(ENCRYPTION_AES256);
                    outputStream.Write(encryptionBytes, 0, 4);

                    // 生成盐值和IV
                    byte[] salt = AesEncryption.GenerateSalt();
                    byte[] iv = AesEncryption.GenerateIV();

                    // 写入盐值长度和盐值
                    byte[] saltLengthBytes = BitConverter.GetBytes((uint)salt.Length);
                    outputStream.Write(saltLengthBytes, 0, 4);
                    outputStream.Write(salt, 0, salt.Length);

                    // 写入IV长度和IV
                    byte[] ivLengthBytes = BitConverter.GetBytes((uint)iv.Length);
                    outputStream.Write(ivLengthBytes, 0, 4);
                    outputStream.Write(iv, 0, iv.Length);

                    // 加密数据
                    byte[] key = AesEncryption.GenerateKey(GetDefaultPassword(), salt);
                    byte[] encryptedData = AesEncryption.Encrypt(originalData, key, iv);

                    // 写入加密数据
                    outputStream.Write(encryptedData, 0, encryptedData.Length);
                }
                else
                {
                    // 写入加密标志（无加密）
                    byte[] encryptionBytes = BitConverter.GetBytes(ENCRYPTION_NONE);
                    outputStream.Write(encryptionBytes, 0, 4);

                    // 直接写入原始数据
                    outputStream.Write(originalData, 0, originalData.Length);
                }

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
            sb.AppendLine($"版本: 0x{header.Version:X8} ({(header.IsV1Format() ? "V1-无加密" : "V2-支持加密")})");
            sb.AppendLine($"原始长度: {header.OriginalLength} 字节");
            sb.AppendLine($"加密标志: 0x{header.EncryptionFlags:X8} ({(header.IsEncrypted() ? "AES-256-CBC" : "无加密")})");

            if (header.IsEncrypted())
            {
                sb.AppendLine($"盐值长度: {header.Salt?.Length ?? 0} 字节");
                sb.AppendLine($"IV长度: {header.IV?.Length ?? 0} 字节");
            }

            sb.AppendLine($"魔数有效: {header.IsValidMagic()}");
            sb.AppendLine($"版本支持: {header.IsSupportedVersion()}");
            sb.AppendLine($"使用加密: {header.IsEncrypted()}");

            return sb.ToString();
        }
    }
}
