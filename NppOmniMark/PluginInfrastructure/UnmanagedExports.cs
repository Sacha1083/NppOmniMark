// NPP plugin platform for .Net v0.94.00 by Kasper B. Graversen etc.
// Adapted for NppOmniMark:
//  * beNotified reads the native SCNotification through a raw pointer copy instead of
//    Marshal.PtrToStructure (ScNotification is blittable), so no reflection-based marshaling
//    happens for the hundreds of notifications Notepad++ emits per second (SCN_PAINTED, SCN_UPDATEUI...).
//  * NPPN_SHUTDOWN is routed through Main.OnNotification so the composition root owns the whole
//    plugin lifecycle in a single place.
using System;
using System.Runtime.InteropServices;
using Kbg.NppPluginNET.PluginInfrastructure;
using NppOmniMark;
using RGiesecke.DllExport;

namespace Kbg.NppPluginNET
{
    class UnmanagedExports
    {
        [DllExport(CallingConvention = CallingConvention.Cdecl)]
        static bool isUnicode()
        {
            return true;
        }

        [DllExport(CallingConvention = CallingConvention.Cdecl)]
        static void setInfo(NppData notepadPlusData)
        {
            PluginBase.nppData = notepadPlusData;
            Main.CommandMenuInit();
        }

        [DllExport(CallingConvention = CallingConvention.Cdecl)]
        static IntPtr getFuncsArray(ref int nbF)
        {
            nbF = PluginBase._funcItems.Items.Count;
            return PluginBase._funcItems.NativePointer;
        }

        [DllExport(CallingConvention = CallingConvention.Cdecl)]
        static uint messageProc(uint Message, IntPtr wParam, IntPtr lParam)
        {
            return 1;
        }

        static IntPtr _ptrPluginName = IntPtr.Zero;
        [DllExport(CallingConvention = CallingConvention.Cdecl)]
        static IntPtr getName()
        {
            if (_ptrPluginName == IntPtr.Zero)
                _ptrPluginName = Marshal.StringToHGlobalUni(Main.PluginName);
            return _ptrPluginName;
        }

        [DllExport(CallingConvention = CallingConvention.Cdecl)]
        static unsafe void beNotified(IntPtr notifyCode)
        {
            if (notifyCode == IntPtr.Zero)
                return;

            // Blittable struct copy straight from native memory: no allocations, no reflection.
            ScNotification notification = *(ScNotification*)notifyCode;

            if (notification.Header.Code == (uint)NppMsg.NPPN_TBMODIFICATION)
            {
                PluginBase._funcItems.RefreshItems();
                Main.SetToolBarIcons();
            }
            else if (notification.Header.Code == (uint)NppMsg.NPPN_SHUTDOWN)
            {
                Main.OnNotification(notification);
                if (_ptrPluginName != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(_ptrPluginName);
                    _ptrPluginName = IntPtr.Zero;
                }
            }
            else
            {
                Main.OnNotification(notification);
            }
        }
    }
}
