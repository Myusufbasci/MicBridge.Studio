namespace MicBridge.Tests;

using MicBridge.Business.Input;
using Xunit;

/// <summary>Genel kısayol metinlerinin (Ctrl+Alt+1, Ctrl+Shift+M) Win32 kayıt değerlerine ayrıştırılması.</summary>
public class HotkeyChordTests
{
    [Theory]
    [InlineData("Ctrl+Alt+1", HotkeyModifiers.Control | HotkeyModifiers.Alt, 0x31)]
    [InlineData("Ctrl+Alt+3", HotkeyModifiers.Control | HotkeyModifiers.Alt, 0x33)]
    [InlineData("ctrl + shift + m", HotkeyModifiers.Control | HotkeyModifiers.Shift, 0x4D)]
    [InlineData("F5", HotkeyModifiers.None, 0x74)]
    [InlineData("Alt+Num7", HotkeyModifiers.Alt, 0x67)]
    public void TryParse_ValidChord_ShouldGiveModifiersAndVirtualKey(string text, HotkeyModifiers modifiers, int virtualKey)
    {
        Assert.True(HotkeyChord.TryParse(text, out var chord));
        Assert.Equal(modifiers, chord.Modifiers);
        Assert.Equal(virtualKey, chord.VirtualKey);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Ctrl+")]
    [InlineData("Ctrl+Alt")]
    [InlineData("M")]          // a plain letter would fire while typing
    [InlineData("Ctrl+1+2")]
    [InlineData("1+Ctrl")]
    [InlineData("Ctrl+Ctrl+1")]
    [InlineData("Ctrl+F25")]
    public void TryParse_InvalidChord_ShouldFail(string? text)
    {
        Assert.False(HotkeyChord.TryParse(text, out _));
    }

    [Theory]
    [InlineData("Ctrl+Alt+1")]
    [InlineData("Ctrl+Shift+M")]
    [InlineData("Shift+F12")]
    public void ToString_ShouldRoundTrip(string text)
    {
        Assert.True(HotkeyChord.TryParse(text, out var chord));
        Assert.Equal(text, chord.ToString());
    }
}
