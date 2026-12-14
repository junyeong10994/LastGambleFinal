using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System;
using System.IO;
using System.Linq;
internal static class Master193
{
    // Each shadowed point uses six faces. Match the 512px size the PC atlas
    // actually packed before, without asking it for six 1024px faces first.
    internal static void PointTier(Light light)
    {
        var data=light.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();
        if(!data)data=light.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();
        var so=new SerializedObject(data);
        so.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue=1;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void PreparePoint()
    {
        const string file="Assets/Resources/Last1921/Practical.prefab";
        if(AssetDatabase.LoadAssetAtPath<GameObject>(file))return;
        var go=new GameObject("Practical");
        try{
            var light=go.AddComponent<Light>();
            light.type=LightType.Point;
            PointTier(light);
            PrefabUtility.SaveAsPrefabAsset(go,file);
        }finally{UnityEngine.Object.DestroyImmediate(go);}
    }
    [MenuItem("Tools/00 A195/Release")] public static void Release195()=>Make("Playable","Phase19_5");
    static void Make(string name,string phase)
    {
        var dest=Path.GetFullPath("Builds"+"/"+phase+"/"+name);
        if(File.Exists(dest+"/LastGamble.exe"))throw new IOException("Output exists");
        var root=Path.GetFullPath("Docs/Performance/"+phase+"/"+name);
        Directory.CreateDirectory(root);
        var preload=PlayerSettings.GetPreloadedAssets();
        var stats=PlayerSettings.enableFrameTimingStats;
        var mute=EditorUtility.audioMasterMute;
        try{
            EditorUtility.audioMasterMute=true;
            PreparePoint();
            var opts=new BuildPlayerOptions{
                scenes=EditorBuildSettings.scenes.Where(a=>a.enabled).Select(a=>a.path).ToArray(),
                target=BuildTarget.StandaloneWindows64,locationPathName=dest+"/LastGamble.exe",
                options=BuildOptions.None,
                extraScriptingDefines=new[]{"LG_193_MASTER"}
            };
            var report=BuildPipeline.BuildPlayer(opts);
            var b=report.summary;
            File.WriteAllLines(root+"/Build.txt",new[]{name,Application.unityVersion,b.platform.ToString(),b.result.ToString(),
               $"flags {b.options}, frameStats {PlayerSettings.enableFrameTimingStats}, errors {b.totalErrors}, warnings {b.totalWarnings}, bytes {b.totalSize}",string.Join(", ",opts.scenes)});
            if(b.result==BuildResult.Succeeded)
                using(var sw=File.CreateText(root+"/Packed.csv")){
                    sw.WriteLine("source,bytes");
                    foreach(var group in report.packedAssets.SelectMany(a=>a.contents).GroupBy(a=>a.sourceAssetPath).OrderByDescending(a=>a.Sum(x=>(long)x.packedSize)))
                        sw.WriteLine((group.Key??"").Replace(',', '_')+","+group.Sum(x=>(long)x.packedSize));
                }
        }finally{
            if(stats!=PlayerSettings.enableFrameTimingStats) PlayerSettings.enableFrameTimingStats=stats;
            if(!PlayerSettings.GetPreloadedAssets().SequenceEqual(preload))PlayerSettings.SetPreloadedAssets(preload);
            EditorUtility.audioMasterMute=mute;
            AssetDatabase.SaveAssets();
        }
    }
}

// Set the two scene point lights on built/play-mode copies only.
internal sealed class TitlePoint193 : UnityEditor.Build.IProcessSceneWithReport
{
    public int callbackOrder=>0;
    public void OnProcessScene(UnityEngine.SceneManagement.Scene scene,BuildReport report)
    {
        string pointName = scene.path=="Assets/Scenes/Title.unity" ? "CandleLight"
            : scene.path=="Assets/Scenes/Game.unity" ? "DoorGlow" : null;
        if(pointName==null)return;
        foreach(var root in scene.GetRootGameObjects())
            foreach(var light in root.GetComponentsInChildren<Light>(true))
                if(light.type==LightType.Point && light.shadows!=LightShadows.None && light.name==pointName)
                    Master193.PointTier(light);
    }
}
