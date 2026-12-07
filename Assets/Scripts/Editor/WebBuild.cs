using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Production web (WebGL) build for Vercel.
//
//   Menu:          CalGalDelParPan > Build Web (WebGL for Vercel)
//   Command line:  Unity -batchmode -quit -projectPath <project> -buildTarget WebGL
//                        -executeMethod WebBuild.BuildFromCommandLine -logFile build-web.log
//
// Output: <project>/WebBuild (index.html, Build/, TemplateData/, vercel.json). That folder is
// committed to Git and Vercel serves it as a static site (Framework preset "Other", no build
// command, Root Directory "WebBuild"). See DEPLOYMENT.md.
public static class WebBuild
{
    public const string OutputFolder = "WebBuild";
    const string VercelConfigSource = "Tools/Web/vercel.json";
    const string Template = "PROJECT:CalGalDelParPan";
    const long GitHubFileLimit = 100L * 1024 * 1024;  // GitHub rejects files over 100 MB
    const long WarnFileSize = 50L * 1024 * 1024;      // GitHub warns over 50 MB

    [MenuItem("CalGalDelParPan/Build Web (WebGL for Vercel)")]
    public static void BuildFromMenu()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Stop Play mode first."); return; }
        bool ok = Build(out string summary);
        EditorUtility.DisplayDialog("CalGalDelParPan: web build", summary, "OK");
        if (ok) EditorUtility.RevealInFinder(Path.Combine(OutputFolder, "index.html"));
    }

    public static void BuildFromCommandLine()
    {
        bool ok = Build(out string summary);
        Debug.Log("[CalGalDelParPan] Web build\n" + summary);
        EditorApplication.Exit(ok ? 0 : 1);
    }

    public static void ApplyWebSettings()
    {
        PlayerSettings.WebGL.template = Template;
        // Gzip + decompression fallback: browsers decompress natively when the server sends
        // Content-Encoding: gzip (vercel.json does), and the loader decompresses the files itself
        // if a host doesn't, so the game still starts instead of showing a blank page.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;            // cache game data in the browser between visits
        PlayerSettings.WebGL.nameFilesAsHashes = false;     // stable file names (index.html never goes stale)
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.WebGL.showDiagnostics = false;
        PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Low);
    }

    public static bool Build(out string summary)
    {
        ApplyWebSettings();

        // start from an empty output folder so no stale files get deployed
        if (Directory.Exists(OutputFolder)) Directory.Delete(OutputFolder, true);

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputFolder,
            target = BuildTarget.WebGL,
            targetGroup = BuildTargetGroup.WebGL,
            options = BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        var sb = new StringBuilder();
        if (report.summary.result != BuildResult.Succeeded)
        {
            sb.AppendLine("Build FAILED: " + report.summary.result + " (" + report.summary.totalErrors + " errors). See the Console.");
            summary = "RESULT: FAILED\n" + sb.ToString();
            WriteSummary(summary);
            return false;
        }

        if (File.Exists(VercelConfigSource))
            File.Copy(VercelConfigSource, Path.Combine(OutputFolder, "vercel.json"), true);
        else
            sb.AppendLine("WARNING: " + VercelConfigSource + " is missing; vercel.json was not added.");

        bool ok = true;
        long total = 0;
        sb.AppendLine("Build succeeded in " + report.summary.totalTime.TotalMinutes.ToString("F1") + " min. Scenes: " + string.Join(", ", scenes));
        foreach (var file in Directory.GetFiles(OutputFolder, "*", SearchOption.AllDirectories).OrderBy(f => f))
        {
            long size = new FileInfo(file).Length;
            total += size;
            string rel = file.Substring(OutputFolder.Length + 1).Replace('\\', '/');
            string flag = size > GitHubFileLimit ? "  <-- TOO LARGE FOR GITHUB (100 MB)" : size > WarnFileSize ? "  <-- large" : "";
            if (size > GitHubFileLimit) ok = false;
            sb.AppendLine("  " + rel + "  " + (size / 1048576.0).ToString("F2") + " MB" + flag);
        }
        sb.AppendLine("Total: " + (total / 1048576.0).ToString("F2") + " MB in " + OutputFolder + "/");
        if (!File.Exists(Path.Combine(OutputFolder, "index.html"))) { ok = false; sb.AppendLine("ERROR: index.html was not produced."); }
        sb.Insert(0, ok ? "RESULT: OK\n" : "RESULT: PROBLEMS\n");
        summary = sb.ToString();
        WriteSummary(summary);
        return ok;
    }

    // Also written to Logs/ (ignored by Git) so the result is readable after a long build.
    static void WriteSummary(string text)
    {
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/web-build-summary.txt", System.DateTime.Now + "\n" + text);
    }
}
