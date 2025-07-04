using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace SC.Android.DllProtection
{
    /// <summary>
    /// AES加密解密工具类
    /// 使用AES-256-CBC模式进行数据加密
    /// </summary>
    public static class AesEncryption
    {
        // AES密钥长度（256位 = 32字节）
        private const int KEY_SIZE = 32;
        
        // AES块大小（128位 = 16字节）
        private const int BLOCK_SIZE = 16;
        
        // IV长度（与块大小相同）
        private const int IV_SIZE = 16;

        /// <summary>
        /// 生成AES密钥
        /// </summary>
        /// <param name="password">密码字符串</param>
        /// <param name="salt">盐值</param>
        /// <returns>32字节的AES密钥</returns>
        public static byte[] GenerateKey(string password, byte[] salt)
        {
            if (string.IsNullOrEmpty(password))
                throw new ArgumentException("密码不能为空", nameof(password));
            
            if (salt == null || salt.Length == 0)
                throw new ArgumentException("盐值不能为空", nameof(salt));

            // 使用PBKDF2生成密钥
            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 10000))
            {
                return pbkdf2.GetBytes(KEY_SIZE);
            }
        }

        /// <summary>
        /// 生成随机盐值
        /// </summary>
        /// <param name="length">盐值长度</param>
        /// <returns>随机盐值</returns>
        public static byte[] GenerateSalt(int length = 16)
        {
            byte[] salt = new byte[length];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
            }
            return salt;
        }

        /// <summary>
        /// 生成随机IV
        /// </summary>
        /// <returns>16字节的随机IV</returns>
        public static byte[] GenerateIV()
        {
            byte[] iv = new byte[IV_SIZE];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(iv);
            }
            return iv;
        }

        /// <summary>
        /// AES加密数据
        /// </summary>
        /// <param name="data">要加密的数据</param>
        /// <param name="key">32字节的AES密钥</param>
        /// <param name="iv">16字节的初始化向量</param>
        /// <returns>加密后的数据</returns>
        public static byte[] Encrypt(byte[] data, byte[] key, byte[] iv)
        {
            if (data == null || data.Length == 0)
                throw new ArgumentException("数据不能为空", nameof(data));
            
            if (key == null || key.Length != KEY_SIZE)
                throw new ArgumentException($"密钥长度必须为{KEY_SIZE}字节", nameof(key));
            
            if (iv == null || iv.Length != IV_SIZE)
                throw new ArgumentException($"IV长度必须为{IV_SIZE}字节", nameof(iv));

            using (var aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.BlockSize = 128;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = key;
                aes.IV = iv;

                using (var encryptor = aes.CreateEncryptor())
                using (var msEncrypt = new MemoryStream())
                using (var csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
                {
                    csEncrypt.Write(data, 0, data.Length);
                    csEncrypt.FlushFinalBlock();
                    return msEncrypt.ToArray();
                }
            }
        }

        /// <summary>
        /// AES解密数据
        /// </summary>
        /// <param name="encryptedData">加密的数据</param>
        /// <param name="key">32字节的AES密钥</param>
        /// <param name="iv">16字节的初始化向量</param>
        /// <returns>解密后的数据</returns>
        public static byte[] Decrypt(byte[] encryptedData, byte[] key, byte[] iv)
        {
            if (encryptedData == null || encryptedData.Length == 0)
                throw new ArgumentException("加密数据不能为空", nameof(encryptedData));
            
            if (key == null || key.Length != KEY_SIZE)
                throw new ArgumentException($"密钥长度必须为{KEY_SIZE}字节", nameof(key));
            
            if (iv == null || iv.Length != IV_SIZE)
                throw new ArgumentException($"IV长度必须为{IV_SIZE}字节", nameof(iv));

            using (var aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.BlockSize = 128;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = key;
                aes.IV = iv;

                using (var decryptor = aes.CreateDecryptor())
                using (var msDecrypt = new MemoryStream(encryptedData))
                using (var csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read))
                using (var msResult = new MemoryStream())
                {
                    csDecrypt.CopyTo(msResult);
                    return msResult.ToArray();
                }
            }
        }

        /// <summary>
        /// 加密字符串
        /// </summary>
        /// <param name="plainText">明文字符串</param>
        /// <param name="password">密码</param>
        /// <param name="salt">盐值</param>
        /// <returns>加密结果（包含IV和加密数据）</returns>
        public static EncryptionResult EncryptString(string plainText, string password, byte[] salt = null)
        {
            if (string.IsNullOrEmpty(plainText))
                throw new ArgumentException("明文不能为空", nameof(plainText));

            // 生成盐值（如果未提供）
            if (salt == null)
                salt = GenerateSalt();

            // 生成密钥和IV
            byte[] key = GenerateKey(password, salt);
            byte[] iv = GenerateIV();

            // 加密数据
            byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
            byte[] encryptedData = Encrypt(plainBytes, key, iv);

            return new EncryptionResult
            {
                Salt = salt,
                IV = iv,
                EncryptedData = encryptedData
            };
        }

        /// <summary>
        /// 解密字符串
        /// </summary>
        /// <param name="encryptionResult">加密结果</param>
        /// <param name="password">密码</param>
        /// <returns>解密后的明文字符串</returns>
        public static string DecryptString(EncryptionResult encryptionResult, string password)
        {
            if (encryptionResult == null)
                throw new ArgumentNullException(nameof(encryptionResult));

            // 生成密钥
            byte[] key = GenerateKey(password, encryptionResult.Salt);

            // 解密数据
            byte[] decryptedBytes = Decrypt(encryptionResult.EncryptedData, key, encryptionResult.IV);

            return Encoding.UTF8.GetString(decryptedBytes);
        }

        /// <summary>
        /// 加密结果类
        /// </summary>
        public class EncryptionResult
        {
            public byte[] Salt { get; set; }
            public byte[] IV { get; set; }
            public byte[] EncryptedData { get; set; }

            /// <summary>
            /// 将加密结果序列化为字节数组
            /// 格式：[盐值长度4字节][盐值][IV长度4字节][IV][加密数据长度4字节][加密数据]
            /// </summary>
            public byte[] ToBytes()
            {
                using (var ms = new MemoryStream())
                using (var writer = new BinaryWriter(ms))
                {
                    // 写入盐值
                    writer.Write(Salt.Length);
                    writer.Write(Salt);

                    // 写入IV
                    writer.Write(IV.Length);
                    writer.Write(IV);

                    // 写入加密数据
                    writer.Write(EncryptedData.Length);
                    writer.Write(EncryptedData);

                    return ms.ToArray();
                }
            }

            /// <summary>
            /// 从字节数组反序列化加密结果
            /// </summary>
            public static EncryptionResult FromBytes(byte[] data)
            {
                if (data == null || data.Length == 0)
                    throw new ArgumentException("数据不能为空", nameof(data));

                using (var ms = new MemoryStream(data))
                using (var reader = new BinaryReader(ms))
                {
                    var result = new EncryptionResult();

                    // 读取盐值
                    int saltLength = reader.ReadInt32();
                    result.Salt = reader.ReadBytes(saltLength);

                    // 读取IV
                    int ivLength = reader.ReadInt32();
                    result.IV = reader.ReadBytes(ivLength);

                    // 读取加密数据
                    int dataLength = reader.ReadInt32();
                    result.EncryptedData = reader.ReadBytes(dataLength);

                    return result;
                }
            }
        }

        /// <summary>
        /// 测试AES加密解密功能
        /// </summary>
        public static void TestEncryption()
        {
            Console.WriteLine("=== AES加密测试 ===");

            try
            {
                // 测试数据
                string originalText = "这是一个测试字符串，用于验证AES加密解密功能！";
                string password = "MySecretPassword123";

                Console.WriteLine($"原始文本: {originalText}");
                Console.WriteLine($"密码: {password}");

                // 加密
                var encryptionResult = EncryptString(originalText, password);
                Console.WriteLine($"盐值长度: {encryptionResult.Salt.Length} 字节");
                Console.WriteLine($"IV长度: {encryptionResult.IV.Length} 字节");
                Console.WriteLine($"加密数据长度: {encryptionResult.EncryptedData.Length} 字节");

                // 序列化
                byte[] serializedData = encryptionResult.ToBytes();
                Console.WriteLine($"序列化后总长度: {serializedData.Length} 字节");

                // 反序列化
                var deserializedResult = EncryptionResult.FromBytes(serializedData);

                // 解密
                string decryptedText = DecryptString(deserializedResult, password);
                Console.WriteLine($"解密文本: {decryptedText}");

                // 验证
                bool success = originalText == decryptedText;
                Console.WriteLine($"测试结果: {(success ? "✓ 成功" : "✗ 失败")}");

                if (success)
                {
                    Console.WriteLine("AES加密解密功能正常！");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"测试失败: {ex.Message}");
            }
        }
    }
}
