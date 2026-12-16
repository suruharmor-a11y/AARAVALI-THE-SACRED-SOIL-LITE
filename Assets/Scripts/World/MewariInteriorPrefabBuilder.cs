using System.Collections.Generic;
using UnityEngine;

namespace Aaravali.Lite.World
{
    /// <summary>Procedural, fictional Mewari gameplay house greybox. Uses primitive meshes and shared materials; replace with authored atlased PBR art.</summary>
    [DisallowMultipleComponent]
    public sealed class MewariInteriorPrefabBuilder : MonoBehaviour
    {
        [SerializeField] Material mudMaterial, stoneMaterial, roofMaterial, woodMaterial, plasterMaterial, metalMaterial, signMaterial;
        [SerializeField] bool buildOnStart;
        [SerializeField] bool buildInterior = true;
        [SerializeField,Range(4,14)] int lootPoints = 7;
        readonly List<Renderer> renderers=new List<Renderer>();
        public void BuildHouse()
        {
            for(int i=transform.childCount-1;i>=0;i--) DestroyImmediate(transform.GetChild(i).gameObject);
            renderers.Clear();
            var root=new GameObject("Mewari_House_Exterior");root.transform.SetParent(transform,false);
            // Compact 8 x 7 m footprint. Walls, courtyard, padva and keluposh roof.
            Box(root.transform,"Mud_Stone_Wall_Back",new Vector3(0,1.5f,3.3f),new Vector3(8,3,0.35f),mudMaterial);
            Box(root.transform,"Mud_Stone_Wall_Left",new Vector3(-3.8f,1.5f,0),new Vector3(.35f,3,6.6f),mudMaterial);
            Box(root.transform,"Mud_Stone_Wall_Right",new Vector3(3.8f,1.5f,0),new Vector3(.35f,3,6.6f),mudMaterial);
            Box(root.transform,"Front_Padva_Wall_Left",new Vector3(-2.3f,1.5f,-3.3f),new Vector3(3,3,.35f),mudMaterial);
            Box(root.transform,"Front_Padva_Wall_Right",new Vector3(2.3f,1.5f,-3.3f),new Vector3(3,3,.35f),mudMaterial);
            Box(root.transform,"Stone_Floor",new Vector3(0,-.12f,0),new Vector3(8,.2f,7),stoneMaterial);
            Box(root.transform,"Keluposh_Roof",new Vector3(0,3.25f,0),new Vector3(8.5f,.28f,7.4f),roofMaterial);
            // Angan, two rooms, chulha and padva.
            if(buildInterior)
            {
                Box(root.transform,"Angan_Courtyard_Floor",new Vector3(0,.015f,-.4f),new Vector3(3.3f,.06f,3.0f),plasterMaterial);
                Box(root.transform,"Room_Divider",new Vector3(0,1.4f,1.5f),new Vector3(.18f,2.8f,3.4f),mudMaterial);
                Box(root.transform,"Store_Room_Floor",new Vector3(-1.9f,.02f,1.5f),new Vector3(3.5f,.08f,3.3f),stoneMaterial);
                Box(root.transform,"Sleeping_Room_Floor",new Vector3(1.9f,.02f,1.5f),new Vector3(3.5f,.08f,3.3f),stoneMaterial);
                Box(root.transform,"Padva_Bench",new Vector3(0,.45f,-2.6f),new Vector3(3.1f,.5f,.65f),woodMaterial);
                Box(root.transform,"Chulha_Clay_Stove",new Vector3(-2.65f,.35f,-.6f),new Vector3(.9f,.7f,.8f),mudMaterial);
                Box(root.transform,"Chulha_Cooktop",new Vector3(-2.65f,.72f,-.6f),new Vector3(1f,.1f,.9f),stoneMaterial);
                for(int w=0;w<4;w++) Box(root.transform,"Window_Shutter_"+w,new Vector3((w%2==0?-3.82f:3.82f),1.8f,(w<2?-.8f:2.2f)),new Vector3(.12f,.9f,.85f),woodMaterial);
                // Roof access ladder with repeated timber rungs.
                for(int rung=0;rung<7;rung++) Box(root.transform,"Roof_Ladder_Rung_"+rung,new Vector3(2.8f,.35f+rung*.38f,-1.2f+rung*.12f),new Vector3(.95f,.09f,.12f),woodMaterial);
            }
            // Stone boundary wall, field edge and handpump.
            for(int i=0;i<4;i++) Box(root.transform,"Stone_Boundary_"+i,new Vector3(i<2?(i==0?-5f:5f):0,.65f,i<2?0:(i==2?-4.5f:4.5f)),i<2?new Vector3(.3f,1.3f,10):new Vector3(10,1.3f,.3f),stoneMaterial);
            Cylinder(root.transform,"Handpump_Base",new Vector3(-5.7f,.35f,-2.5f),.18f,.7f,metalMaterial);
            Cylinder(root.transform,"Handpump_Column",new Vector3(-5.7f,1.05f,-2.5f),.055f,.75f,metalMaterial);
            Box(root.transform,"Handpump_Handle",new Vector3(-5.35f,1.38f,-2.5f),new Vector3(.8f,.07f,.08f),metalMaterial);
            Sign(root.transform,"Milestone_Bilingual","बोवस  •  BOVAS\nग्राम मार्ग  •  VILLAGE ROAD",new Vector3(0,1.45f,-6.1f));
            // Loot anchors only; gameplay server decides actual item, ownership and respawn.
            int count=Mathf.Clamp(lootPoints,4,14);
            for(int i=0;i<count;i++){float a=i*Mathf.PI*2/count;var p=new Vector3(Mathf.Cos(a)*2.7f,.35f,Mathf.Sin(a)*2.2f);var marker=new GameObject("Loot_Spawn_Anchor_"+i);marker.transform.SetParent(root.transform,false);marker.transform.localPosition=p;marker.tag="Untagged";}
            foreach(var r in renderers){r.sharedMaterial.enableInstancing=true;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
        }
        void Start(){if(buildOnStart)BuildHouse();}
        GameObject Box(Transform p,string n,Vector3 pos,Vector3 scale,Material m){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.SetParent(p,false);g.transform.localPosition=pos;g.transform.localScale=scale;SetMat(g,m);return g;}
        GameObject Cylinder(Transform p,string n,Vector3 pos,float radius,float height,Material m){var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder);g.name=n;g.transform.SetParent(p,false);g.transform.localPosition=pos;g.transform.localScale=new Vector3(radius*2,height*.5f,radius*2);SetMat(g,m);return g;}
        void Sign(Transform p,string n,string label,Vector3 pos)
        {
            var board=Box(p,n+"_Board",pos,new Vector3(2.5f,1.1f,.12f),signMaterial);
            var textGo=new GameObject(n+"_Text");textGo.transform.SetParent(board.transform,false);textGo.transform.localPosition=new Vector3(0,0,-.53f);
            var tm=textGo.AddComponent<TMPro.TextMeshPro>();tm.text=label;tm.fontSize=.22f;tm.alignment=TMPro.TextAlignmentOptions.Center;tm.color=Color.white;
        }
        void SetMat(GameObject g,Material m){var r=g.GetComponent<Renderer>();if(m)r.sharedMaterial=m;renderers.Add(r);}
    }
}