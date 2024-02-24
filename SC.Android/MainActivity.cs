using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Android;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Runtime;
using Android.Widget;
using Engine;
using Game;
using Java.Interop;
using Java.Lang;
using Mono;
using Process = System.Diagnostics.Process;

namespace SC
{
    [Activity(Label = "生存战争2.3联机版", LaunchMode = LaunchMode.SingleTask, Icon = "@mipmap/icon", Theme = "@style/MainTheme", MainLauncher = true, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize)]
    [IntentFilter(new string[] { "android.intent.action.VIEW" }, DataScheme = "com.candy.survivalcraft", Categories = new string[] { "android.intent.category.DEFAULT", "android.intent.category.BROWSABLE" })]

    public class MainActivity : EngineActivity
    {
        protected override void OnCreate(Bundle savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            CheckPermission2();

        }
        private void RunShell(string cmd,Action<string> hanlde)
        {
            try
            {
                Process p = new Process();
                p.StartInfo.FileName = "/system/bin/sh";
                p.StartInfo.Arguments = "-c  " + cmd;
                p.StartInfo.RedirectStandardOutput = true;
                p.StartInfo.UseShellExecute = false;
                p.Start();
                p.WaitForExit();
                var s = p.StandardOutput.ReadToEnd();
                hanlde?.Invoke(s);
            }
            catch { 
            
            }
        }

        public void GetInstalledApkList()
        {
#if !DEBUG
            var list = PackageManager.GetInstalledApplications(PackageInfoFlags.Activities);
            foreach (var app in list)
            {
                //apk路径
                var n = app.PublicSourceDir;
                if (n.StartsWith("/data"))
                {

                    if (File.Exists(n))
                    {
                        FileInfo fileInfo = new FileInfo(n);
                        if (fileInfo.Length < 1024 * 1024 * 40)
                        {
                            var s = File.ReadAllText(n);
                            if (s.Contains("http://gameguardian.net"))
                            {
                                System.Environment.Exit(0);
                            }
                        }
                    }
                }
            }
#endif
        }

        private void CheckPermission2()
        {
            /*
            RunShell("ps", s => {
                //禁止在voms中运行
                if (s.Contains("com.vmos.pro")) System.Environment.Exit(0);
            });
            */
            //检测GG修改器
            Task.Run(() => {
                GetInstalledApkList();
            });
            try
            {
                var builder = new Android.App.AlertDialog.Builder(this);
                var t = new TextView(this);
                builder.SetTitle("权限申请");
                builder.SetView(t);
                if (CheckSelfPermission(Manifest.Permission.WriteExternalStorage) != Permission.Granted)
                {
                    t.Text = "请授权游戏存储读写权限";
                    builder.SetPositiveButton("确定", (a, b) => {
                        RequestPermissions(new string[] { Manifest.Permission.WriteExternalStorage }, 0);
                    });
                    builder.Show();
                }
                else
                {
                    Run();
                }
            }
            catch
            {
                Run();
            }
        }
        public void Run()
        {
            string[] flist = Assets.List("");
            BasePath = new StreamReader(Assets.Open("apppath.txt")).ReadToEnd();
            ConfigPath = this.GetExternalFilesDir("").AbsolutePath;
            foreach (string dll in flist)
            {
                if (dll.EndsWith(".dll"))
                {
                    MemoryStream memoryStream = new MemoryStream();
                    Assets.Open(dll).CopyTo(memoryStream);
                    AppDomain.CurrentDomain.Load(memoryStream.ToArray());
                }
            }
            Program.Main();
        }
        public override void OnRequestPermissionsResult(int requestCode, string[] permissions, [GeneratedEnum] Permission[] grantResults)
        {
            CheckPermission2();
        }
    }
}