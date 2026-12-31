using System.Runtime.InteropServices;
namespace WorkspaceGrid;
// Experimental adapter. An external DLL is OPTIONAL; absence disables desktop actions safely.
// IMPORTANT: compatibility with Windows 11 build 26300.10251 has NOT been verified.
internal sealed class DesktopAdapter:IDisposable {
 private readonly nint library;
 [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int GetInt();
 [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int Switch(int target);
 [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int Move(nint hwnd,int target);
 private readonly GetInt? current,count;
 private readonly Switch? go;
 private readonly Move? move;
 public bool Ready=>current!=null&&count!=null&&go!=null&&move!=null;
 public string Status {get;}
 public DesktopAdapter(){
  string file=Path.Combine(AppContext.BaseDirectory,"VirtualDesktopAccessor.dll");
  if(!File.Exists(file)){Status="VirtualDesktopAccessor.dll missing; navigation disabled";return;}
  library=Native.LoadLibrary(file);
  if(library==0){Status="DLL could not be loaded";return;}
  current=Bind<GetInt>("GetCurrentDesktopNumber");count=Bind<GetInt>("GetDesktopCount");go=Bind<Switch>("GoToDesktopNumber");move=Bind<Move>("MoveWindowToDesktopNumber");
  Status=Ready?"Experimental DLL loaded; build compatibility unverified":"DLL exports missing";
 }
 private T? Bind<T>(string name) where T:Delegate {var ptr=Native.GetProcAddress(library,name);return ptr==0?null:Marshal.GetDelegateForFunctionPointer<T>(ptr);}
 public (int index,int count) Snapshot(){if(!Ready)throw new InvalidOperationException(Status);int i=current!(),n=count!();if(i<0||n<=0||i>=n)throw new InvalidOperationException("Invalid desktop snapshot");return(i,n);}
 public void SwitchTo(int target){if(go!(target)<0)throw new InvalidOperationException("Desktop switch failed");}
 public void Follow(nint hwnd,int target){if(hwnd==0)throw new InvalidOperationException("No foreground window");if(move!(hwnd,target)<0)throw new InvalidOperationException("Window move failed; stayed on current desktop");try{SwitchTo(target);}catch(Exception ex){throw new InvalidOperationException("Window moved, but switch failed; select target manually",ex);}}
 public void Dispose(){if(library!=0)Native.FreeLibrary(library);}
}
