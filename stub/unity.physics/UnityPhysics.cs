using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace UnityEngine
{
    /// <summary>Values are baked into call sites; keep the real numeric values.</summary>
    public enum QueryTriggerInteraction
    {
        UseGlobal = 0,
        Ignore = 1,
        Collide = 2,
    }

    /// <summary>Real type in UnityEngine.PhysicsModule; only the members the scan touches.</summary>
    public partial class Collider : Component
    {
        public Bounds bounds { get; }
    }

    /// <summary>Real type in UnityEngine.PhysicsModule; static overlap queries only.</summary>
    public partial class Physics
    {
        public static Il2CppReferenceArray<Collider> OverlapSphere(
            Vector3 position,
            float radius,
            int layerMask,
            QueryTriggerInteraction queryTriggerInteraction
        )
        {
            return null!;
        }

        public static Il2CppReferenceArray<Collider> OverlapSphere(Vector3 position, float radius, int layerMask)
        {
            return null!;
        }
    }
}

