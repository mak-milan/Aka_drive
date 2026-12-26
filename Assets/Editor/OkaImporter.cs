using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor.AssetImporters;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Mesh archive prepared by Tools/bake.cjs. Unity handles mesh serialization, instancing and culling.
[ScriptedImporter(3, "oka")]
public sealed class OkaImporter : ScriptedImporter
{
    public override void OnImportAsset(AssetImportContext context)
    {
        var materials = new Dictionary<string, Material>();
        using var stream = new GZipStream(File.OpenRead(context.assetPath), CompressionMode.Decompress);
        using var reader = new BinaryReader(stream);
        string Text() => Encoding.UTF8.GetString(reader.ReadBytes(reader.ReadInt32()));
        float F() => reader.ReadSingle();
        Vector3 V() => new Vector3(F(), F(), F());
        var nodes = new Transform[reader.ReadInt32()];
        for (int i=0; i<nodes.Length; i++)
        {
            int parent = reader.ReadInt32();
            var obj = new GameObject(Text());
            var tr = nodes[i] = obj.transform;
            if (parent >= 0) tr.SetParent(nodes[parent], false);
            tr.localPosition = V();
            tr.localRotation = new Quaternion(F(), F(), F(), F());
            string key = Text();
            if (key.Length == 0) continue;
            if (obj.name!="start" && obj.name!="finish") obj.name+=" "+i;
            int n = reader.ReadInt32();
            var p = new Vector3[n]; var normal = new Vector3[n];
            var uv = new Vector2[n]; var c = new Color32[n];
            for (int j=0; j<n; j++)
            {
                p[j]=V(); normal[j]=V(); uv[j]=new Vector2(F(),F());
                c[j]=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),reader.ReadByte());
            }
            int[] indices = new int[reader.ReadInt32()];
            for(int j=0;j<indices.Length;j++) indices[j]=reader.ReadInt32();
            var mesh = new Mesh { name = obj.name+" "+i, indexFormat = n>65534 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.vertices=p; mesh.normals=normal; mesh.uv=uv; mesh.colors32=c;
            mesh.triangles=indices;
            mesh.RecalculateBounds();
            context.AddObjectToAsset("Geo"+i,mesh);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.AddComponent<MeshRenderer>();
            if (!materials.TryGetValue(key,out var mat))
            {

                string path="Assets/Art/Materials/"+key+".mat";
                context.DependsOnArtifact(path);
                mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!mat)throw new InvalidDataException("Missing material "+path);
                materials.Add(key,mat);
            }
            renderer.sharedMaterial=mat;
            if (key=="Ground" || key=="Horizon" || key=="lake" || key=="asphalt" || mat.renderQueue>2500)
                renderer.shadowCastingMode=ShadowCastingMode.Off;
            else renderer.shadowCastingMode=ShadowCastingMode.TwoSided;
        }
        context.AddObjectToAsset("root", nodes[0].gameObject);
        context.SetMainObject(nodes[0].gameObject);
    }
}

