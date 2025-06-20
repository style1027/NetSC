using System;
using System.IO;

namespace TerminalEntry
{
    class ScriptGenerator
    {
        public static void GenerateScripts()
        {
            // 第一个脚本文件路径
            string scriptFilePath1 = "下载Linux运行环境install_mono.sh";
            // 第二个脚本文件路径
            string scriptFilePath2 = "Linux启动TerminalEntry.sh";

            // 第一个脚本内容
            string scriptContent1 = @"
# 等待已安装的依赖项
read -n 1 -s -r -p ""请确保正在使用最新版本的 Ubuntu。按任意键继续…""
echo
# 安装 Mono
sudo apt install -y ca-certificates gnupg
sudo gpg --homedir /tmp --no-default-keyring --keyring /usr/share/keyrings/mono-official-archive-keyring.gpg --keyserver hkp://keyserver.ubuntu.com:80 --recv-keys 3FA7E0328081BFF6A14DA29AA6A19B38D3D831EF
echo ""deb [signed-by=/usr/share/keyrings/mono-official-archive-keyring.gpg] https://download.mono-project.com/repo/ubuntu stable-focal main"" | sudo tee /etc/apt/sources.list.d/mono-official-stable.list
sudo apt update
sudo apt install -y mono-complete
# 等待已安装的依赖项
read -n 1 -s -r -p ""安装完成。按任意键继续…""
echo
";

            // 第二个脚本内容
            string scriptContent2 = @"
# 获取脚本所在目录
DIR=$(realpath ""$(dirname ""$0"")"")
echo ""$(basename ""$0"")"" in $DIR
# 等待已安装的依赖项
read -n 1 -s -r -p ""请确保 Mono 已安装。按任意键继续…""
echo
# 启动程序
mono ""$DIR/LinuxTerminalEntry.exe""
";

            // 将第一个脚本内容写入文件
            try
            {
                File.WriteAllText(scriptFilePath1, scriptContent1);
                Console.WriteLine($"第一个脚本文件已生成: {scriptFilePath1}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"生成第一个脚本文件时出错: {ex.Message}");
            }

            // 将第二个脚本内容写入文件
            try
            {
                File.WriteAllText(scriptFilePath2, scriptContent2);
                Console.WriteLine($"第二个脚本文件已生成: {scriptFilePath2}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"生成第二个脚本文件时出错: {ex.Message}");
            }
        }
    }
}
