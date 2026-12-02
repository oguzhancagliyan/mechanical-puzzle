using System;

public static class GuideMath
{
    public struct SlideAxis
    {
        public float X;
        public float Y;
        public bool Depth;
    }

    public static SlideAxis Axis(float projectedX, float projectedY, float signedDepth, float shortSide)
    {
        float side = shortSide > 0f ? shortSide : 1f;
        float magnitude = (float)Math.Sqrt(projectedX * projectedX + projectedY * projectedY);
        float gain = Math.Max(side * 0.075f, Math.Min(side * 0.16f, magnitude));
        SlideAxis axis = new SlideAxis();
        if (magnitude < side * 0.022f)
        {
            axis.X = 0f;
            axis.Y = signedDepth >= 0f ? gain : -gain;
            axis.Depth = true;
            return axis;
        }

        axis.X = projectedX / magnitude * gain;
        axis.Y = projectedY / magnitude * gain;
        axis.Depth = false;
        return axis;
    }

    public static float Yaw(float current, float dx, float shortSide)
    {
        float side = shortSide > 0f ? shortSide : 1f;
        float yaw = current + 95f * dx / side;
        yaw %= 360f;
        if (yaw >= 180f) yaw -= 360f;
        if (yaw < -180f) yaw += 360f;
        return yaw;
    }

    public static float Pitch(float current, float dy, float shortSide)
    {
        float side = shortSide > 0f ? shortSide : 1f;
        float pitch = current - 70f * dy / side;
        return Math.Max(7f, Math.Min(72f, pitch));
    }
}
