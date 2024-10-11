using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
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
using Game.NetWork;
using Process = System.Diagnostics.Process;
using Android.Provider;
using Environment = Android.OS.Environment;
using Permission = Android.Content.PM.Permission;
using Android.Support.V4.App;

namespace SC
{
    [Activity(Label = "生存战争2.3联机版", MainLauncher = true, Exported = true, Icon = "@mipmap/icon", Theme = "@style/MainTheme", ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize)]
    [IntentFilter(new string[] { "android.intent.action.VIEW" }, DataScheme = "com.candy.survivalcraft", Categories = new string[] { "android.intent.category.DEFAULT", "android.intent.category.BROWSABLE" })]

    public class MainActivity : EngineActivity
    {
        // 初始化内存地址
        [DllImport("check", EntryPoint = "initMemPtr")]
        private static extern IntPtr initMemPtr();

        // 检查内存地址是否被分配物理内存
        [DllImport("check", EntryPoint = "checkMemPtr")]
        private static extern IntPtr checkMemPtr();

        private static string JNI_TRUE = "1";
        private static string JNI_FALSE = "0";

        protected override void OnCreate(Bundle savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            // 注册重启App事件
            GameRestarter.OnRestartAppRequested += RestartApp;
            CheckPermission();
        }

        protected override void OnPause()
        {
            base.OnPause();
        }

        protected override void OnResume()
        {
            base.OnResume();
            Task.Run(() =>
            {
                GetInstalledApkList();
            });
        }

        public void RestartApp()
        {
            var intent = new Intent(this, typeof(RestartActivity));
            StartActivity(intent);
            System.Environment.Exit(0);
        }

        public override void OnRequestPermissionsResult(int requestCode, string[] permissions, [GeneratedEnum] Permission[] grantResults)
        {
            bool flag = true;
            foreach (var g in grantResults)
            {
                if (g != Permission.Granted) { flag = false; break; }
            }
            if (flag) Run();
        }

        private void CheckPermission()
        {
            if (((int)Build.VERSION.SdkInt) >= (int)BuildVersionCodes.R)
            {
                if (!Environment.IsExternalStorageManager)
                {
                    StartActivity(new Intent(Settings.ActionManageAllFilesAccessPermission));
                    while (!Environment.IsExternalStorageManager){ } Run();
                }
                else
                {
                    Run();
                }
            }
            else if ((int)Build.VERSION.SdkInt >= (int)BuildVersionCodes.M)
            {
                var readPermissionStatus = CheckSelfPermission(Manifest.Permission.ReadExternalStorage);
                var writePermissionStatus = CheckSelfPermission(Manifest.Permission.WriteExternalStorage);
                if (readPermissionStatus == Permission.Granted && writePermissionStatus == Permission.Granted)
                {
                    Run();
                }
                else
                {
                    RequestPermissions(new string[] { Manifest.Permission.ReadExternalStorage, Manifest.Permission.WriteExternalStorage }, 1);
                }
            }
        }

        public void Run()
        {
            initMemPtr();
            IntentFilter intentFilter = new IntentFilter();
            intentFilter.AddAction(Intent.ActionPackageAdded);
            RegisterReceiver(new AppInstallReceiver(), intentFilter);
            string[] flist = Assets.List("");
            BasePath = new StreamReader(Assets.Open("apppath.txt")).ReadToEnd();
            ConfigPath = GetExternalFilesDir("").AbsolutePath;
            foreach (string dll in flist)
            {
                if (dll.EndsWith(".dll"))
                {
                    MemoryStream memoryStream = new MemoryStream();
                    Assets.Open(dll).CopyTo(memoryStream);
                    AppDomain.CurrentDomain.Load(memoryStream.ToArray());
                }
            }
            Utils.GetMachineID.AndroidID = Android.Provider.Settings.Secure.GetString(
                ContentResolver,
                Android.Provider.Settings.Secure.AndroidId
            );
            Program.Main();
            Engine.Window.Frame += CheckFunc;
        }

        public void GetInstalledApkList()
        {
            try
            {
                var list = PackageManager.GetInstalledApplications(PackageInfoFlags.Activities);
                var filter = new List<string>();
                string filep = "config:/record_8a9p.dat";
                if (Storage.FileExists(filep))
                {
                    var sx = Storage.ReadAllText(filep);
                    sx = Encoding.UTF8.GetString(Convert.FromBase64String(sx));
                    filter.AddRange(sx.Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries));
                }
                StringBuilder stringBuilder = new StringBuilder();
                foreach (var fn in filter) stringBuilder.AppendLine(fn);
                foreach (var app in list)
                {
                    //apk路径
                    var n = app.PublicSourceDir;
                    Storage.GetDirectoryName(n);
                    if (n.StartsWith("/data") && !filter.Contains(n))
                    {
                        if (File.Exists(n))
                        {
                            FileInfo fileInfo = new FileInfo(n);
                            if (fileInfo.Length > 1024 * 1024 * 10 && fileInfo.Length < 1024 * 1024 * 40)//只检测大于10MB小于40MB的包
                            {
                                var s = File.ReadAllText(n);
                                if (s.Contains("gameguardian.net"))
                                {
                                    Program.RamDataChangeException?.Invoke("InstallCheck", "安装了GG修改器");
                                }
                            }
                        }
                        stringBuilder.AppendLine(n);
                    }
                    Thread.Sleep(1);
                }
                Storage.WriteAllText(filep, Convert.ToBase64String(Encoding.UTF8.GetBytes(stringBuilder.ToString())));
            }
            catch
            {
                DialogsManager.Confirm("扫描安装应用失败", btn =>
                {
                    System.Environment.Exit(0);
                });
            }
        }

        protected void CheckFunc()
        {
            try
            {
                var pxa = checkMemPtr();
                string resultx = Marshal.PtrToStringAnsi(pxa);
                if (resultx == JNI_TRUE)
                {
                    Engine.Window.Frame -= CheckFunc;
                    Program.RamDataChangeException.Invoke("gameguardian", "使用GG修改器搜索");
                }
            }
            catch
            {
                DialogsManager.Confirm("手机不支持内存检测，请更换设备", btn =>
                {
                    System.Environment.Exit(0);
                });
            }
        }

        private void RunShell(string cmd, Action<string> hanlde)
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
            catch
            {
            }
        }

        //弃用
        private void CheckPermission2()
        {
            /*
            RunShell("ps", s => {
                //禁止在voms中运行
                if (s.Contains("com.vmos.pro")) System.Environment.Exit(0);
            });
            */
            try
            {
                var builder = new Android.App.AlertDialog.Builder(this);
                var t = new TextView(this);
                builder.SetTitle("权限申请");
                builder.SetView(t);
                if (!Environment.IsExternalStorageManager)
                {
                    StartActivity(new Intent(Settings.ActionManageAllFilesAccessPermission));
                }
                if (CheckSelfPermission(Manifest.Permission.WriteExternalStorage) != Permission.Granted)
                {
                    t.Text = "请授权游戏存储读写权限";
                    builder.SetPositiveButton("确定", (a, b) =>
                    {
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
    }
}