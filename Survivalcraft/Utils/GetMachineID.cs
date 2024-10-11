using Microsoft.Win32;

namespace Utils
{
    public static class GetMachineID
    {
        public static string AndroidID;

        public static string GetAndroidID()
        {
            return AndroidID;
        }

        public static string GetMachineGuid()
        {
            string location = @"SOFTWARE\Microsoft\Cryptography";
            string name = "MachineGuid";

            using (RegistryKey localMachineX64View = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            {
                using (RegistryKey rk = localMachineX64View.OpenSubKey(location))
                {
                    object machineGuid = rk.GetValue(name);
                    return machineGuid.ToString();
                }
            }
        }
    }
}