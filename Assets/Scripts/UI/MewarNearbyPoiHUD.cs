using System.Collections.Generic;
using Aaravali.Lite.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Aaravali.Lite.UI
{
    /// <summary>Shows the closest verified/approximate POI after the local player lands.</summary>
    [DisallowMultipleComponent]
    public sealed class MewarNearbyPoiHUD : MonoBehaviour
    {
        [SerializeField] MewarMapDataLoader mapLoader;
        [SerializeField] Transform player;
        [SerializeField] float updateInterval=.5f, visibleRadius=1800f;
        [SerializeField] bool waitUntilGrounded=true;
        TextMeshProUGUI label; float nextUpdate; bool landed;
        readonly List<MewarMapLocationData> points=new List<MewarMapLocationData>();
        void Awake()
        {
            if(!mapLoader)mapLoader=FindObjectOfType<MewarMapDataLoader>();
            if(mapLoader&&mapLoader.Data==null)mapLoader.Load();
            if(mapLoader)foreach(var p in mapLoader.Locations)if(p!=null&&p.geoReference!=null&&p.coordinateStatus!="unresolved")points.Add(p);
            if(!player){var p=GameObject.FindGameObjectWithTag("Player");if(p)player=p.transform;}
            BuildCanvas();
        }
        void BuildCanvas()
        {
            var canvasGo=new GameObject("Nearby_POI_HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform,false);var c=canvasGo.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=95;
            var scaler=canvasGo.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
            var go=new GameObject("Nearby_POI_Label",typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));go.transform.SetParent(canvasGo.transform,false);
            var rect=go.GetComponent<RectTransform>();rect.anchorMin=new Vector2(.5f,1);rect.anchorMax=new Vector2(.5f,1);rect.pivot=new Vector2(.5f,1);rect.anchoredPosition=new Vector2(0,-28);rect.sizeDelta=new Vector2(780,76);
            label=go.GetComponent<TextMeshProUGUI>();label.font=TMP_Settings.defaultFontAsset;label.fontSize=30;label.alignment=TextAlignmentOptions.Center;label.color=Color.white;label.text="स्थान खोजा जा रहा है • Finding nearby location";
        }
        void Update()
        {
            if(Time.unscaledTime<nextUpdate)return;nextUpdate=Time.unscaledTime+Mathf.Max(.2f,updateInterval);
            if(!player){var p=GameObject.FindGameObjectWithTag("Player");if(p)player=p.transform;}
            if(!player||points.Count==0)return;
            if(waitUntilGrounded&&!landed)
            {
                var cc=player.GetComponent<CharacterController>();landed=cc?cc.isGrounded:Physics.Raycast(player.position+Vector3.up*.2f,Vector3.down,2.5f);
                if(!landed)return;
            }
            MewarMapLocationData nearest=null;float best=float.MaxValue;
            foreach(var p in points){var anchor=FindAnchor(p.id);if(!anchor)continue;float d=(player.position-anchor.position).sqrMagnitude;if(d<best){best=d;nearest=p;}}
            if(nearest==null||best>visibleRadius*visibleRadius){label.text="मेवाड़ • MEWAR";return;}
            string approx=nearest.coordinateStatus=="approximate"?"≈ ":"";
            label.text=approx+nearest.nameHi+"  /  "+nearest.nameEn;
        }
        Transform FindAnchor(string id)
        {
            var roots=FindObjectsOfType<MewarWorldGenerator>();foreach(var g in roots)if(g.Anchors.TryGetValue(id,out var t))return t;
            return null;
        }
    }
}