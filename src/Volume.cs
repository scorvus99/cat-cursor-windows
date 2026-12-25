using System;
using System.Runtime.InteropServices;

// Read only the master level of the default multimedia endpoint.
class Volume {
 [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator {}
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Devices {
  void Skip();
  void GetDefaultAudioEndpoint(int flow,int role,out Device device);
 }
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Device {
  void Activate(ref Guid iid,int ctx,IntPtr args,[MarshalAs(UnmanagedType.IUnknown)]out object obj);
 }
 [ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Level {
  void Slot1();void Slot2();void Slot3();void Slot4();void Slot5();void Slot6();
  void GetMasterVolumeLevelScalar(out float v);
 }
 Level meter;
 float last;
 public bool Changed(){
  try{
   bool first=meter==null;
   if(first){
    Device device;
    ((Devices)new Enumerator()).GetDefaultAudioEndpoint(0,1,out device);
    Guid id=typeof(Level).GUID; object item;
    device.Activate(ref id,23,IntPtr.Zero,out item);
    meter=(Level)item;
   }
   float level;meter.GetMasterVolumeLevelScalar(out level);
   bool changed=!first&&Math.Abs(level-last)>.001;
   last=level;return changed;
  }catch(COMException){meter=null;return false;}
 }
}
