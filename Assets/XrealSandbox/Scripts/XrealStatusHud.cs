using System.Text;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.XR.XREAL;
#endif

namespace XrealSandbox
{
    /// <summary>
    /// グラス・トラッキング・入力の状態とフレームレートを World Space の Text に表示する。
    /// XREAL のネイティブ API は実機（Android）でのみ呼ぶ。
    /// </summary>
    public sealed class XrealStatusHud : MonoBehaviour
    {
        const float RefreshIntervalSeconds = 0.5f;

        [SerializeField] Text output;
        [SerializeField] Transform head;

        float elapsed;
        int frames;
        float fps;

        void Update()
        {
            frames++;
            elapsed += Time.unscaledDeltaTime;
            if (elapsed < RefreshIntervalSeconds) return;

            fps = frames / elapsed;
            frames = 0;
            elapsed = 0f;
            if (output != null) output.text = BuildReport();
        }

        string BuildReport()
        {
            var sb = new StringBuilder();
            sb.AppendLine("<b>XREAL Beam Pro Sandbox</b>");
            sb.AppendLine($"FPS: {fps:F0}");
            AppendDeviceInfo(sb);
            if (head != null)
            {
                var p = head.localPosition;
                var r = head.localEulerAngles;
                sb.AppendLine($"Head pos: {p.x:F2}, {p.y:F2}, {p.z:F2}");
                sb.AppendLine($"Head rot: {r.x:F0}, {r.y:F0}, {r.z:F0}");
            }
            return sb.ToString();
        }

        static void AppendDeviceInfo(StringBuilder sb)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                sb.AppendLine($"Device: {XREALPlugin.GetDeviceType()} ({XREALPlugin.GetDeviceCategory()})");
                sb.AppendLine($"Tracking: {XREALPlugin.GetTrackingType()}");
                sb.AppendLine($"Input: {XREALPlugin.GetInputSource()}  Hands supported: {XREALPlugin.IsHandTrackingSupported()}");
                uint hz = 0;
                if (XREALPlugin.GetDeviceRefreshRate(ref hz)) sb.AppendLine($"Display: {hz} Hz");
            }
            catch (System.Exception e)
            {
                sb.AppendLine($"XREAL API error: {e.GetType().Name}");
                Debug.LogException(e);
            }
#else
            sb.AppendLine("Device: (Editor — XREAL API は実機のみ)");
#endif
        }
    }
}
