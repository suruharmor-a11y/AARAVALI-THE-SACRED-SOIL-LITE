using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aaravali.Lite.World
{
    /// <summary>Lightweight procedural Aravalli greybox. Replace procedural height with licensed SRTM bake for geographic fidelity.</summary>
    [DisallowMultipleComponent]
    public sealed class MewarWorldGenerator : MonoBehaviour
    {
        [SerializeField] MewarMapDataLoader mapLoader;
        [SerializeField, Range(4,6)] int worldSizeKm = 6;
        [SerializeField, Range(129,513)] int heightmapResolution = 513;
        [SerializeField] float terrainHeight = 420f;\n        [Header("Selected 4–6 km GIS crop centre (WGS84)")]\n        [SerializeField] double centerLatitude = 24.276678;\n        [SerializeField] double centerLongitude = 73.843494;
        [SerializeField] bool generateOnStart;
        [SerializeField] Material terrainMaterial, roadMaterial, waterMaterial;
        [SerializeField] float roadWidth = 7f;
        readonly Dictionary<string, Transform> anchors = new Dictionary<string, Transform>();
        public IReadOnlyDictionary<string, Transform> Anchors => anchors;

        void Start() { if (generateOnStart) BuildWorld(); }

        public bool BuildWorld()
        {
            if (!mapLoader) mapLoader = GetComponent<MewarMapDataLoader>();
            if (!mapLoader || mapLoader.Data == null && !mapLoader.Load()) { Debug.LogError("[MewarWorld] Map data unavailable.", this); return false; }
            ClearGenerated();
            var points = new List<MewarMapLocationData>();
            foreach (var p in mapLoader.Locations)
                if (p != null && p.geoReference != null && p.coordinateStatus != "unresolved") points.Add(p);
            if (points.Count < 2) { Debug.LogError("[MewarWorld] Need at least two georeferenced POIs.", this); return false; }

            double meanLat = 0; foreach (var p in points) meanLat += p.geoReference.latitude;
            meanLat = meanLat / points.Count * Math.PI / 180.0;
            double cosLat = Math.Cos(meanLat), minX=double.MaxValue,maxX=double.MinValue,minY=double.MaxValue,maxY=double.MinValue;
            foreach (var p in points) { double x=p.geoReference.longitude*cosLat, y=p.geoReference.latitude; minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y); }
            double midX=(minX+maxX)*.5, midY=(minY+maxY)*.5;
            double metersPerDegreeLat=111132.0, metersPerDegreeLon=111320.0*cosLat;
            double spanX=(maxX-minX)*metersPerDegreeLon, spanZ=(maxY-minY)*metersPerDegreeLat;
            double crop=Math.Max(worldSizeKm*1000.0, Math.Max(spanX,spanZ)*1.08);
            // POIs outside the selected 4–6 km play crop remain in GIS data but are not forced into it.
            foreach (var p in points)
            {
                double x=(p.geoReference.longitude*cosLat-midX)*metersPerDegreeLon;
                double z=(p.geoReference.latitude-midY)*metersPerDegreeLat;
                if (Math.Abs(x)>crop*.5 || Math.Abs(z)>crop*.5) continue;
                var go=new GameObject("POI_"+p.id); go.transform.SetParent(transform,false);
                go.transform.localPosition=new Vector3((float)(x+crop*.5),0,(float)(z+crop*.5));
                anchors[p.id]=go.transform;
            }
            CreateTerrain((float)crop);
            CreateVillageHomes(points);\n            CreateRoads(points,cosLat,midX,midY,metersPerDegreeLon,metersPerDegreeLat,(float)crop);
            CreateLake("Jaisamand_Lake_Surface","jaisamand_lake",waterMaterial,new Vector2(220,170),(float)crop);
            CreateLake("Pichola_Lake_Surface","lake_pichola",waterMaterial,new Vector2(110,90),(float)crop);
            CreateLake("Fateh_Sagar_Surface","fateh_sagar",waterMaterial,new Vector2(90,65),(float)crop);
            Debug.Log("[MewarWorld] Built procedural terrain and "+anchors.Count+" in-crop GPS anchors. DEM/OSM road bake is still required for real terrain fidelity.",this);
            return true;
        }

        void CreateVillageHomes(List<MewarMapLocationData> points)\n        {\n            foreach(var p in points)\n            {\n                if(string.IsNullOrEmpty(p.interiorTemplate) || !p.interiorTemplate.StartsWith("MewariVillageHouse",StringComparison.Ordinal)) continue;\n                if(!anchors.TryGetValue(p.id,out var anchor)) continue;\n                for(int i=0;i<3;i++)\n                {\n                    var home=new GameObject("Mewari_House_"+p.id+"_"+i); home.transform.SetParent(anchor,false);\n                    float angle=i*Mathf.PI*2f/3f; home.transform.localPosition=new Vector3(Mathf.Cos(angle)*18f,0,Mathf.Sin(angle)*18f);\n                    var builder=home.AddComponent<MewariInteriorPrefabBuilder>(); builder.BuildHouse();\n                }\n            }\n        }\n\n        void CreateTerrain(float size)
        {
            var td=new TerrainData { heightmapResolution=heightmapResolution, size=new Vector3(size,terrainHeight,size) };\n#if UNITY_EDITOR\n            if (!Application.isPlaying)\n            {\n                if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Generated")) UnityEditor.AssetDatabase.CreateFolder("Assets","Generated");\n                const string terrainAsset="Assets/Generated/MewarTerrainData.asset";\n                if (UnityEditor.AssetDatabase.LoadAssetAtPath<TerrainData>(terrainAsset)) UnityEditor.AssetDatabase.DeleteAsset(terrainAsset);\n                UnityEditor.AssetDatabase.CreateAsset(td,terrainAsset); UnityEditor.AssetDatabase.SaveAssets();\n            }\n#endif
            int n=td.heightmapResolution; var h=new float[n,n];
            for(int z=0;z<n;z++) for(int x=0;x<n;x++)
            {
                float u=x/(float)(n-1), v=z/(float)(n-1);
                float broad=Mathf.PerlinNoise(u*3.2f+17.3f,v*3.2f+8.1f);
                float ridge=1f-Mathf.Abs(Mathf.PerlinNoise(u*8.5f+3f,v*8.5f+11f)*2f-1f);
                float foothill=Mathf.PerlinNoise(u*18f+4f,v*18f+21f);
                h[z,x]=Mathf.Clamp01(.12f+broad*.35f+ridge*.22f+foothill*.035f);
            }
            td.SetHeights(0,0,h);
            var terrain=Terrain.CreateTerrainGameObject(td); terrain.name="Aravalli_Procedural_Terrain";
            terrain.transform.SetParent(transform,false); terrain.transform.localPosition=Vector3.zero;
            var t=terrain.GetComponent<Terrain>(); t.drawInstanced=true; t.heightmapPixelError=12; t.basemapDistance=700; t.materialTemplate=terrainMaterial;
            t.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void CreateRoads(List<MewarMapLocationData> points,double cosLat,double midX,double midY,double mx,double mz,float size)
        {
            var sorted=new List<MewarMapLocationData>(points);
            sorted.Sort((a,b)=>string.CompareOrdinal(a.id,b.id));
            for(int i=0;i<sorted.Count-1;i++)
            {
                var a=WorldPoint(sorted[i],cosLat,midX,midY,mx,mz,size);
                var b=WorldPoint(sorted[i+1],cosLat,midX,midY,mx,mz,size);
                if(a.x<0||b.x<0) continue;
                var mid=(a+b)*.5f; mid.y+=Mathf.Min(18f,Vector3.Distance(a,b)*.035f);
                var samples=new Vector3[9];
                for(int s=0;s<samples.Length;s++){float t=s/(float)(samples.Length-1);samples[s]=Vector3.Lerp(Vector3.Lerp(a,mid,t),Vector3.Lerp(mid,b,t),t);samples[s].y=SampleGround(samples[s].x,samples[s].z,size)+.35f;}
                CreateRoadMesh("OSM_RoadSpline_Greybox_"+i,samples,roadWidth,roadMaterial);
            }
        }
        Vector3 WorldPoint(MewarMapLocationData p,double c,double x0,double y0,double mx,double mz,float size)
        {
            float x=(float)((p.geoReference.longitude*c-x0)*mx+size*.5);
            float z=(float)((p.geoReference.latitude-y0)*mz+size*.5);
            if(x<0||z<0||x>size||z>size)return new Vector3(-1,0,-1);
            return new Vector3(x,0,z);
        }
        float SampleGround(float x,float z,float size)
        { return terrainHeight*(.12f+Mathf.PerlinNoise(x/size*3.2f+17.3f,z/size*3.2f+8.1f)*.35f); }

        void CreateRoadMesh(string label,Vector3[] path,float width,Material mat)
        {
            var verts=new Vector3[path.Length*2]; var tris=new int[(path.Length-1)*6];
            for(int i=0;i<path.Length;i++){Vector3 d=(i==path.Length-1?path[i]-path[i-1]:path[i+1]-path[i]).normalized;Vector3 side=Vector3.Cross(Vector3.up,d)*width*.5f;verts[i*2]=path[i]-side;verts[i*2+1]=path[i]+side;}
            for(int i=0;i<path.Length-1;i++){int k=i*6,v=i*2;tris[k]=v;tris[k+1]=v+2;tris[k+2]=v+1;tris[k+3]=v+1;tris[k+4]=v+2;tris[k+5]=v+3;}
            var mesh=new Mesh{name=label};mesh.vertices=verts;mesh.triangles=tris;mesh.RecalculateNormals();
            var go=new GameObject(label);go.transform.SetParent(transform,false);var mf=go.AddComponent<MeshFilter>();mf.sharedMesh=mesh;var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=mat;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        void CreateLake(string label,string poiId,Material mat,Vector2 dimensions,float size)
        {
            if(!anchors.TryGetValue(poiId,out var anchor))return;
            var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=label;go.transform.SetParent(transform,false);go.transform.localPosition=anchor.localPosition+new Vector3(0,-1.5f,0);go.transform.localScale=new Vector3(dimensions.x*.5f,.15f,dimensions.y*.5f);
            var c=go.GetComponent<Collider>();if(c)Destroy(c);var r=go.GetComponent<Renderer>();if(mat)r.sharedMaterial=mat;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        void ClearGenerated(){anchors.Clear();for(int i=transform.childCount-1;i>=0;i--)DestroyImmediate(transform.GetChild(i).gameObject);}
    }
}