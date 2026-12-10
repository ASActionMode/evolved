using UnityEngine;

public static class DifficultyLevel
{
    public const int Easy = 0;
    public const int Normal = 1;
    public const int Hard = 2;
    public const int Extreme = 3;
    public const int Impossible = 4;

    public static int Current => Mathf.Clamp(PlayerPrefs.GetInt(GameSettingsKeys.Difficulty, Normal), Easy, Impossible);

    public static int Rules => Current;

    public static bool IsSlientlo => false;

    public static float SpeedScale => 1f;

    public static float WalkSpeedScale => 1f;

    public static float DoorSpeedScale => 1f;

    public static float SlientloShootScale => 1f;
}
