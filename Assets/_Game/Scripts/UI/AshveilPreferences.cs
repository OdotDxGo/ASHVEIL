using UnityEngine;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Text;
using System.Runtime.InteropServices;
#endif

namespace ForgottenKhan
{
    // Windows PlayerPrefs uses the product name in its registry path. Copy only
    // previously saved game preferences, never overwrite a newer game's value.
    internal static class AshveilPreferences
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        private static void Migrate()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            IntPtr oldKey=IntPtr.Zero,newKey=IntPtr.Zero;
            try
            {
                var root=new IntPtr(unchecked((int)0x80000001));
                if(RegOpenKeyEx(root,@"Software\Forgotten Khan\Forgotten Khan",0,0x20019,out oldKey)!=0)return;
                if(RegCreateKeyEx(root,@"Software\Forgotten Khan\ASHVEIL",0,null,0,0x2001f,IntPtr.Zero,out newKey,out _)!=0)return;
                for(uint i=0;;i++)
                {
                    var nameBuffer=new StringBuilder(256);uint nameLength=256;
                    uint bytes=0;
                    int result=RegEnumValue(oldKey,i,nameBuffer,ref nameLength,IntPtr.Zero,out _,null,ref bytes);
                    if(result==259)break;
                    if(result!=0 && result!=234)continue;
                    string name=nameBuffer.ToString();
                    if(!(name.StartsWith("FK.") || name.StartsWith("khan.matrix.brain.v1") || name.StartsWith("khan.dragon.learning.v1")))continue;
                    uint existing=0;
                    if(name.Contains(".test") || RegQueryValueEx(newKey,name,IntPtr.Zero,out _,null,ref existing)==0)continue;
                    if(bytes>65536)continue;
                    var data=new byte[bytes];
                    if(RegQueryValueEx(oldKey,name,IntPtr.Zero,out uint type,data,ref bytes)==0)
                        RegSetValueEx(newKey,name,0,type,data,bytes);
                }
            }
            catch(System.Exception e){Debug.LogWarning("ASHVEIL preference migration: "+e.Message);}
            finally{if(oldKey!=IntPtr.Zero)RegCloseKey(oldKey);if(newKey!=IntPtr.Zero)RegCloseKey(newKey);}
#endif
        }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [DllImport("advapi32.dll",CharSet=CharSet.Unicode)] private static extern int RegOpenKeyEx(IntPtr key,string sub,uint options,uint access,out IntPtr result);
        [DllImport("advapi32.dll",CharSet=CharSet.Unicode)] private static extern int RegCreateKeyEx(IntPtr key,string sub,uint reserved,string cls,uint options,uint access,IntPtr security,out IntPtr result,out uint disposition);
        [DllImport("advapi32.dll",CharSet=CharSet.Unicode)] private static extern int RegEnumValue(IntPtr key,uint index,StringBuilder name,ref uint length,IntPtr reserved,out uint type,byte[] data,ref uint size);
        [DllImport("advapi32.dll",CharSet=CharSet.Unicode)] private static extern int RegQueryValueEx(IntPtr key,string name,IntPtr reserved,out uint type,byte[] data,ref uint size);
        [DllImport("advapi32.dll",CharSet=CharSet.Unicode)] private static extern int RegSetValueEx(IntPtr key,string name,uint reserved,uint type,byte[] data,uint size);
        [DllImport("advapi32.dll")] private static extern int RegCloseKey(IntPtr key);
#endif
    }
}
