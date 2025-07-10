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
using Process = System.Diagnostics.Process;
using Android.Provider;
using Environment = Android.OS.Environment;
using Permission = Android.Content.PM.Permission;
using System.Reflection;
using SC.Android.DllProtection;
using SC.Android.HotUpdate;


namespace SC
{
    [Activity(Label = "生存战争2.4联机版", MainLauncher = true, Exported = true, Icon = "@mipmap/icon", Theme = "@style/MainTheme", ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize)]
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

        // 热更新加载器
        private HotUpdateLoader _hotUpdateLoader;

        protected override void OnCreate(Bundle savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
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
                    while (!Environment.IsExternalStorageManager) { }
                    Run();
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
            foreach (string dll in flist)
            {
                if (dll.EndsWith(".dll"))
                {
                    MemoryStream memoryStream = new MemoryStream();
                    Assets.Open(dll).CopyTo(memoryStream);
                    AppDomain.CurrentDomain.Load(memoryStream.ToArray());
                }
            }

            BasePath = new StreamReader(Assets.Open("apppath.txt")).ReadToEnd();
            ConfigPath = GetExternalFilesDir("").AbsolutePath;

            // 初始化热更新加载器
            _hotUpdateLoader = new HotUpdateLoader(this);

            // 确保外部热更新目录存在
            _hotUpdateLoader.EnsureExternalDirectoryExists();

            // 如果外部存储中没有DLL，则从Assets复制一份
            if (!_hotUpdateLoader.HasExternalUpdate("Survivalcraft"))
            {
                global::Android.Util.Log.Info("SC.Android", "外部存储中未找到DLL，正在从Assets复制...");
                if (_hotUpdateLoader.CopyDllToExternal("Survivalcraft"))
                {
                    global::Android.Util.Log.Info("SC.Android", "成功将DLL复制到外部存储");
                }
                else
                {
                    global::Android.Util.Log.Warn("SC.Android", "复制DLL到外部存储失败，将使用Assets中的DLL");
                }
            }

            // 使用热更新功能加载程序集
            Assembly assembly = _hotUpdateLoader.LoadAssembly("Survivalcraft");

            // 验证程序集加载结果
            if (assembly == null)
            {
                global::Android.Util.Log.Error("SC.Android", "严重错误：无法加载Survivalcraft程序集");
                return;
            }

            // 输出热更新状态信息
            LogHotUpdateStatus();

            // 通过反射设置AndroidID，避免直接引用ASurvivalcraft
            SetAndroidIDViaReflection(assembly);

            // 通过反射注册重启App事件，避免直接引用ASurvivalcraft
            RegisterRestartEventViaReflection(assembly);

            Type dllType = assembly.GetType("Game.Program");
            MethodInfo runMethod = dllType.GetMethod("Main",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                new[] { typeof(string[]) },
                null);
            runMethod.Invoke(null, new object[] { null });

            Engine.Window.Frame += CheckFunc;
        }



        private void SetAndroidIDViaReflection(Assembly assembly)
        {
            try
            {
                // 获取AndroidID
                string androidId = Settings.Secure.GetString(
                    ContentResolver,
                    Settings.Secure.AndroidId
                );

                // 通过反射获取GetMachineID类型
                Type getMachineIDType = assembly.GetType("Game.GetMachineID");
                if (getMachineIDType != null)
                {
                    // 获取AndroidID静态字段
                    FieldInfo androidIdField = getMachineIDType.GetField("AndroidID",
                        BindingFlags.Static | BindingFlags.Public);

                    if (androidIdField != null)
                    {
                        // 设置AndroidID值
                        androidIdField.SetValue(null, androidId);
                        global::Android.Util.Log.Info("SC.Android", $"AndroidID设置成功: {androidId}");
                    }
                    else
                    {
                        global::Android.Util.Log.Warn("SC.Android", "未找到AndroidID字段");
                    }
                }
                else
                {
                    global::Android.Util.Log.Warn("SC.Android", "未找到GetMachineID类型");
                }
            }
            catch (Exception ex)
            {
                global::Android.Util.Log.Error("SC.Android", $"设置AndroidID时发生错误: {ex.Message}");
            }
        }

        private void RegisterRestartEventViaReflection(Assembly assembly)
        {
            try
            {
                // 通过反射获取GameRestarter类型
                Type gameRestarterType = assembly.GetType("Game.GameRestarter");
                if (gameRestarterType != null)
                {
                    // 获取OnRestartAppRequested事件
                    EventInfo restartEvent = gameRestarterType.GetEvent("OnRestartAppRequested",
                        BindingFlags.Static | BindingFlags.Public);

                    if (restartEvent != null)
                    {
                        // 创建委托并注册事件
                        Action restartDelegate = new Action(RestartApp);
                        restartEvent.AddEventHandler(null, restartDelegate);
                        global::Android.Util.Log.Info("SC.Android", "重启App事件注册成功");
                    }
                    else
                    {
                        global::Android.Util.Log.Warn("SC.Android", "未找到OnRestartAppRequested事件");
                    }
                }
                else
                {
                    global::Android.Util.Log.Warn("SC.Android", "未找到GameRestarter类型");
                }
            }
            catch (Exception ex)
            {
                global::Android.Util.Log.Error("SC.Android", $"注册重启App事件时发生错误: {ex.Message}");
            }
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
                                    // 通过反射调用RamDataChangeException事件，避免直接引用Program类
                                    InvokeRamDataChangeExceptionViaReflection("InstallCheck", "安装了GG修改器");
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
                InvokeRamDataChangeExceptionViaReflection("gameguardian", "应用扫描失败");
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
                    // 通过反射调用RamDataChangeException事件，避免直接引用Program类
                    InvokeRamDataChangeExceptionViaReflection("gameguardian", "使用GG修改器搜索");
                }
            }
            catch
            {
                InvokeRamDataChangeExceptionViaReflection("gameguardian", "手机不支持内存检测");
            }
        }

        private void InvokeRamDataChangeExceptionViaReflection(string name, string property)
        {
            try
            {
                // 获取当前加载的程序集中的Program类型
                var assemblies = AppDomain.CurrentDomain.GetAssemblies();
                foreach (var assembly in assemblies)
                {
                    Type programType = assembly.GetType("Game.Program");
                    if (programType != null)
                    {
                        // 获取RamDataChangeException事件
                        FieldInfo ramDataChangeExceptionField = programType.GetField("RamDataChangeException",
                            BindingFlags.Static | BindingFlags.Public);

                        if (ramDataChangeExceptionField != null)
                        {
                            // 获取事件委托
                            var ramDataChangeException = ramDataChangeExceptionField.GetValue(null) as Action<string, string>;
                            if (ramDataChangeException != null)
                            {
                                // 调用事件
                                ramDataChangeException.Invoke(name, property);
                                global::Android.Util.Log.Info("SC.Android", $"RamDataChangeException事件调用成功: {name}, {property}");
                            }
                            else
                            {
                                global::Android.Util.Log.Warn("SC.Android", "RamDataChangeException事件为空");
                            }
                            break;
                        }
                        else
                        {
                            global::Android.Util.Log.Warn("SC.Android", "未找到RamDataChangeException字段");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                global::Android.Util.Log.Error("SC.Android", $"调用RamDataChangeException事件时发生错误: {ex.Message}");
            }
        }

        // 存储待执行的确认操作
        private Action m_pendingConfirmAction;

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
                var builder = new global::Android.App.AlertDialog.Builder(this);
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

        /// <summary>
        /// 输出热更新状态信息
        /// </summary>
        private void LogHotUpdateStatus()
        {
            try
            {
                if (_hotUpdateLoader == null)
                {
                    global::Android.Util.Log.Warn("SC.Android", "热更新加载器未初始化");
                    return;
                }

                var externalPath = _hotUpdateLoader.GetExternalHotUpdatePath();
                var hasExternal = _hotUpdateLoader.HasExternalUpdate("Survivalcraft");
                var version = _hotUpdateLoader.GetExternalDllVersion("Survivalcraft");

                global::Android.Util.Log.Info("SC.Android", "=== 热更新状态信息 ===");
                global::Android.Util.Log.Info("SC.Android", $"外部热更新路径: {externalPath}");
                global::Android.Util.Log.Info("SC.Android", $"外部DLL存在: {hasExternal}");
                global::Android.Util.Log.Info("SC.Android", $"外部DLL版本: {version ?? "未知"}");
                global::Android.Util.Log.Info("SC.Android", "========================");
            }
            catch (Exception ex)
            {
                global::Android.Util.Log.Error("SC.Android", $"输出热更新状态失败: {ex.Message}");
            }
        }
    }
}
