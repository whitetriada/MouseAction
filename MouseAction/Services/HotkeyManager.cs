using System.ComponentModel;
using System.Runtime.InteropServices;
using MouseAction.Interop;
using MouseAction.Models;

namespace MouseAction.Services;

public sealed class HotkeyManager : NativeWindow, IDisposable
{
    private const int HotkeyId = 0x4D41;
    private const int ProbeHotkeyId = HotkeyId + 1;
    private bool _isRegistered;

    public event EventHandler? HotkeyPressed;

    public HotkeyDefinition CurrentHotkey { get; private set; } = HotkeyDefinition.Default();

    public HotkeyManager()
    {
        CreateHandle(new CreateParams());
    }

    public void Register(HotkeyDefinition hotkey)
    {
        ArgumentNullException.ThrowIfNull(hotkey);

        if (Handle == IntPtr.Zero)
        {
            CreateHandle(new CreateParams());
        }

        if (_isRegistered && AreEqual(CurrentHotkey, hotkey))
        {
            return;
        }

        if (hotkey.IsEmpty)
        {
            Unregister();
            CurrentHotkey = hotkey.Clone();
            return;
        }

        EnsureHotkeyCanBeRegistered(hotkey);

        var previousHotkey = _isRegistered ? CurrentHotkey.Clone() : null;
        var hadRegisteredHotkey = _isRegistered;

        if (hadRegisteredHotkey)
        {
            NativeMethods.UnregisterHotKey(Handle, HotkeyId);
            _isRegistered = false;
        }

        try
        {
            RegisterHotkeyCore(Handle, HotkeyId, hotkey);
            _isRegistered = true;
            CurrentHotkey = hotkey.Clone();
        }
        catch
        {
            if (hadRegisteredHotkey && previousHotkey is not null && !previousHotkey.IsEmpty)
            {
                RegisterHotkeyCore(Handle, HotkeyId, previousHotkey);
                _isRegistered = true;
                CurrentHotkey = previousHotkey.Clone();
            }

            throw;
        }
    }

    public void Unregister()
    {
        if (!_isRegistered || Handle == IntPtr.Zero)
        {
            return;
        }

        NativeMethods.UnregisterHotKey(Handle, HotkeyId);
        _isRegistered = false;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WM_HOTKEY && m.WParam.ToInt32() == HotkeyId)
        {
            HotkeyPressed?.Invoke(this, EventArgs.Empty);
        }

        base.WndProc(ref m);
    }

    public void Dispose()
    {
        Unregister();

        if (Handle != IntPtr.Zero)
        {
            DestroyHandle();
        }

        GC.SuppressFinalize(this);
    }

    private static void EnsureHotkeyCanBeRegistered(HotkeyDefinition hotkey)
    {
        using var probeWindow = new ProbeWindow();
        var isProbeRegistered = false;

        try
        {
            RegisterHotkeyCore(probeWindow.Handle, ProbeHotkeyId, hotkey);
            isProbeRegistered = true;
        }
        finally
        {
            if (isProbeRegistered)
            {
                NativeMethods.UnregisterHotKey(probeWindow.Handle, ProbeHotkeyId);
            }
        }
    }

    private static void RegisterHotkeyCore(IntPtr handle, int hotkeyId, HotkeyDefinition hotkey)
    {
        if (!NativeMethods.RegisterHotKey(handle, hotkeyId, (uint)hotkey.Modifiers, (uint)hotkey.Key))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), $"Unable to register hotkey {hotkey}.");
        }
    }

    private static bool AreEqual(HotkeyDefinition left, HotkeyDefinition right)
    {
        return left.Key == right.Key && left.Modifiers == right.Modifiers;
    }

    private sealed class ProbeWindow : NativeWindow, IDisposable
    {
        public ProbeWindow()
        {
            CreateHandle(new CreateParams());
        }

        public void Dispose()
        {
            if (Handle != IntPtr.Zero)
            {
                DestroyHandle();
            }

            GC.SuppressFinalize(this);
        }
    }
}
