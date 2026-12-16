namespace OpenGamingHub.Services;

public static class InputService
{
    public static bool IsEnabled { get; private set; } = true;

    public static void SetEnabled(bool enabled)
    {
        IsEnabled = enabled;
    }
}