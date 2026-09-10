using System;
using System.Runtime.InteropServices;

namespace ModeOS.Windows
{
    /// <summary>
    /// Minimal COM interop for the Windows Core Audio API (ships with Windows,
    /// no NuGet package needed), scoped ONLY to setting the default output
    /// device's master volume. This isolates all the P/Invoke/COM plumbing
    /// SetVolumeHandler needs in one file inside Windows/, per the "keep audio
    /// interop out of everything else" requirement.
    /// </summary>
    internal static class AudioEndpointVolume
    {
        private const int CLSCTX_ALL = 23; // INPROC_SERVER | INPROC_HANDLER | LOCAL_SERVER | REMOTE_SERVER

        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorComObject
        {
        }

        private enum EDataFlow
        {
            eRender = 0,
            eCapture = 1,
            eAll = 2
        }

        private enum ERole
        {
            eConsole = 0,
            eMultimedia = 1,
            eCommunications = 2
        }

        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            int NotImplemented1();
            int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice ppDevice);
            // Remaining vtable methods (GetDevice, RegisterEndpointNotificationCallback, ...) are unused.
        }

        [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            int Activate([In] ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
            // Remaining vtable methods (OpenPropertyStore, GetId, GetState) are unused.
        }

        [Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolume
        {
            int NotImplemented1();
            int NotImplemented2();
            int GetChannelCount(out int channelCount);
            int SetMasterVolumeLevel(float level, [In] ref Guid eventContext);
            int SetMasterVolumeLevelScalar(float level, [In] ref Guid eventContext);
            // Remaining vtable methods (GetMasterVolumeLevel(Scalar), per-channel, mute, ...) are unused.
        }

        /// <summary>
        /// Sets the master volume of the default audio output device.
        /// <paramref name="scalar"/> is 0.0-1.0. Throws on any COM failure -
        /// the caller (SetVolumeHandler) is responsible for catching/logging.
        /// </summary>
        public static void SetMasterVolumeScalar(float scalar)
        {
            IMMDeviceEnumerator? enumerator = null;
            IMMDevice? device = null;
            IAudioEndpointVolume? endpointVolume = null;
            
            try
            {
                enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
                
                var hr = enumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eMultimedia, out device);
                Marshal.ThrowExceptionForHR(hr);

                var iidAudioEndpointVolume = typeof(IAudioEndpointVolume).GUID;
                hr = device.Activate(ref iidAudioEndpointVolume, CLSCTX_ALL, IntPtr.Zero, out var endpointVolumeObj);
                Marshal.ThrowExceptionForHR(hr);

                endpointVolume = (IAudioEndpointVolume)endpointVolumeObj;
                
                var eventContext = Guid.Empty;
                hr = endpointVolume.SetMasterVolumeLevelScalar(scalar, ref eventContext);
                Marshal.ThrowExceptionForHR(hr);
            }
            finally
            {
                // Ensure COM objects are properly released even if exceptions occur
                if (endpointVolume != null)
                    Marshal.ReleaseComObject(endpointVolume);
                if (device != null)
                    Marshal.ReleaseComObject(device);
                if (enumerator != null)
                    Marshal.ReleaseComObject(enumerator);
            }
        }
    }
}
