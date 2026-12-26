using System;
using System.IO;
using Oka;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PlayerBuild
{
    const string Scene="Assets/Scenes/Lake.unity";
    static T Asset<T>(string path) where T:UnityEngine.Object =>
        AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new Exception("Missing "+path);
    static Material Mat(string key,Shader shader)
    {
        string path="Assets/Art/"+key+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m)return m;
        if(!shader)throw new Exception("Missing shader for "+key);
        m=new Material(shader);
        AssetDatabase.CreateAsset(m,path);
        return m;
    }

    // Only populate the three scene roots created with MCP once, preserving later edits.
    [MenuItem("Oka/Set up Lake scene")]
    public static void Setup()
    {
        var scene=EditorSceneManager.OpenScene(Scene);
        var root=GameObject.Find("Oka Sprint");
        if(root.GetComponent<Sprint>())return;
        var game=root.AddComponent<Sprint>();
        game.track=Asset<TextAsset>("Assets/Art/Track.bytes");
        game.display=Asset<Font>("Assets/Resources/Russo.ttf");
        game.carPrefab=Asset<GameObject>("Assets/Art/Oka.oka");
        game.model=(GameObject)PrefabUtility.InstantiatePrefab(game.carPrefab,GameObject.Find("VAZ-1111").transform);
        game.landscape=(GameObject)PrefabUtility.InstantiatePrefab(Asset<GameObject>("Assets/Art/Pass.oka"),GameObject.Find("Lake Pass").transform);
        game.landscape.transform.Find("finish").gameObject.SetActive(false);
        game.mirrorMaterial=Mat("Mirrors",Shader.Find("Unlit/Texture"));
        game.rubber=Mat("Tyres",Shader.Find("Sprites/Default"));
        var cam=game.main=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
        cam.tag="MainCamera";cam.nearClipPlane=.04f;cam.farClipPlane=2800;cam.fieldOfView=37;
        cam.allowHDR=false;
        var p=new Course(game.track).Road(-20);
        game.model.transform.SetPositionAndRotation(p.pos+.012f*Vector3.up,Quaternion.Euler(-Mathf.Atan(p.grade)*Mathf.Rad2Deg,p.Yaw*Mathf.Rad2Deg,0));
        cam.transform.position=p.pos+new Vector3(-3.85f,1.12f,4.07f);
        cam.transform.LookAt(p.pos+Vector3.up*.74f);
        var light=new GameObject("Afternoon sun").AddComponent<Light>();
        light.type=LightType.Directional;light.shadows=LightShadows.Soft;light.shadowStrength=.88f;
        light.shadowBias=.065f;light.shadowNormalBias=.24f;light.shadowNearPlane=.1f;
        light.transform.forward=new Vector3(-28,-41,-31);
        RenderSettings.sun=light;
        RenderSettings.skybox=Mat("Sky",Asset<Shader>("Assets/Art/PassSky.shader"));
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
        EditorSceneManager.SaveScene(scene,Scene);
        AssetDatabase.SaveAssets();
        Debug.Log("OKA_SCENE meshes "+game.landscape.transform.childCount);
    }
    public static void Verify()
    {
        Setup();
        Checks.Run();
    }
    static void Build(bool capture)
    {
        Setup();
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=new[]{Scene},target=BuildTarget.StandaloneWindows64,
            locationPathName=(capture?"BuildTest/":"Build/")+"OkaSprint.exe",
            extraScriptingDefines=capture?new[]{"OKA_CAPTURE"}:Array.Empty<string>(),
            options=BuildOptions.CompressWithLz4
        });
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception(report.summary.result.ToString());
        Debug.Log("OKA_BUILD "+report.summary.totalSize);
    }
    public static void Capture()
    {
        Verify();
        Build(true);
    }
    [MenuItem("Oka/Build Windows x64")]
    public static void Windows()=>Build(false);
}
