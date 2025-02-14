using Android.App;
using Android.Content;
using System.Threading.Tasks;

namespace SC
{

    internal class AppInstallReceiver : BroadcastReceiver
    {
        public override void OnReceive(Context context, Intent intent)
        {
            if (intent.Action == Intent.ActionPackageRemoved || intent.Action == Intent.ActionPackageChanged || intent.Action == Intent.ActionPackageAdded)
            {
                Task.Run(() => {
                    ((MainActivity)context).GetInstalledApkList();
                });
            }
        }
    }
}