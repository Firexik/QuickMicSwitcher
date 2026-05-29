using System;
using System.Runtime.InteropServices;

namespace QuickMicSwitcher;

internal enum ERole
{
    eConsole = 0,
    eMultimedia = 1,
    eCommunications = 2
}

// IPolicyConfig (Windows 7+). Undocumented, but widely used.
[ComImport]
[Guid("f8679f50-850a-41cf-9c72-430f290290c8")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IPolicyConfig
{
    int GetMixFormat([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, out IntPtr ppFormat);
    int GetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, int bDefault, out IntPtr ppFormat);
    int ResetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName);
    int SetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr pEndpointFormat, IntPtr pMixFormat);
    int GetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, int bDefault, out long pmftDefaultPeriod, out long pmftMinimumPeriod);
    int SetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, ref long pmftPeriod);
    int GetShareMode([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, out IntPtr pMode);
    int SetShareMode([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr mode);
    int GetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, ref PropertyKey key, out PropVariant pv);
    int SetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, ref PropertyKey key, ref PropVariant pv);

    int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string wszDeviceId, ERole eRole);
    int SetEndpointVisibility([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, int bVisible);
}

[ComImport]
[Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]
internal class CPolicyConfigClient
{
}

// Minimal structs to satisfy signatures (we don't use them)
[StructLayout(LayoutKind.Sequential)]
internal struct PropertyKey
{
    public Guid fmtid;
    public int pid;
}

[StructLayout(LayoutKind.Sequential)]
internal struct PropVariant
{
    public ushort vt;
    public ushort wReserved1;
    public ushort wReserved2;
    public ushort wReserved3;
    public IntPtr p;
    public int p2;
}

internal static class PolicyConfig
{
    public static void SetDefaultEndpointAllRoles(string deviceId)
    {
        AppLogger.Debug(nameof(PolicyConfig), $"Attempting role-wide endpoint switch to: {deviceId}");
        var policy = (IPolicyConfig)new CPolicyConfigClient();

        Exception? lastError = null;
        var successfulRoles = 0;

        // Set for all roles so apps using Communications/Multimedia both follow.
        foreach (ERole role in Enum.GetValues(typeof(ERole)))
        {
            int hr = policy.SetDefaultEndpoint(deviceId, role);
            if (hr >= 0)
            {
                successfulRoles++;
                continue;
            }

            lastError = Marshal.GetExceptionForHR(hr);
        }

        // Some systems can reject a role while still successfully switching others.
        // Treat it as success if at least one role changed.
        if (successfulRoles > 0)
        {
            AppLogger.Info(nameof(PolicyConfig), $"Endpoint switch succeeded for {successfulRoles} role(s).");
            return;
        }

        AppLogger.Error(nameof(PolicyConfig), "Endpoint switch failed for all roles.", lastError);
        throw lastError ?? new InvalidOperationException("Unable to set default audio device for any audio role.");
    }
}
