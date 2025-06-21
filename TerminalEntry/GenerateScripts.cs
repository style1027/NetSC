using System;
using System.IO;
using System.Text;

namespace TerminalEntry
{
    class ScriptGenerator
    {
        static string NormalizeLineEndings(string text) =>
            text.Replace("\r\n", "\n").Replace("\r", "\n");

        public static void GenerateScripts()
        {
            string scriptFilePath1 = "下载Linux运行环境install_mono.sh";
            string scriptFilePath2 = "Linux启动TerminalEntry.sh";

            string scriptContent1 = @"
#!/bin/bash

# 获取系统类型
if [ -f /etc/os-release ]; then
    . /etc/os-release
    OS=$ID
else
    echo ""无法识别的 Linux 系统。请手动安装 Mono。""
    exit 1
fi

read -n 1 -s -r -p ""请确保您正在使用联网的 Linux 系统。按任意键继续…""
echo

install_mono_debian_ubuntu() {
    sudo apt update
    sudo apt install -y ca-certificates gnupg
    sudo gpg --homedir /tmp --no-default-keyring --keyring /usr/share/keyrings/mono-official-archive-keyring.gpg \
        --keyserver hkp://keyserver.ubuntu.com:80 \
        --recv-keys 3FA7E0328081BFF6A14DA29AA6A19B38D3D831EF

    echo ""deb [signed-by=/usr/share/keyrings/mono-official-archive-keyring.gpg] https://download.mono-project.com/repo/ubuntu stable-focal main"" | \
        sudo tee /etc/apt/sources.list.d/mono-official-stable.list

    sudo apt update
    sudo apt install -y mono-complete
}

install_mono_fedora() {
    sudo dnf install -y mono-complete || sudo yum install -y mono-complete
}

install_mono_arch() {
    sudo pacman -Sy --noconfirm mono
}

case ""$OS"" in
    ubuntu|debian)
        install_mono_debian_ubuntu
        ;;
    fedora|centos|rhel)
        install_mono_fedora
        ;;
    arch)
        install_mono_arch
        ;;
    *)
        echo ""不支持的系统（$OS）。请手动安装 Mono。""
        exit 1
        ;;
esac

read -n 1 -s -r -p ""安装完成。按任意键继续…""
echo

";

            string scriptContent2 = @"
#!/bin/bash

# 获取当前脚本所在目录
DIR=$(realpath ""$(dirname ""$0"")"")
echo ""$(basename ""$0"") 在目录: $DIR""

read -n 1 -s -r -p ""请确保 Mono 已安装。按任意键继续…""
echo

# 检查 mono 是否已安装
if ! command -v mono &> /dev/null; then
    echo ""未检测到 mono，请先运行安装脚本或手动安装。""
    exit 1
fi

# 启动程序
mono ""$DIR/LinuxTerminalEntry.exe""

";


            string scriptFilePath3 = "写入AutorunWorldDirectory.sh";

            string scriptContent3 = @"
#!/bin/bash

# 获取脚本所在目录
DIR=$(realpath ""$(dirname ""$0"")"")

# 写入内容
echo ""app:/Worlds/World"" > ""$DIR/AutorunWorldDirectory.txt""
echo ""已写入 AutorunWorldDirectory.txt 到 $DIR""
";
            try
            {
                File.WriteAllText(scriptFilePath1, NormalizeLineEndings(scriptContent1), new UTF8Encoding(false));
                Console.WriteLine($"第一个脚本文件已生成: {scriptFilePath1}");
                Console.WriteLine($"请在 Linux 上运行: chmod +x \"{scriptFilePath1}\"");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"生成第一个脚本文件时出错: {ex.Message}");
            }

            try
            {
                File.WriteAllText(scriptFilePath2, NormalizeLineEndings(scriptContent2), new UTF8Encoding(false));
                Console.WriteLine($"第二个脚本文件已生成: {scriptFilePath2}");
                Console.WriteLine($"请在 Linux 上运行: chmod +x \"{scriptFilePath2}\"");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"生成第二个脚本文件时出错: {ex.Message}");
            }

            try
            {
                File.WriteAllText(scriptFilePath3, NormalizeLineEndings(scriptContent3), new UTF8Encoding(false));
                Console.WriteLine($"第三个脚本文件已生成: {scriptFilePath3}");
                Console.WriteLine($"请在 Linux 上运行: chmod +x \"{scriptFilePath3}\"");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"生成第三个脚本文件时出错: {ex.Message}");
            }


        }
    }
}
