// Total time played (seconds, saved as a double so it stays exact over months of play) decides
// where the sun is, and how that time reads in Stats.
public static class SunClock {
    public const float StartAngle = 90f; // where the sun sat at the start of every round before

    public static float Angle(double timePlayed, float rotationPeriod) {
        if (rotationPeriod <= 0f) return StartAngle;
        double degrees = (StartAngle + timePlayed * 360.0 / rotationPeriod) % 360.0;
        return (float)(degrees < 0 ? degrees + 360.0 : degrees);
    }

    public static string Format(double seconds) {
        long s = (long)System.Math.Max(0, System.Math.Floor(seconds));
        if (s < 60) return s + "s";
        if (s < 3600) return (s / 60) + "m " + (s % 60).ToString("00") + "s";
        return (s / 3600) + "h " + (s % 3600 / 60).ToString("00") + "m";
    }
}
