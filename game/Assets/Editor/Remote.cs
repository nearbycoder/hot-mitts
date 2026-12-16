using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Lets scripts in tools/ drive an editor that runs without a window (HOTMITTS_REMOTE=port). It only listens on this computer.
///   /ping  /refresh  /play  /stop  /log?since=n  /call?m=Type.Method&amp;a=arg&amp;a=arg
/// </summary>
[InitializeOnLoad]
public static class Remote
{
    class Job { public string Path; public Dictionary<string, List<string>> Query; public string Answer; public ManualResetEventSlim Done = new(false); }
    static readonly ConcurrentQueue<Job> Jobs = new();
    static readonly List<string> Lines = new();
    static HttpListener listener;

    static Remote()
    {
        var port = Environment.GetEnvironmentVariable("HOTMITTS_REMOTE");
        // import workers are editors too and would take the port away
        if (string.IsNullOrEmpty(port) || AssetDatabase.IsAssetImportWorkerProcess()) return;
        Application.logMessageReceivedThreaded += Log;
        EditorApplication.update += Tick;
        AssemblyReloadEvents.beforeAssemblyReload += Close;
        EditorApplication.quitting += Close;
        for (int i = 0; ; i++)
        {
            try { listener = new HttpListener(); listener.Prefixes.Add($"http://127.0.0.1:{port}/"); listener.Start(); break; }
            catch when (i < 40) { Thread.Sleep(250); }
        }
        new Thread(Serve) { IsBackground = true }.Start();
    }

    static void Close() { try { listener?.Stop(); listener?.Close(); } catch { } listener = null; }

    static void Log(string text, string stack, LogType type)
    {
        lock (Lines)
        {
            Lines.Add(type == LogType.Log || type == LogType.Warning ? $"{type}: {text}" : $"{type}: {text}\n{stack}");
            if (Lines.Count > 4000) Lines.RemoveRange(0, 1000);
        }
    }

    static void Serve()
    {
        while (listener != null && listener.IsListening)
        {
            HttpListenerContext c;
            try { c = listener.GetContext(); } catch { return; }
            var job = new Job { Path = c.Request.Url.AbsolutePath, Query = new() };
            foreach (var part in c.Request.Url.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var at = part.IndexOf('='); var key = at < 0 ? part : part[..at]; var value = at < 0 ? "" : Uri.UnescapeDataString(part[(at + 1)..].Replace('+', ' '));
                if (!job.Query.TryGetValue(key, out var list)) job.Query[key] = list = new(); list.Add(value);
            }
            ThreadPool.QueueUserWorkItem(_ =>
            {
                Jobs.Enqueue(job); job.Done.Wait(TimeSpan.FromMinutes(10));
                try { var bytes = Encoding.UTF8.GetBytes(job.Answer ?? "no answer"); c.Response.ContentLength64 = bytes.Length; c.Response.OutputStream.Write(bytes, 0, bytes.Length); c.Response.Close(); } catch { }
            });
        }
    }

    static void Tick()
    {
        while (Jobs.TryDequeue(out var job))
        {
            try { job.Answer = Do(job); } catch (Exception e) { job.Answer = "FAILED " + (e is TargetInvocationException { InnerException: not null } t ? t.InnerException : e); }
            job.Done.Set();
        }
    }

    static string Do(Job j)
    {
        switch (j.Path)
        {
            case "/ping": return $"ok playing={EditorApplication.isPlaying} compiling={EditorApplication.isCompiling || EditorApplication.isUpdating} failed={EditorUtility.scriptCompilationFailed}";
            case "/refresh": AssetDatabase.Refresh(); return "refreshed";
            case "/play": UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Main.unity"); Application.runInBackground = true; EditorApplication.EnterPlaymode(); return "entering";
            case "/stop": EditorApplication.ExitPlaymode(); return "leaving";
            case "/log": { int since = j.Query.TryGetValue("since", out var s) ? int.Parse(s[0]) : 0; lock (Lines) return $"@{Lines.Count}\n" + string.Join("\n", Lines.Skip(since)); }
            case "/call":
            {
                var name = j.Query["m"][0]; int dot = name.LastIndexOf('.'); var args = j.Query.TryGetValue("a", out var l) ? l : new List<string>();
                var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name[..dot])).FirstOrDefault(t => t != null) ?? throw new Exception("no type " + name[..dot]);
                var method = type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).First(m => m.Name == name[(dot + 1)..] && m.GetParameters().Length == args.Count);
                var given = method.GetParameters().Select((p, i) => p.ParameterType == typeof(string) ? args[i] : Convert.ChangeType(args[i], p.ParameterType, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                return method.Invoke(null, given)?.ToString() ?? "done";
            }
        }
        return "unknown " + j.Path;
    }
}
