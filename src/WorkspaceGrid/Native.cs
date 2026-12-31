using System.Runtime.InteropServices;
namespace WorkspaceGrid;
internal static class Native {
 public const int WH_KEYBOARD_LL=13, WM_KEYDOWN=0x100, WM_SYSKEYDOWN=0x104, WM_HOTKEY=0x312;
 public const int VK_SHIFT=0x10, VK_CONTROL=0x11, VK_MENU=0x12, VK_LWIN=0x5B,VK_RWIN=0x5C;
 public const uint MOD_ALT=1, MOD_NOREPEAT=0x4000;
 public delegate nint HookProc(int code,nint wp,nint lp);
 [DllImport("user32.dll",SetLastError=true)] public static extern bool RegisterHotKey(nint hwnd,int id,uint modifiers,uint vk);
 [DllImport("user32.dll")] public static extern bool UnregisterHotKey(nint hwnd,int id);
 [DllImport("user32.dll",SetLastError=true)] public static extern nint SetWindowsHookEx(int id,HookProc cb,nint module,uint thread);
 [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(nint hook);
 [DllImport("user32.dll")] public static extern nint CallNextHookEx(nint hook,int code,nint wp,nint lp);
 [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int key);
 [DllImport("user32.dll")] public static extern nint GetForegroundWindow();
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] public static extern nint LoadLibrary(string path);
 [DllImport("kernel32.dll",CharSet=CharSet.Ansi)] public static extern nint GetProcAddress(nint module,string name);
 [DllImport("kernel32.dll")] public static extern bool FreeLibrary(nint module);
 public static bool Down(int vk)=>(GetAsyncKeyState(vk)&0x8000)!=0;
}
