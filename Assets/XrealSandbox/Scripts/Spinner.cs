using UnityEngine;

namespace XrealSandbox
{
    /// <summary>描画が止まっていないかを一目で確認するための回転オブジェクト。</summary>
    public sealed class Spinner : MonoBehaviour
    {
        [SerializeField] Vector3 degreesPerSecond = new Vector3(0f, 45f, 20f);

        void Update() => transform.Rotate(degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
