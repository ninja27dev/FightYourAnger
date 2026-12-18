using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace MugshotMayhem
{
    public static class FilePickerUtil
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public class OpenFileName
        {
            public int structSize = 0;
            public IntPtr dlgOwner = IntPtr.Zero;
            public IntPtr instance = IntPtr.Zero;
            public string filter = null;
            public string customFilter = null;
            public int maxCustFilter = 0;
            public int filterIndex = 0;
            public string file = null;
            public int maxFile = 0;
            public string fileTitle = null;
            public int maxFileTitle = 0;
            public string initialDir = null;
            public string title = null;
            public int flags = 0;
            public short fileOffset = 0;
            public short fileExtension = 0;
            public string defExt = null;
            public IntPtr custData = IntPtr.Zero;
            public IntPtr hook = IntPtr.Zero;
            public string templateName = null;
            public IntPtr reservedPtr = IntPtr.Zero;
            public int reservedInt = 0;
            public int flagsEx = 0;
        }

        [DllImport("comdlg32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern bool GetOpenFileName([In, Out] OpenFileName ofn);
#endif

        public static string PromptPickImage()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            try
            {
                OpenFileName ofn = new OpenFileName();
                ofn.structSize = Marshal.SizeOf(ofn);
                ofn.filter = "Image Files (*.png;*.jpg;*.jpeg;*.bmp)\0*.png;*.jpg;*.jpeg;*.bmp\0All Files (*.*)\0*.*\0\0";
                ofn.file = new string(new char[512]);
                ofn.maxFile = ofn.file.Length;
                ofn.fileTitle = new string(new char[128]);
                ofn.maxFileTitle = ofn.fileTitle.Length;

                string myPictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                if (Directory.Exists(myPictures))
                {
                    ofn.initialDir = myPictures;
                }
                else
                {
                    ofn.initialDir = Directory.GetCurrentDirectory();
                }

                ofn.title = "Select Any Photo For Fight Your Anger";
                ofn.flags = 0x00080000 | 0x00001000 | 0x00000800 | 0x00000008;

                if (GetOpenFileName(ofn))
                {
                    string path = ofn.file;
                    if (!string.IsNullOrEmpty(path))
                    {
                        int nullIdx = path.IndexOf('\0');
                        if (nullIdx >= 0) path = path.Substring(0, nullIdx);
                        path = path.Trim();
                        if (File.Exists(path)) return path;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[FilePickerUtil] Native file picker error: " + ex.Message);
            }
#endif
            return null;
        }
    }
}
