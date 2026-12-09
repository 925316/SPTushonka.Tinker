namespace UnityEngine
{
    /// <summary>Real struct in the interop dll. Only the members the ESP binds are declared.</summary>
    public struct Vector3
    {
        public float x;
        public float y;
        public float z;

        public Vector3(float x, float y, float z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        public static Vector3 zero
        {
            get { return new Vector3(0f, 0f, 0f); }
        }

        public static Vector3 one
        {
            get { return new Vector3(1f, 1f, 1f); }
        }

        public float magnitude
        {
            get { return Mathf.Sqrt(x * x + y * y + z * z); }
        }

        public float sqrMagnitude
        {
            get { return x * x + y * y + z * z; }
        }

        public static float Distance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dy = a.y - b.y;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        public static Vector3 operator -(Vector3 a, Vector3 b)
        {
            return new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        }

        public static Vector3 operator +(Vector3 a, Vector3 b)
        {
            return new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        }

        public static Vector3 operator *(Vector3 a, float d)
        {
            return new Vector3(a.x * d, a.y * d, a.z * d);
        }
    }

    /// <summary>Real struct in the interop dll.</summary>
    public struct Rect
    {
        public float x;
        public float y;
        public float width;
        public float height;

        public Rect(float x, float y, float width, float height)
        {
            this.x = x;
            this.y = y;
            this.width = width;
            this.height = height;
        }
    }

    public class Camera : Behaviour
    {
        public static Camera main
        {
            get { return null!; }
        }

        /// <summary>Projects a world position into screen space; z &lt; 0 means it is behind the camera.</summary>
        public Vector3 WorldToScreenPoint(Vector3 position)
        {
            return default;
        }
    }

    public static class Mathf
    {
        public static float Sqrt(float f)
        {
            return 0f;
        }

        public static float Abs(float f)
        {
            return 0f;
        }

        public static float Min(float a, float b)
        {
            return 0f;
        }

        public static float Max(float a, float b)
        {
            return 0f;
        }

        public static float Clamp(float value, float min, float max)
        {
            return 0f;
        }

        public static float Clamp01(float value)
        {
            return 0f;
        }

        public static float Lerp(float a, float b, float t)
        {
            return 0f;
        }

        public static float Round(float f)
        {
            return 0f;
        }

        public static int RoundToInt(float f)
        {
            return 0;
        }

        public static float Floor(float f)
        {
            return 0f;
        }

        public static float Ceil(float f)
        {
            return 0f;
        }
    }

    public static class Time
    {
        public static float deltaTime
        {
            get { return 0f; }
        }

        public static float unscaledDeltaTime
        {
            get { return 0f; }
        }

        public static float time
        {
            get { return 0f; }
        }

        public static float unscaledTime
        {
            get { return 0f; }
        }

        public static float realtimeSinceStartup
        {
            get { return 0f; }
        }
    }

    public static class Screen
    {
        public static int width
        {
            get { return 0; }
        }

        public static int height
        {
            get { return 0; }
        }
    }

    public class Texture : Object
    {
    }

    public class Texture2D : Texture
    {
        public Texture2D(int width, int height)
        {
        }

        public static Texture2D whiteTexture
        {
            get { return null!; }
        }
    }
}
