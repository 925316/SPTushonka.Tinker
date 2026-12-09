using UnityEngine;

namespace ItemSense;

/// <summary>
/// Injected into il2cpp as a MonoBehaviour so Unity drives the two messages. It holds no state and no
/// managed-only members: everything lives in <see cref="SenseRuntime"/>, which keeps class injection
/// trivial (nothing unsupported for il2cpp to try to marshal).
/// </summary>
public sealed class SenseController : MonoBehaviour
{
    public void Update()
    {
        SenseRuntime.Tick();
    }

    public void OnGUI()
    {
        SenseRuntime.Draw();
    }
}
