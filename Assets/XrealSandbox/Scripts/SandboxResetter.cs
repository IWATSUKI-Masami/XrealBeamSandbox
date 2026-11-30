using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace XrealSandbox
{
    /// <summary>
    /// 登録した物体を初期位置へ戻す。UI ボタンから呼ぶほか、一定の高さより下に落ちたら自動で戻す。
    /// 掴まれている物体は、選択を解除してから戻す（解除しないと次のフレームで手元へ引き戻される）。
    /// </summary>
    public sealed class SandboxResetter : MonoBehaviour
    {
        const float FallLimitY = -3f;

        [SerializeField] Rigidbody[] targets = new Rigidbody[0];

        Pose[] initialPoses = new Pose[0];

        void Awake()
        {
            initialPoses = new Pose[targets.Length];
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] == null) continue;
                var t = targets[i].transform;
                initialPoses[i] = new Pose(t.position, t.rotation);
            }
        }

        void Update()
        {
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] != null && targets[i].position.y < FallLimitY) ResetOne(i);
            }
        }

        public void ResetAll()
        {
            for (int i = 0; i < targets.Length; i++) ResetOne(i);
        }

        void ResetOne(int i)
        {
            var rb = targets[i];
            if (rb == null) return;

            ReleaseIfGrabbed(rb);
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.transform.SetPositionAndRotation(initialPoses[i].position, initialPoses[i].rotation);
            Physics.SyncTransforms();
        }

        static void ReleaseIfGrabbed(Rigidbody rb)
        {
            var grab = rb.GetComponent<XRGrabInteractable>();
            if (grab == null || !grab.isSelected || grab.interactionManager == null) return;
            grab.interactionManager.CancelInteractableSelection((UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)grab);
        }
    }
}
