using System.Runtime.InteropServices;

namespace Beimingyu;

internal static class UsbHid
{
    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid guid);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Get_Device_Interface_List_SizeW(out int size, ref Guid guid, string? device, int flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Get_Device_Interface_ListW(ref Guid guid, string? device, [Out] char[] buffer, int size, int flags);
    public static string? Find()
    {
        HidD_GetHidGuid(out var guid);
        if (CM_Get_Device_Interface_List_SizeW(out int size, ref guid, null, 0) != 0) return null;
        var buffer = new char[size];
        if (CM_Get_Device_Interface_ListW(ref guid, null, buffer, size, 0) != 0) return null;
        return new string(buffer).Split('\0').FirstOrDefault(path =>
            path.Contains(@"hid#vid_0c21&pid_0124&mi_04#", StringComparison.OrdinalIgnoreCase));
    }

}
