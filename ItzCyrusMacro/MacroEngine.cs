using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;

namespace ItzCyrusMacro;

/// <summary>
/// Windows-native replacement for the BloodLine input engine.
/// Trigger: right mouse button release. Toggle: DELETE. Original key profile and 30 ms hold are preserved.
/// </summary>
public sealed class MacroEngine : IDisposable
{
    private const int WhMouseLl = 14;
    private const int WhKeyboardLl = 13;
    private const int WmRButtonUp = 0x0205;
    private const int WmKeyDown = 0x0100;
    private const int WmSysKeyDown = 0x0104;
    private const int WmKeyUp = 0x0101;
    private const int WmSysKeyUp = 0x0105;
    private const int VkDelete = 0x2E;
    private const ushort VkShift = 0x10;
    private const short VkQFallback = 0x51;
    private const short VkEFallback = 0x45;
    private const short VkOemPlusFallback = 0x00BB;
    private const uint KeyeventfKeyup = 0x0002;
    private const uint InputKeyboard = 1;

    private readonly LowLevelMouseProc _mouseCallback;
    private readonly LowLevelKeyboardProc _keyboardCallback;
    private IntPtr _mouseHook;
    private IntPtr _keyboardHook;
    private int _enabled = 1;
    private int _busy;
    private int _comboCount;
    private int _deleteIsDown;
    private int _disposed;

    public event Action<bool>? EnabledChanged;
    public event Action<int, DateTime>? MacroExecuted;
    public event Action<string>? ErrorOccurred;

    public MacroEngine()
    {
        _mouseCallback = MouseHookCallback;
        _keyboardCallback = KeyboardHookCallback;
    }

    public bool IsEnabled => Volatile.Read(ref _enabled) == 1;
    public int ComboCount => Volatile.Read(ref _comboCount);

    public void Start()
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) == 1, this);
        if (_mouseHook != IntPtr.Zero || _keyboardHook != IntPtr.Zero) return;

        IntPtr moduleHandle = GetModuleHandle(null);
        _mouseHook = SetWindowsHookEx(WhMouseLl, _mouseCallback, moduleHandle, 0);
        if (_mouseHook == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "نصب قلاب ماوس ویندوز انجام نشد.");

        _keyboardHook = SetWindowsHookEx(WhKeyboardLl, _keyboardCallback, moduleHandle, 0);
        if (_keyboardHook == IntPtr.Zero)
        {
            int error = Marshal.GetLastWin32Error();
            UnhookWindowsHookEx(_mouseHook);
            _mouseHook = IntPtr.Zero;
            throw new Win32Exception(error, "نصب میانبر سراسری Delete انجام نشد.");
        }
    }

    public void SetEnabled(bool enabled)
    {
        int next = enabled ? 1 : 0;
        int previous = Interlocked.Exchange(ref _enabled, next);
        if (previous != next)
            EnabledChanged?.Invoke(enabled);
    }

    public void Toggle() => SetEnabled(!IsEnabled);

    private IntPtr MouseHookCallback(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0 && wParam == (IntPtr)WmRButtonUp && IsEnabled && Volatile.Read(ref _disposed) == 0)
        {
            // Match the source loop: one sequence at a time; mouse-hook callback stays fast.
            if (Interlocked.CompareExchange(ref _busy, 1, 0) == 0)
            {
                IntPtr activeLayout = GetKeyboardLayout(0);
                ThreadPool.QueueUserWorkItem(_ => ExecuteMacro(activeLayout));
            }
        }
        return CallNextHookEx(_mouseHook, code, wParam, lParam);
    }

    private IntPtr KeyboardHookCallback(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0 && Volatile.Read(ref _disposed) == 0)
        {
            int message = wParam.ToInt32();
            var data = Marshal.PtrToStructure<KbdLlHookStruct>(lParam);
            if (data.VirtualKey == VkDelete)
            {
                if ((message == WmKeyDown || message == WmSysKeyDown) && Interlocked.Exchange(ref _deleteIsDown, 1) == 0)
                    Toggle();
                else if (message == WmKeyUp || message == WmSysKeyUp)
                    Interlocked.Exchange(ref _deleteIsDown, 0);
            }
        }
        return CallNextHookEx(_keyboardHook, code, wParam, lParam);
    }

    private void ExecuteMacro(IntPtr keyboardLayout)
    {
        try
        {
            if (!IsEnabled || Volatile.Read(ref _disposed) == 1) return;

            int count = Interlocked.Increment(ref _comboCount);
            DateTime executedAt = DateTime.Now;
            MacroExecuted?.Invoke(count, executedAt);

            // Original BloodLine profile: Q -> E -> Q -> =, 30 ms key-down duration per key.
            PressCharacterFor30Ms('q', keyboardLayout);
            PressCharacterFor30Ms('e', keyboardLayout);
            PressCharacterFor30Ms('q', keyboardLayout);
            PressCharacterFor30Ms('=', keyboardLayout);
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke($"خطا در ارسال ورودی کیبورد: {ex.Message}");
        }
        finally
        {
            Interlocked.Exchange(ref _busy, 0);
        }
    }

    private void PressCharacterFor30Ms(char character, IntPtr keyboardLayout)
    {
        if (Volatile.Read(ref _disposed) == 1) return;

        short mapping = VkKeyScanEx(character, keyboardLayout);
        if (mapping == -1)
        {
            mapping = character switch
            {
                'q' => VkQFallback,
                'e' => VkEFallback,
                '=' => VkOemPlusFallback,
                _ => VkOemPlusFallback
            };
        }

        ushort virtualKey = (ushort)(mapping & 0xFF);
        bool needsShift = ((mapping >> 8) & 0x01) != 0;
        if (needsShift)
            SendKeyboardInput(VkShift, keyUp: false);

        try
        {
            SendKeyboardInput(virtualKey, keyUp: false);
            Thread.Sleep(30);
        }
        finally
        {
            try
            {
                SendKeyboardInput(virtualKey, keyUp: true);
            }
            finally
            {
                if (needsShift)
                    SendKeyboardInput(VkShift, keyUp: true);
            }
        }
    }

    private static void SendKeyboardInput(ushort virtualKey, bool keyUp)
    {
        var input = new Input
        {
            Type = InputKeyboard,
            Data = new InputUnion
            {
                Keyboard = new KeyboardInput
                {
                    VirtualKey = virtualKey,
                    ScanCode = 0,
                    Flags = keyUp ? KeyeventfKeyup : 0,
                    Time = 0,
                    ExtraInfo = UIntPtr.Zero
                }
            }
        };

        uint sent = SendInput(1, new[] { input }, Marshal.SizeOf<Input>());
        if (sent != 1)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows ورودی کیبورد را نپذیرفت.");
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1) return;
        if (_mouseHook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_mouseHook);
            _mouseHook = IntPtr.Zero;
        }
        if (_keyboardHook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_keyboardHook);
            _keyboardHook = IntPtr.Zero;
        }
    }

    private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct KbdLlHookStruct
    {
        public uint VirtualKey;
        public uint ScanCode;
        public uint Flags;
        public uint Time;
        public UIntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public InputUnion Data;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MouseInput Mouse;
        [FieldOffset(0)] public KeyboardInput Keyboard;
        [FieldOffset(0)] public HardwareInput Hardware;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int Dx;
        public int Dy;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public UIntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput
    {
        public ushort VirtualKey;
        public ushort ScanCode;
        public uint Flags;
        public uint Time;
        public UIntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HardwareInput
    {
        public uint Message;
        public ushort ParamL;
        public ushort ParamH;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc callback, IntPtr module, uint threadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc callback, IntPtr module, uint threadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, Input[] inputs, int inputSize);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? moduleName);

    [DllImport("user32.dll")]
    private static extern IntPtr GetKeyboardLayout(uint threadId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern short VkKeyScanEx(char character, IntPtr keyboardLayout);
}
