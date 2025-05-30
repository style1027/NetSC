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

            // 使用热更新功能加载程序集
            Assembly assembly = LoadAssembly("Survivalcraft");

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

        /// <summary>
        /// 尝试从Assets/HotUpdate目录加载程序集
        /// </summary>
        /// <returns>加载的程序集，如果失败返回null</returns>
        private Assembly LoadAssembly(string assemblyName)
        {
            try
            {
                using (var stream = Assets.Open("HotUpdate/" + assemblyName + ".dll"))
                {
                    using (var memoryStream = new MemoryStream())
                    {
                        stream.CopyTo(memoryStream);
                        byte[] dllBytes = memoryStream.ToArray();

                        // 尝试加载PDB文件以支持调试
                        byte[] pdbBytes = null;
                        try
                        {
                            using (var pdbStream = Assets.Open("HotUpdate/" + assemblyName + ".pdb"))
                            {
                                using (var pdbMemoryStream = new MemoryStream())
                                {
                                    pdbStream.CopyTo(pdbMemoryStream);
                                    pdbBytes = pdbMemoryStream.ToArray();
                                }
                            }
                        }
                        catch
                        {
                            // PDB文件不存在或加载失败，继续执行
                            Android.Util.Log.Warn("SC.Android", "HotUpdate目录中未找到Survivalcraft.pdb文件");
                        }

                        // 加载程序集
                        Assembly assembly = pdbBytes != null
                            ? Assembly.Load(dllBytes, pdbBytes)
                            : Assembly.Load(dllBytes);

                        Android.Util.Log.Info("SC.Android", "成功从HotUpdate目录加载Survivalcraft.dll");
                        return assembly;
                    }
                }
            }
            catch (Exception ex)
            {
                Android.Util.Log.Warn("SC.Android", $"从HotUpdate目录加载程序集失败: {ex.Message}");
                return null;
            }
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
                        Android.Util.Log.Info("SC.Android", $"AndroidID设置成功: {androidId}");
                    }
                    else
                    {
                        Android.Util.Log.Warn("SC.Android", "未找到AndroidID字段");
                    }
                }
                else
                {
                    Android.Util.Log.Warn("SC.Android", "未找到GetMachineID类型");
                }
            }
            catch (Exception ex)
            {
                Android.Util.Log.Error("SC.Android", $"设置AndroidID时发生错误: {ex.Message}");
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
                        Android.Util.Log.Info("SC.Android", "重启App事件注册成功");
                    }
                    else
                    {
                        Android.Util.Log.Warn("SC.Android", "未找到OnRestartAppRequested事件");
                    }
                }
                else
                {
                    Android.Util.Log.Warn("SC.Android", "未找到GameRestarter类型");
                }
            }
            catch (Exception ex)
            {
                Android.Util.Log.Error("SC.Android", $"注册重启App事件时发生错误: {ex.Message}");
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
                // 通过反射调用DialogsManager.Confirm，避免直接引用Game层
                ShowConfirmDialogViaReflection("扫描安装应用失败", () =>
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
                    // 通过反射调用RamDataChangeException事件，避免直接引用Program类
                    InvokeRamDataChangeExceptionViaReflection("gameguardian", "使用GG修改器搜索");
                }
            }
            catch
            {
                // 通过反射调用DialogsManager.Confirm，避免直接引用Game层
                ShowConfirmDialogViaReflection("手机不支持内存检测，请更换设备", () =>
                {
                    System.Environment.Exit(0);
                });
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
                                Android.Util.Log.Info("SC.Android", $"RamDataChangeException事件调用成功: {name}, {property}");
                            }
                            else
                            {
                                Android.Util.Log.Warn("SC.Android", "RamDataChangeException事件为空");
                            }
                            break;
                        }
                        else
                        {
                            Android.Util.Log.Warn("SC.Android", "未找到RamDataChangeException字段");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Android.Util.Log.Error("SC.Android", $"调用RamDataChangeException事件时发生错误: {ex.Message}");
            }
        }

        private void ShowConfirmDialogViaReflection(string message, Action onConfirm)
        {
            try
            {
                // 获取当前加载的程序集中的DialogsManager类型
                var assemblies = AppDomain.CurrentDomain.GetAssemblies();
                foreach (var assembly in assemblies)
                {
                    Type dialogsManagerType = assembly.GetType("Game.DialogsManager");
                    if (dialogsManagerType != null)
                    {
                        // 获取Confirm方法
                        MethodInfo confirmMethod = dialogsManagerType.GetMethod("Confirm",
                            BindingFlags.Static | BindingFlags.Public,
                            null,
                            new[] { typeof(string), typeof(Action<>).MakeGenericType(assembly.GetType("Game.MessageDialogButton")) },
                            null);

                        if (confirmMethod != null)
                        {
                            // 创建回调委托
                            Type messageDialogButtonType = assembly.GetType("Game.MessageDialogButton");
                            if (messageDialogButtonType != null)
                            {
                                // 创建委托类型
                                Type actionType = typeof(Action<>).MakeGenericType(messageDialogButtonType);

                                // 创建委托实例
                                var callback = Delegate.CreateDelegate(actionType, this,
                                    typeof(MainActivity).GetMethod("OnDialogButtonClicked", BindingFlags.NonPublic | BindingFlags.Instance));

                                // 存储确认回调以便后续调用
                                m_pendingConfirmAction = onConfirm;

                                // 调用Confirm方法
                                confirmMethod.Invoke(null, new object[] { message, callback });
                                Android.Util.Log.Info("SC.Android", $"DialogsManager.Confirm调用成功: {message}");
                            }
                            else
                            {
                                Android.Util.Log.Warn("SC.Android", "未找到MessageDialogButton类型");
                            }
                            break;
                        }
                        else
                        {
                            Android.Util.Log.Warn("SC.Android", "未找到Confirm方法");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Android.Util.Log.Error("SC.Android", $"调用DialogsManager.Confirm时发生错误: {ex.Message}");
                // 如果反射调用失败，直接执行确认操作
                onConfirm?.Invoke();
            }
        }

        // 存储待执行的确认操作
        private Action m_pendingConfirmAction;

        private void OnDialogButtonClicked(object button)
        {
            try
            {
                // 通过反射检查按钮类型
                if (button != null)
                {
                    string buttonName = button.ToString();
                    // 如果是确认按钮（Button1通常表示"是"或"确定"）
                    if (buttonName.Contains("Button1"))
                    {
                        m_pendingConfirmAction?.Invoke();
                    }
                }
                m_pendingConfirmAction = null;
            }
            catch (Exception ex)
            {
                Android.Util.Log.Error("SC.Android", $"处理对话框按钮点击时发生错误: {ex.Message}");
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
