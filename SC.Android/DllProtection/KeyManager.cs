using System;
using System.Security.Cryptography;
using System.Text;

namespace SC.Android.DllProtection
{
    /// <summary>
    /// 密钥管理器，负责生成和管理加密密钥
    /// </summary>
    public static class KeyManager
    {
        // 基础密钥种子（实际应用中应该从更安全的地方获取）
        private const string BASE_KEY_SEED = "SC2.2Network_DLL_Protection_2025";
        
        // 应用程序特定的盐值
        private static readonly byte[] APP_SALT = {
            0x53, 0x43, 0x32, 0x2E, 0x32, 0x4E, 0x65, 0x74,
            0x77, 0x6F, 0x72, 0x6B, 0x44, 0x4C, 0x4C, 0x50
        };

        /// <summary>
        /// 生成用于DLL保护的密钥
        /// </summary>
        /// <param name="additionalEntropy">额外的熵值（可选）</param>
        /// <returns>生成的密钥字符串</returns>
        public static string GenerateProtectionKey(string additionalEntropy = null)
        {
            try
            {
                // 组合基础种子和额外熵值
                string combinedSeed = BASE_KEY_SEED;
                if (!string.IsNullOrEmpty(additionalEntropy))
                {
                    combinedSeed += "_" + additionalEntropy;
                }

                // 使用SHA256生成确定性密钥
                using (var sha256 = SHA256.Create())
                {
                    byte[] seedBytes = Encoding.UTF8.GetBytes(combinedSeed);
                    byte[] combinedBytes = new byte[seedBytes.Length + APP_SALT.Length];
                    
                    Array.Copy(seedBytes, 0, combinedBytes, 0, seedBytes.Length);
                    Array.Copy(APP_SALT, 0, combinedBytes, seedBytes.Length, APP_SALT.Length);
                    
                    byte[] hashBytes = sha256.ComputeHash(combinedBytes);
                    return Convert.ToBase64String(hashBytes);
                }
            }
            catch
            {
                // 如果生成失败，返回默认密钥
                return GetDefaultKey();
            }
        }

        /// <summary>
        /// 获取默认密钥（用于向后兼容）
        /// </summary>
        /// <returns>默认密钥字符串</returns>
        public static string GetDefaultKey()
        {
            return "SC2.2Network_DLL_Protection_Key_2025";
        }

        /// <summary>
        /// 生成基于设备的密钥（Android特定）
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>设备特定的密钥</returns>
        public static string GenerateDeviceSpecificKey(string deviceId)
        {
            if (string.IsNullOrEmpty(deviceId))
            {
                return GetDefaultKey();
            }

            return GenerateProtectionKey(deviceId);
        }

        /// <summary>
        /// 验证密钥强度
        /// </summary>
        /// <param name="key">要验证的密钥</param>
        /// <returns>密钥强度评分（0-100）</returns>
        public static int ValidateKeyStrength(string key)
        {
            if (string.IsNullOrEmpty(key))
                return 0;

            int score = 0;

            // 长度检查
            if (key.Length >= 32) score += 30;
            else if (key.Length >= 16) score += 20;
            else if (key.Length >= 8) score += 10;

            // 字符多样性检查
            bool hasUpper = false, hasLower = false, hasDigit = false, hasSpecial = false;
            
            foreach (char c in key)
            {
                if (char.IsUpper(c)) hasUpper = true;
                else if (char.IsLower(c)) hasLower = true;
                else if (char.IsDigit(c)) hasDigit = true;
                else hasSpecial = true;
            }

            if (hasUpper) score += 15;
            if (hasLower) score += 15;
            if (hasDigit) score += 15;
            if (hasSpecial) score += 15;

            // 熵值检查（简化版）
            var uniqueChars = new System.Collections.Generic.Dictionary<char, bool>();
            foreach (char c in key)
            {
                uniqueChars[c] = true;
            }
            if (uniqueChars.Count >= key.Length * 0.8) score += 10;

            return Math.Min(score, 100);
        }

        /// <summary>
        /// 生成随机密钥
        /// </summary>
        /// <param name="length">密钥长度</param>
        /// <returns>随机生成的密钥</returns>
        public static string GenerateRandomKey(int length = 32)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789!@#$%^&*";
            var random = new Random();
            var result = new StringBuilder(length);

            for (int i = 0; i < length; i++)
            {
                result.Append(chars[random.Next(chars.Length)]);
            }

            return result.ToString();
        }
    }
}
