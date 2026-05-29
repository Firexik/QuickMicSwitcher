using NAudio.CoreAudioApi;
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
        var mappedDevices = devices.Select(d => new AudioDeviceInfo(d.ID, d.FriendlyName)).ToList();
        AppLogger.Debug(nameof(AudioDeviceService), $"Enumerated {mappedDevices.Count} capture device(s).");
        return mappedDevices;
    }

    public List<AudioDeviceInfo> GetRenderDevices()
    {
        using var enumerator = new MMDeviceEnumerator();
        var devices = enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active);
        var mappedDevices = devices.Select(d => new AudioDeviceInfo(d.ID, d.FriendlyName)).ToList();
        AppLogger.Debug(nameof(AudioDeviceService), $"Enumerated {mappedDevices.Count} render device(s).");
        return mappedDevices;
    }

    public string? GetDefaultCaptureDeviceId()
    {
        using var enumerator = new MMDeviceEnumerator();
        // Many voice apps follow Communications; we set all roles anyway.
        var deviceId = enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Communications)?.ID;
        AppLogger.Debug(nameof(AudioDeviceService), $"Resolved default capture device: {deviceId ?? "(null)"}");
        return deviceId;
    }

    public string? GetDefaultRenderDeviceId()
    {
        using var enumerator = new MMDeviceEnumerator();
        var deviceId = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia)?.ID;
        AppLogger.Debug(nameof(AudioDeviceService), $"Resolved default render device: {deviceId ?? "(null)"}");
        return deviceId;
    }

    public void SetDefaultCaptureDevice(string deviceId)
    {
        AppLogger.Info(nameof(AudioDeviceService), $"Switching default capture device to: {deviceId}");
        PolicyConfig.SetDefaultEndpointAllRoles(deviceId);
    }

    public void SetDefaultRenderDevice(string deviceId)
    {
        AppLogger.Info(nameof(AudioDeviceService), $"Switching default render device to: {deviceId}");
        PolicyConfig.SetDefaultEndpointAllRoles(deviceId);
    }
}
