using NAudio.CoreAudioApi;
using QuickMicSwitcher;
using System.Collections.Generic;
using System.Linq;

namespace QuickMicSwitcher;

internal record AudioDeviceInfo(string Id, string Name);

internal sealed class AudioDeviceService
{
    public List<AudioDeviceInfo> GetCaptureDevices()
    {
        using var enumerator = new MMDeviceEnumerator();
        var devices = enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active);
        return devices.Select(d => new AudioDeviceInfo(d.ID, d.FriendlyName)).ToList();
    }

    public List<AudioDeviceInfo> GetRenderDevices()
    {
        using var enumerator = new MMDeviceEnumerator();
        var devices = enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active);
        return devices.Select(d => new AudioDeviceInfo(d.ID, d.FriendlyName)).ToList();
    }

    public string? GetDefaultCaptureDeviceId()
    {
        using var enumerator = new MMDeviceEnumerator();
        // Many voice apps follow Communications; we set all roles anyway.
        return enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Communications)?.ID;
    }

    public string? GetDefaultRenderDeviceId()
    {
        using var enumerator = new MMDeviceEnumerator();
        return enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia)?.ID;
    }

    public void SetDefaultCaptureDevice(string deviceId)
    {
        PolicyConfig.SetDefaultEndpointAllRoles(deviceId);
    }

    public void SetDefaultRenderDevice(string deviceId)
    {
        PolicyConfig.SetDefaultEndpointAllRoles(deviceId);
    }
}
