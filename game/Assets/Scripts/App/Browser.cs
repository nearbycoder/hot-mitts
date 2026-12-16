using System;
using System.Runtime.InteropServices;

namespace HotMitts
{
    /// <summary>What the game asks of the web page around it, see Browser.jslib. Outside of a browser there is nothing to ask.</summary>
    public static class Browser
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int WebThumbs(); [DllImport("__Internal")] static extern int WebGrows(); [DllImport("__Internal")] static extern int WebBehind(); [DllImport("__Internal")] static extern string WebGet(string name); [DllImport("__Internal")] static extern int WebPut(string name, string text); [DllImport("__Internal")] static extern void WebDrop(string name);
#else
        static int WebThumbs() => 0; static int WebGrows() => 0; static int WebBehind() => 0; static string WebGet(string name) => null; static int WebPut(string name, string text) => 0; static void WebDrop(string name) { }
#endif
        /// <summary>Is it played with fingers? An iPad calls itself a Mac, so the page looks for the finger and not for the name.</summary>
        public static readonly bool Thumbs = WebThumbs() != 0;
        /// <summary>Can the game fill the whole screen here?</summary>
        public static readonly bool Grows = WebGrows() != 0;
#if UNITY_WEBGL && !UNITY_EDITOR
        /// <summary>What the clock on the wall says.</summary>
        public static DateTime Now => DateTime.UtcNow.AddMinutes(-WebBehind());
#else
        public static DateTime Now => DateTime.Now;
#endif
        /// <summary>The browser's storage that is written at once. Null or false if it is switched off.</summary>
        public static string Get(string name) => WebGet(name); public static bool Put(string name, string text) => WebPut(name, text) != 0; public static void Drop(string name) => WebDrop(name);
    }
}
