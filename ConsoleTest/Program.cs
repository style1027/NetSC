using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml.Linq;
using Engine;
using Engine.Graphics;
namespace ConsoleTest
{
    class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            //Console.WriteLine("本程序可以将程序目录下的Content.zip打包为Content.scpack");
            //Console.WriteLine("按任意键继续");
            //Console.ReadKey();
            string path = Directory.GetCurrentDirectory();
            path = Path.Combine(path, "Content.zip");
            if (File.Exists(path))
            {
                StrengtheningFile(path);
            }
            else
            {
                Console.WriteLine("Content.zip文件不存在：" + path);
            }
            //Console.WriteLine("按任意键退出");
            //Console.ReadKey();
        }

        private static void StrengtheningFile(string path)
        {
            if (!File.Exists(path))
            {
                Console.WriteLine(path + "文件找不到");
                //Console.ReadKey();
                return;
            }
            Console.WriteLine("正在混淆文件：" + path);
            string HeadingCode = "修改联机请获得联机开发组授权，否则小心出名！";
            string HeadingCode2 = "再乱改就跑路，谁也别想玩！";
            Stream stream = File.Open(path, FileMode.Open);
            byte[] buff = new byte[stream.Length];
            stream.Read(buff, 0, buff.Length);
            byte[] hc = Encoding.UTF8.GetBytes(HeadingCode);
            bool decipher = true;
            for (int i = 0; i < hc.Length; i++)
            {
                if (hc[i] != buff[i])
                {
                    decipher = false;
                    break;
                }
            }
            byte[] hc2 = Encoding.UTF8.GetBytes(HeadingCode2);
            bool decipher2 = true;
            for (int i = 0; i < hc2.Length; i++)
            {
                if (hc2[i] != buff[i])
                {
                    decipher2 = false;
                    break;
                }
            }
            if (decipher || decipher2)
            {
                Console.WriteLine(path + "文件已经混淆过了");
                //Console.ReadKey();
                return;
            }
            byte[] buff2 = new byte[buff.Length + hc2.Length];
            int k = 0;
            int l = hc2.Length;
            for (int i = 0; i < hc2.Length; i++)
            {
                buff2[i] = hc2[i];
            }
            for (int i = 0; i < buff.Length; i++)
            {
                if (i % 2 == 0)
                {
                    buff2[k + l] = buff[i];
                    k++;
                }
            }
            k = 0;
            l = hc2.Length + ((buff.Length + 1) / 2);
            for (int i = 0; i < buff.Length; i++)
            {
                if (i % 2 != 0)
                {
                    buff2[k + l] = buff[i];
                    k++;
                }
            }
            string newPath = path.Substring(0, path.LastIndexOf('.')) + ".scpak";
            FileStream fileStream = new FileStream(newPath, FileMode.Create, FileAccess.ReadWrite, FileShare.ReadWrite);
            fileStream.Write(buff2, 0, buff2.Length);
            fileStream.Flush();
            stream.Dispose();
            fileStream.Dispose();
            Console.WriteLine("文件混淆成功：" + newPath);
            File.Delete(path);
            Console.WriteLine("文件删除成功：" + path);
            //Console.ReadKey();
        }
    }
}
