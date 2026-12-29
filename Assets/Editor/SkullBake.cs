#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
public static class SkullBake {
 static int Root(int[] p,int i){while(p[i]!=i){p[i]=p[p[i]];i=p[i];}return i;}
 static void Join(int[] p,int a,int b){int x=Root(p,a),y=Root(p,b);if(x!=y)p[y]=x;}
 public static void Bake() {
  const string source="Assets/Art/MintSkull.fbx";
  var importer=(ModelImporter)AssetImporter.GetAtPath(source);if(importer==null)throw new Exception("FBX import not found");
  importer.isReadable=true;importer.importAnimation=false;importer.importCameras=false;importer.importLights=false;importer.importBlendShapes=false;importer.SaveAndReimport();
  var obj=AssetDatabase.LoadAssetAtPath<GameObject>(source);if(!obj)throw new Exception("FBX prefab missing");
  var mf=obj.GetComponentInChildren<MeshFilter>(true);if(!mf||!mf.sharedMesh)throw new Exception("FBX mesh absent");
  var m=mf.sharedMesh;var verts=m.vertices;var norms=m.normals;var uv=m.uv;var tris=m.triangles;
  Debug.Log("EMBER skull original "+m.name+" verts="+verts.Length+" tris="+tris.Length/3+" bounds="+m.bounds+" scale="+mf.transform.lossyScale+" rot="+mf.transform.rotation);
  var parent=new int[verts.Length];for(int i=0;i<parent.Length;i++)parent[i]=i;
  var dict=new Dictionary<Vector3Int,int>();
  float q=100000f/Mathf.Max(.001f,m.bounds.size.magnitude);
  for(int i=0;i<verts.Length;i++){var v=verts[i]*q;var key=new Vector3Int(Mathf.RoundToInt(v.x),Mathf.RoundToInt(v.y),Mathf.RoundToInt(v.z));if(dict.TryGetValue(key,out var j))Join(parent,i,j);else dict[key]=i;}
  for(int i=0;i<tris.Length;i+=3){Join(parent,tris[i],tris[i+1]);Join(parent,tris[i],tris[i+2]);}
  var groups=new Dictionary<int,int>();for(int i=0;i<tris.Length;i+=3){int r=Root(parent,tris[i]);groups.TryGetValue(r,out var n);groups[r]=n+1;}
  var biggest=groups.OrderByDescending(x=>x.Value).First();
  Debug.Log("EMBER skull components "+string.Join(",",groups.Values.OrderByDescending(x=>x).Take(12)));
  if(biggest.Value<4000||biggest.Value>25000)throw new Exception("Unexpected dominant skull triangles");
  var vv=new List<Vector3>();var nn=new List<Vector3>();var uu=new List<Vector2>();var tt=new List<int>();var remap=new Dictionary<int,int>();
  Matrix4x4 mat=mf.transform.localToWorldMatrix;
  for(int i=0;i<tris.Length;i+=3){if(Root(parent,tris[i])!=biggest.Key)continue;for(int j=0;j<3;j++){int k=tris[i+j];if(!remap.TryGetValue(k,out int id)){id=vv.Count;remap.Add(k,id);vv.Add(mat.MultiplyPoint3x4(verts[k]));nn.Add(mat.MultiplyVector(norms[k]).normalized);uu.Add(uv[k]);}tt.Add(id);}}
  var b=new Bounds(vv[0],Vector3.zero);foreach(var v in vv)b.Encapsulate(v);
  float scale=.88f/b.size.y;for(int i=0;i<vv.Count;i++)vv[i]=(vv[i]-b.center)*scale;
  var baked=new Mesh{name="CC0 Ossuary Skull normalized"};baked.SetVertices(vv);baked.SetNormals(nn);baked.SetUVs(0,uu);baked.SetTriangles(tt,0);baked.RecalculateBounds();baked.RecalculateTangents();MeshUtility.Optimize(baked);
  const string target="Assets/Resources/RelicSkull.asset";
  if(AssetDatabase.LoadAssetAtPath<Mesh>(target))throw new Exception("Existing baked mesh would be overwritten");
  AssetDatabase.CreateAsset(baked,target);AssetDatabase.SaveAssets();
  var renderer=mf.GetComponent<Renderer>();if(renderer&&renderer.sharedMaterial){var mm=renderer.sharedMaterial;Debug.Log("EMBER skull mat "+mm.name+" texture="+(mm.mainTexture?AssetDatabase.GetAssetPath(mm.mainTexture):"none"));}
  Debug.Log("EMBER skull baked "+baked.vertexCount+" verts "+baked.triangles.Length/3+" triangles "+baked.bounds);
 }
}
#endif