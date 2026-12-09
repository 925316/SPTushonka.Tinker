using BepInEx.Configuration;
using UnityEngine;

namespace ItemSense;

/// <summary>
/// Turns a configured key into a single hit, either on every press or only on a double-tap. Uses
/// GetKeyDown so one physical press fires once; the double-tap branch needs the previous press time.
/// </summary>
internal sealed class DoubleTap
{
    private const float Never = -1000f;

    private readonly ConfigEntry<KeyCode> _key;
    private readonly ConfigEntry<bool> _requireDoubleTap;
    private readonly ConfigEntry<float> _window;

    private float _lastPress = Never;

    internal DoubleTap(ConfigEntry<KeyCode> key, ConfigEntry<bool> requireDoubleTap, ConfigEntry<float> window)
    {
        _key = key;
        _requireDoubleTap = requireDoubleTap;
        _window = window;
    }

    internal bool Poll()
    {
        if (!Input.GetKeyDown(_key.Value))
        {
            return false;
        }

        float now = Time.unscaledTime;

        if (!_requireDoubleTap.Value)
        {
            _lastPress = Never;
            return true;
        }

        if (now - _lastPress <= _window.Value)
        {
            _lastPress = Never;
            return true;
        }

        _lastPress = now;
        return false;
    }
}
