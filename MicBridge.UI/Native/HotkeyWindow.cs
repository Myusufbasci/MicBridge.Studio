using MicBridge.Business.Input;

namespace MicBridge.UI;

/// <summary>
/// Görünmez, yalnızca mesaj alan pencere: sistem çapı kısayolları (RegisterHotKey) kaydeder ve ikinci kez
/// başlatılan uygulamanın "deck'i göster" isteğini alır. Oyun penceresine DLL veya grafik kancası eklenmez;
/// kısayolu Windows'un kendisi bu pencereye iletir.
/// </summary>
internal sealed class HotkeyWindow : NativeWindow, IDisposable
{
    /// <summary>Tek örnek araması bu başlıkla yapılır.</summary>
    public const string WindowTitle = "MicBridgeStudio.MessageWindow";

    /// <summary>İkinci örneğin çalışan örneğe gönderdiği "deck'i öne getir" mesajı.</summary>
    public static readonly uint ShowDeckMessage = NativeMethods.RegisterWindowMessage("MicBridgeStudio.ShowDeck");

    private readonly HashSet<int> _registered = new();

    public HotkeyWindow()
    {
        CreateHandle(new CreateParams { Caption = WindowTitle, Parent = NativeMethods.HWND_MESSAGE });
    }

    /// <summary>Kayıtlı bir kısayola basıldı (kimlik).</summary>
    public event Action<int>? HotkeyPressed;

    public event Action? ShowDeckRequested;

    /// <summary>Kısayolu kaydeder; başka bir uygulama aynı tuşu almışsa false döner.</summary>
    public bool Register(int id, HotkeyChord chord)
    {
        // MOD_NOREPEAT: holding the keys down fires once, not on every auto-repeat.
        bool ok = NativeMethods.RegisterHotKey(Handle, id, (uint)chord.Modifiers | NativeMethods.MOD_NOREPEAT, (uint)chord.VirtualKey);
        if (ok) _registered.Add(id);
        return ok;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WM_HOTKEY)
        {
            HotkeyPressed?.Invoke((int)m.WParam);
            return;
        }

        if (ShowDeckMessage != 0 && (uint)m.Msg == ShowDeckMessage)
        {
            ShowDeckRequested?.Invoke();
            return;
        }

        base.WndProc(ref m);
    }

    public void Dispose()
    {
        if (Handle == IntPtr.Zero) return;
        foreach (var id in _registered)
            NativeMethods.UnregisterHotKey(Handle, id);
        _registered.Clear();
        DestroyHandle();
    }

    /// <summary>Çalışan örneğin mesaj penceresini bulup deck'i öne getirmesini ister; bulunamazsa false.</summary>
    public static bool SignalRunningInstance()
    {
        var target = NativeMethods.FindWindowEx(NativeMethods.HWND_MESSAGE, IntPtr.Zero, null, WindowTitle);
        if (target == IntPtr.Zero) return false;

        // The new process owns the foreground right now; hand it over so the running deck may come to front.
        NativeMethods.GetWindowThreadProcessId(target, out var processId);
        NativeMethods.AllowSetForegroundWindow(processId);
        return NativeMethods.PostMessage(target, ShowDeckMessage, IntPtr.Zero, IntPtr.Zero);
    }
}
