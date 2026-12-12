namespace UnityEngine
{
    public static class Mathf
    {
        public static int Max(int a, int b) => System.Math.Max(a, b);
        public static float Clamp01(float value) => System.Math.Clamp(value, 0, 1);
        public static int RoundToInt(float value) => (int)System.Math.Round(value);
    }
}
