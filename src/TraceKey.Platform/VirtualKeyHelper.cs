namespace TraceKey.Platform;

public static class VirtualKeyHelper
{
    public static IReadOnlyList<(int VirtualKey, string DisplayName)> SupportedActivationKeys { get; } =
    [
        (0xA5, "Right Alt (RALT)"),
        (0xA4, "Left Alt (LALT)"),
        (0xA3, "Right Ctrl (RCTRL)"),
        (0xA2, "Left Ctrl (LCTRL)"),
        (0xA1, "Right Shift"),
        (0x14, "Caps Lock"),
        (0x77, "F8"),
        (0x78, "F9"),
        (0x79, "F10")
    ];

    public static IReadOnlyList<(int VirtualKey, string DisplayName)> SupportedCancelKeys { get; } =
    [
        (0x1B, "Escape (ESC)"),
        (0x2E, "Delete"),
        (0x08, "Backspace")
    ];

    public static string GetDisplayName(int vk) =>
        SupportedActivationKeys.FirstOrDefault(k => k.VirtualKey == vk).DisplayName
        ?? SupportedCancelKeys.FirstOrDefault(k => k.VirtualKey == vk).DisplayName
        ?? $"VK 0x{vk:X2}";
}
