using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    public enum AaravaliCharacterGender : byte { Male, Female }
    public enum AaravaliAttireSet : byte { BhilMeenaTraditional, MewariRajasthaniTraditional, ModernTactical }

    /// <summary>Modular Humanoid avatar/attire slots. Art is supplied through licensed FBX/prefab assets.</summary>
    [DisallowMultipleComponent]
    public sealed class CharacterAttireManager : MonoBehaviour
    {
        [SerializeField] Animator targetAnimator;
        [SerializeField] GameObject maleBody, femaleBody;
        [SerializeField] GameObject bhilMeenaAttire, mewariAttire, tacticalAttire;
        [SerializeField] Avatar maleAvatar, femaleAvatar;
        [SerializeField] AaravaliCharacterGender gender;
        [SerializeField] AaravaliAttireSet attire;
        public AaravaliCharacterGender Gender => gender;
        public AaravaliAttireSet Attire => attire;
        public void Apply(AaravaliCharacterGender newGender, AaravaliAttireSet newAttire)
        {
            gender = newGender; attire = newAttire;
            if (maleBody) maleBody.SetActive(gender == AaravaliCharacterGender.Male);
            if (femaleBody) femaleBody.SetActive(gender == AaravaliCharacterGender.Female);
            if (bhilMeenaAttire) bhilMeenaAttire.SetActive(attire == AaravaliAttireSet.BhilMeenaTraditional);
            if (mewariAttire) mewariAttire.SetActive(attire == AaravaliAttireSet.MewariRajasthaniTraditional);
            if (tacticalAttire) tacticalAttire.SetActive(attire == AaravaliAttireSet.ModernTactical);
            if (targetAnimator && (maleAvatar || femaleAvatar))
                targetAnimator.avatar = gender == AaravaliCharacterGender.Male ? maleAvatar : femaleAvatar;
        }
        public void SetHumanoidRig(Animator animator, Avatar avatar)
        {
            if (!animator || !avatar || !avatar.isValid || !avatar.isHuman) return;
            targetAnimator = animator; targetAnimator.avatar = avatar;
        }
    }

    public enum AaravaliLanguage : byte { Hindi, English, MewariBhili }

    /// <summary>Compact local dictionary; fallback is English when a key is not translated.</summary>
    public static class AaravaliLocalization
    {
        static AaravaliLanguage language = AaravaliLanguage.Hindi;
        static readonly Dictionary<string,string[]> words = new Dictionary<string,string[]>
        {
            {"menu.play",new[]{"खेलें","PLAY","खेलो"}},
            {"menu.settings",new[]{"सेटिंग","SETTINGS","सेटिंग"}},
            {"menu.exit",new[]{"बाहर जाएँ","EXIT","बाहर"}},
            {"lobby.waiting",new[]{"खिलाड़ियों की प्रतीक्षा","WAITING FOR PLAYERS","खिलाड़ी आवे री बाट"}},
            {"hud.health",new[]{"स्वास्थ्य","HEALTH","सेहत"}},
            {"hud.armor",new[]{"कवच","ARMOR","कवच"}},
            {"hud.ammo",new[]{"गोली","AMMO","गोळी"}},
            {"hud.zone",new[]{"पवित्र क्षेत्र","SACRED ZONE","पवितर घेरो"}},
            {"hud.parachute",new[]{"पैराशूट खोलें","OPEN PARACHUTE","पैराशूट खोलो"}},
            {"victory.title",new[]{"पवित्र धरती के रक्षक","GUARDIANS OF THE SACRED SOIL","धरती रा रखवाळा"}},
            {"poi.bovas",new[]{"बोवस","BOVAS","बोवस"}},
            {"poi.sarsiya",new[]{"सर्सीया","SARSIYA","सर्सीया"}},
            {"poi.gamri",new[]{"गामड़ी","GAMRI","गामड़ी"}},
            {"poi.peeladar",new[]{"पीळादर","PEELADAR","पीळादर"}},
            {"poi.jaisamand",new[]{"जयसमंद","JAISAMAND","जयसमंद"}},
            {"poi.chawand",new[]{"चावंड","CHAWAND","चावंड"}},
            {"poi.udaipur",new[]{"उदयपुर","UDAIPUR","उदयपुर"}},
            {"poi.kumbhalgarh",new[]{"कुंभलगढ़","KUMBHALGARH","कुंभलगढ़"}},
            {"poi.chittorgarh",new[]{"चित्तौड़गढ़","CHITTORGARH","चित्तौड़गढ़"}}
        };
        public static AaravaliLanguage Language { get=>language; set=>language=value; }
        public static string Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            if (!words.TryGetValue(key,out var values)) return key;
            int index = Mathf.Clamp((int)language,0,values.Length-1);
            return string.IsNullOrEmpty(values[index]) ? values[1] : values[index];
        }
    }

    /// <summary>Scene-local pooled SFX hooks. Audio clips are assigned in Inspector.</summary>
    [DisallowMultipleComponent]
    public sealed class AaravaliAudioManager : MonoBehaviour
    {
        public static AaravaliAudioManager Instance { get; private set; }
        [SerializeField] AudioClip footsteps, gunshot, bowRelease, vehicle, boat, forestAmbience;
        [SerializeField,Range(0,1)] float sfxVolume=.8f, ambienceVolume=.35f;
        AudioSource[] sources; int cursor; AudioSource ambience;
        void Awake()
        {
            if (Instance && Instance!=this) { Destroy(gameObject); return; }
            Instance=this; sources=new AudioSource[8];
            for(int i=0;i<sources.Length;i++){sources[i]=gameObject.AddComponent<AudioSource>();sources[i].playOnAwake=false; sources[i].spatialBlend=1f;}
            if(forestAmbience){ambience=gameObject.AddComponent<AudioSource>();ambience.clip=forestAmbience;ambience.loop=true;ambience.volume=ambienceVolume;ambience.spatialBlend=0f;ambience.Play();}
        }
        public void PlayFootstep(Vector3 p)=>Play(footsteps,p);
        public void PlayGunshot(Vector3 p)=>Play(gunshot,p);
        public void PlayBowRelease(Vector3 p)=>Play(bowRelease,p);
        public void PlayVehicle(Vector3 p)=>Play(vehicle,p);
        public void PlayBoat(Vector3 p)=>Play(boat,p);
        void Play(AudioClip clip,Vector3 p){if(!clip||sources==null)return;var a=sources[cursor++%sources.Length];a.transform.position=p;a.volume=sfxVolume;a.PlayOneShot(clip);}
        void OnDestroy(){if(Instance==this)Instance=null;}
    }

    public enum AaravaliQualityPreset : byte { Lite2GB, Balanced3GB, High4GBPlus }

    public static class AaravaliQualityPresets
    {
        public static void Apply(AaravaliQualityPreset preset)
        {
            QualitySettings.vSyncCount=0; QualitySettings.antiAliasing=0; QualitySettings.anisotropicFiltering=AnisotropicFiltering.Disable;
            QualitySettings.pixelLightCount=1; QualitySettings.realtimeReflectionProbes=false; QualitySettings.softParticles=false;
            switch(preset)
            {
                case AaravaliQualityPreset.Lite2GB:
                    Application.targetFrameRate=30; QualitySettings.shadowDistance=18f; QualitySettings.shadowResolution=ShadowResolution.Low;
                    QualitySettings.shadowCascades=0; QualitySettings.lodBias=.55f; QualitySettings.maximumLODLevel=1; break;
                case AaravaliQualityPreset.Balanced3GB:
                    Application.targetFrameRate=40; QualitySettings.shadowDistance=24f; QualitySettings.shadowResolution=ShadowResolution.Low;
                    QualitySettings.shadowCascades=0; QualitySettings.lodBias=.7f; QualitySettings.maximumLODLevel=1; break;
                default:
                    Application.targetFrameRate=60; QualitySettings.shadowDistance=35f; QualitySettings.shadowResolution=ShadowResolution.Medium;
                    QualitySettings.shadowCascades=1; QualitySettings.lodBias=.9f; QualitySettings.maximumLODLevel=0; break;
            }
        }
    }

    /// <summary>Simple bounded GameObject pool for local projectile, impact and cosmetic effects.</summary>
    [DisallowMultipleComponent]
    public sealed class AaravaliObjectPoolRegistry : MonoBehaviour
    {
        [Serializable] public sealed class PoolDefinition { public string key; public GameObject prefab; [Min(0)] public int prewarm=8; [Min(1)] public int maximum=48; }
        [SerializeField] PoolDefinition[] definitions;
        readonly Dictionary<string,Queue<GameObject>> pools=new Dictionary<string,Queue<GameObject>>();
        readonly Dictionary<string,int> created=new Dictionary<string,int>();
        void Awake(){if(definitions==null)return;foreach(var d in definitions)if(d!=null&&!string.IsNullOrEmpty(d.key)&&d.prefab)Prewarm(d);}
        void Prewarm(PoolDefinition d){if(!pools.ContainsKey(d.key)){pools[d.key]=new Queue<GameObject>();created[d.key]=0;}for(int i=0;i<Mathf.Min(d.prewarm,d.maximum);i++)Create(d);}
        GameObject Create(PoolDefinition d){var go=Instantiate(d.prefab,transform);go.SetActive(false);created[d.key]++;return go;}
        public GameObject Get(string key,Vector3 position,Quaternion rotation)
        {
            if(!pools.TryGetValue(key,out var q))return null;
            GameObject go=q.Count>0?q.Dequeue():null;
            if(!go){PoolDefinition d=Array.Find(definitions,x=>x!=null&&x.key==key);if(d==null||created[key]>=d.maximum)return null;go=Create(d);}
            go.transform.SetPositionAndRotation(position,rotation);go.SetActive(true);return go;
        }
        public void Release(string key,GameObject go)
        {
            if(!go||!pools.TryGetValue(key,out var q))return;
            go.SetActive(false);go.transform.SetParent(transform,false);q.Enqueue(go);
        }
    }
}
