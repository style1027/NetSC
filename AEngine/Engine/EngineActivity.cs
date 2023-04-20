using Android;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Runtime;
using Android.Views;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;

namespace Engine
{
	[Activity(LaunchMode = LaunchMode.SingleTask, Icon = "@mipmap/icon", Theme = "@style/MainTheme", MainLauncher = true, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize)]
	[IntentFilter(new string[] { "android.intent.action.VIEW" }, DataScheme = "com.candy.survivalcraft", Categories = new string[] { "android.intent.category.DEFAULT", "android.intent.category.BROWSABLE" })]

	public class EngineActivity : Activity
	{
		internal static EngineActivity m_activity;

		public event Action Paused;

		public event Action Resumed;

		public event Action Destroyed;

		public event Action<Intent> NewIntent;

		public static string BasePath = "";
		public static string ConfigPath = "";
		public EngineActivity()
		{
			m_activity = this;
		}
	
		protected override void OnCreate(Bundle savedInstanceState)
		{
			base.OnCreate(savedInstanceState);
			RequestWindowFeature(WindowFeatures.NoTitle);
			Window.AddFlags(WindowManagerFlags.Fullscreen);
			VolumeControlStream = Android.Media.Stream.Music;
			RequestedOrientation = ScreenOrientation.SensorLandscape;
			if (CheckSelfPermission(Manifest.Permission.WriteExternalStorage) != Permission.Granted)
			{
				RequestPermissions(new string[] {
                    Manifest.Permission.ReadExternalStorage,
                    Manifest.Permission.WriteExternalStorage 
				}, 1);
			}
			else Start();
		}
        public override void OnRequestPermissionsResult(int requestCode, string[] permissions, [GeneratedEnum] Permission[] grantResults)
        {
            base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
			bool flag = true;
			foreach (var result in grantResults)
			{
				if (result != Permission.Granted)
				{
					flag = false;
					AlertDialog.Builder builder = new AlertDialog.Builder(this);
					builder.SetTitle("提示");
					builder.SetMessage("请给予储存读写权限");
					builder.SetNegativeButton("是",new EventHandler<DialogClickEventArgs>((obj,arg)=> {
						RequestPermissions(new string[] { Manifest.Permission.WriteExternalStorage }, 0);
					}));
					builder.SetPositiveButton("否",new EventHandler<DialogClickEventArgs>((obj,arg)=> {
						System.Environment.Exit(0);
					}));
					builder.Show();
					break;
				}
			}
			if (flag) Start();
		}
		private void Start()
		{
			RequestWindowFeature(WindowFeatures.NoTitle);
			Window.AddFlags(WindowManagerFlags.Fullscreen);
			VolumeControlStream = Android.Media.Stream.Music;
			RequestedOrientation = ScreenOrientation.UserLandscape;
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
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
			foreach (Assembly assembly in assemblies)
			{
				if (assembly.GetName().Name == "mscorlib" || assembly.GetName().Name == "Mono.Android")
				{
					continue;
				}
				Type[] types = assembly.GetTypes();
				for (int j = 0; j < types.Length; j++)
				{
					MethodInfo method = types[j].GetMethod("Main", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
					if (!(method != null))
					{
						continue;
					}
					List<object> list = new List<object>();
					ParameterInfo[] parameters = method.GetParameters();
					if (parameters.Length == 1)
					{
						if (parameters[0].ParameterType != typeof(string[]))
						{
							continue;
						}
						list.Add(new string[0]);
					}
					else if (parameters.Length > 1)
					{
						continue;
					}
					method.Invoke(null, list.ToArray());
					return;
				}
			}
			throw new Exception("Cannot find static Main method.");
		}

        public void OpenLink(string link)
        {

            Intent intent = new Intent();

            intent.SetAction("android.intent.action.VIEW");

            Android.Net.Uri content_url = Android.Net.Uri.Parse(link);

            intent.SetData(content_url);

            intent.SetClassName("com.android.browser", "com.android.browser.BrowserActivity");

            StartActivity(intent);
        }

        protected override void OnPause()
		{
			base.OnPause();
			Paused?.Invoke();
		}
		protected override void OnResume()
		{
			base.OnResume();
			Resumed?.Invoke();
		}
        protected override void OnNewIntent(Intent intent)
        {
			base.OnNewIntent(intent);
			NewIntent?.Invoke(intent);
        }
        protected override void OnDestroy()
		{
			try
			{
				base.OnDestroy();
				Destroyed?.Invoke();
			}
			finally
			{
				Thread.Sleep(250);
				System.Environment.Exit(0);
			}
		}
	}
}
