using System;
using System.IO;
using System.Linq;
using Unity.XR.XREAL;
using UnityEngine;
using UnityEngine.UI;

namespace XrealSandbox.Rehere
{
    /// <summary>
    /// Records what the glasses draw with the XREAL SDK's video capture, for the demo video.
    /// With a camera (One Pro + Eye) the camera image and the virtual content are recorded together.
    /// Air 2 Ultra gives no camera image, so only the virtual content is recorded, on a green background
    /// to be keyed over footage of the room shot separately. The file is saved to Movies/Rehere on the Beam Pro.
    /// </summary>
    public class RehereXrealRecorder : MonoBehaviour
    {
        const string GalleryFolder = "Rehere";
        static readonly Color KeyColor = Color.green;

        [SerializeField] Text label;

        XREALVideoCapture capture;
        bool busy;

        public void Toggle()
        {
            if (busy) { Debug.Log("[Rehere] recorder busy"); return; }
            if (capture != null && capture.IsRecording) Stop();
            else Begin();
        }

        void Begin()
        {
            busy = true;
            SetLabel("…");
            XREALVideoCaptureUtility.CreateAsync(false, created =>
            {
                if (created == null) { Fail("could not create the video capture"); return; }
                capture = created;
                var hasCamera = XREALPlugin.IsHMDFeatureSupported(XREALSupportedFeature.XREAL_FEATURE_RGB_CAMERA);
                Debug.Log($"[Rehere] recording {(hasCamera ? "camera + virtual" : "virtual only, green background")}");
                var resolution = XREALVideoCaptureUtility.SupportedResolutions.OrderByDescending(r => r.width * r.height).First();
                var parameters = new CameraParameters
                {
                    cameraType = Unity.XR.XREAL.CameraType.RGB,
                    hologramOpacity = 0f,
                    frameRate = NativeConstants.RECORD_FPS_DEFAULT,
                    cameraResolutionWidth = resolution.width,
                    cameraResolutionHeight = resolution.height,
                    pixelFormat = CapturePixelFormat.PNG,
                    blendMode = hasCamera ? BlendMode.Blend : BlendMode.VirtualOnly,
                    audioState = AudioState.None,
                    captureSide = CaptureSide.Single,
                    backgroundColor = hasCamera ? Color.black : KeyColor,
                };
                capture.StartVideoModeAsync(parameters, OnVideoModeStarted, true);
            });
        }

        void OnVideoModeStarted(XREALVideoCapture.VideoCaptureResult result)
        {
            if (!result.success) { Fail("could not start the video mode"); return; }
            var path = Path.Combine(Application.persistentDataPath, $"Rehere_{DateTime.Now:yyyyMMdd_HHmmss}.mp4");
            capture.StartRecordingAsync(path, started =>
            {
                busy = false;
                if (!started.success) { Fail("could not start recording"); return; }
                Debug.Log($"[Rehere] recording started: {path}");
                SetLabel("■ Stop");
            });
        }

        void Stop()
        {
            busy = true;
            SetLabel("…");
            capture.StopRecordingAsync(stopped =>
            {
                if (!stopped.success) Debug.LogWarning("[Rehere] stopping the recording reported a failure");
                capture.StopVideoModeAsync(_ =>
                {
                    var encoder = capture.GetContext().GetEncoder() as VideoEncoder;
                    var path = encoder?.EncodeConfig.outPutPath;
                    Debug.Log($"[Rehere] recording saved: {path}");
                    if (!string.IsNullOrEmpty(path)) SaveToGallery(path);
                    Release();
                    busy = false;
                    SetLabel("● Rec");
                });
            });
        }

        static void SaveToGallery(string path)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                new NativeGalleryDataProvider().InsertVideo(path, Path.GetFileName(path), GalleryFolder);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Rehere] could not add the video to the gallery ({e.Message}); it stays at {path}");
            }
#endif
        }

        void Fail(string what)
        {
            Debug.LogError($"[Rehere] recording failed: {what}");
            Release();
            busy = false;
            SetLabel("● Rec");
        }

        void Release()
        {
            capture?.Dispose();
            capture = null;
        }

        void SetLabel(string text)
        {
            if (label != null) label.text = text;
        }

        void OnDestroy() => Release();
    }
}
