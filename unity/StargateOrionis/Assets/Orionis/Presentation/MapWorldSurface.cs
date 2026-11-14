using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using Orionis.Application;
using Orionis.Domain;
using Orionis.Presentation.Structure;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
namespace Orionis.Presentation
{
    // One real 3D scene/camera per visible map. UI anchors use this same camera.
    [DefaultExecutionOrder(1100)]
    public sealed class MapWorldSurface : MonoBehaviour
    {
        public const float Cell=4;
        private static int nextScene;
        public Camera Camera {get;private set;}
        [field:SerializeField] public Transform World {get;private set;}
        [SerializeField] private RenderTexture texture;private RawImage image;private RectTransform viewport;private Transform structureRoot;
        [SerializeField] private List<Material> materials=new List<Material>();
        [SerializeField] private List<Mesh> meshes=new List<Mesh>();
        private readonly List<(Transform node,Vector3 closed,Vector3 slide,string id)> doors=new List<(Transform,Vector3,Vector3,string)>();
        private readonly Dictionary<string,float> amounts=new Dictionary<string,float>();private RoomStructureModel model;
        public Vector3 Position(Vector2 point,float height=0)=>World.position+new Vector3(point.x*Cell,height,-point.y*Cell);
        public Vector2 Project(Vector2 point,float height=0){var p=Camera.WorldToViewportPoint(Position(point,height));return new Vector2((p.x-.5f)*viewport.rect.width,(p.y-.5f)*viewport.rect.height);}
        public Vector2 Direction(Vector2 delta){var origin=Project(Vector2.zero);return Project(delta)-origin;}
        public void Initialize(RectTransform target)
        {
            viewport=target;image=gameObject.AddComponent<RawImage>();image.raycastTarget=false;
            World=new GameObject("Map 3D world").transform;World.position=new Vector3(5000+(nextScene++%64)*500,0,5000);World.gameObject.layer=31;
            var go=new GameObject("Map 3D camera",typeof(Camera));go.transform.SetParent(World,false);Camera=go.GetComponent<Camera>();Camera.enabled=false;Camera.orthographic=true;Camera.nearClipPlane=.1f;Camera.farClipPlane=500;Camera.clearFlags=CameraClearFlags.SolidColor;Camera.backgroundColor=new Color(.035f,.055f,.07f);Camera.cullingMask=1<<31;Camera.allowHDR=false;Camera.allowMSAA=false;
            var catalog=Resources.Load<OffworldCharacterCatalog>("OffworldCharacters/catalog");Camera.GetUniversalAdditionalCameraData().SetRenderer(catalog?.rendererIndex??0);
            var light=new GameObject("Map key light",typeof(Light));light.transform.SetParent(World,false);light.transform.rotation=Quaternion.Euler(55,-35,0);var key=light.GetComponent<Light>();key.type=LightType.Directional;key.intensity=1.15f;key.cullingMask=1<<31;
        }
        public void View(Vector2 center,float pixelsPerCell,float pitch,float yaw)
        {
            if(viewport.rect.height<=0)return;int width=Mathf.Clamp(Mathf.RoundToInt(viewport.rect.width),64,2048),height=Mathf.Clamp(Mathf.RoundToInt(viewport.rect.height),64,1536);
            if(texture==null||texture.width!=width||texture.height!=height){if(texture!=null){texture.Release();Destroy(texture);}texture=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32){name="Shared 3D map render",antiAliasing=1};texture.Create();Camera.targetTexture=texture;image.texture=texture;}
            Camera.aspect=viewport.rect.width/viewport.rect.height;Camera.orthographicSize=viewport.rect.height*Cell/(pixelsPerCell*2);
            var rotation=Quaternion.Euler(90-Mathf.Clamp(pitch,0,60),-yaw,0);Camera.transform.rotation=rotation;Camera.transform.position=Position(center)-rotation*Vector3.forward*180;
        }
        private Material Material(Color color,bool emission=false)
        {var found=materials.FirstOrDefault(m=>m.color==color&&m.IsKeywordEnabled("_EMISSION")==emission);if(found!=null)return found;var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.color=color;m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.15f);if(emission){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*1.8f);}materials.Add(m);return m;}
        private GameObject Box(string name,Vector3 position,Vector3 size,Quaternion rotation,Material material)
        {var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;Destroy(go.GetComponent<Collider>());go.transform.SetParent(World,false);go.transform.localPosition=position;go.transform.localRotation=rotation;go.transform.localScale=size;go.layer=31;go.GetComponent<Renderer>().sharedMaterial=material;return go;}
        public void Structure(RoomStructureModel source,bool halfCells=false)
        {
            if(structureRoot!=null){structureRoot.gameObject.SetActive(false);Destroy(structureRoot.gameObject);}doors.Clear();amounts.Clear();foreach(var old in meshes)Destroy(old);meshes.Clear();structureRoot=new GameObject("3D structural shell").transform;structureRoot.SetParent(World,false);
            model=source;var primitive=GameObject.CreatePrimitive(PrimitiveType.Cube);var cube=primitive.GetComponent<MeshFilter>().sharedMesh;Destroy(primitive);
            var groups=new Dictionary<Material,List<CombineInstance>>();
            foreach(var b in model.Boxes){var p=b.Position;var size=b.Size;var slide=b.Slide;if(halfCells){p=new Vector3(p.x*.5f,p.y,p.z*.5f);size=new Vector3(size.x*.5f,size.y,size.z*.5f);slide=new Vector3(slide.x*.5f,slide.y,slide.z*.5f);}var mat=Material(b.Color,b.Emissive);
                if(b.DoorId!=null){var go=Box(b.Role+" "+b.DoorId,p,size,b.Rotation,mat);go.transform.SetParent(structureRoot,false);doors.Add((go.transform,p,slide,b.DoorId));amounts[b.DoorId]=model.DoorOpen.TryGetValue(b.DoorId,out bool open)&&open?1:0;continue;}
                if(!groups.TryGetValue(mat,out var list))groups[mat]=list=new List<CombineInstance>();list.Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(p,b.Rotation,size)});
            }
            foreach(var g in groups){var mesh=new Mesh{name="3D structural modules",indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(g.Value.ToArray(),true,true);meshes.Add(mesh);var go=new GameObject("3D wall/CT mesh",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(structureRoot,false);go.layer=31;go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=g.Key;}
        }
        public void Floor(Vector2 point,Vector2 size,Color color,float height=0)=>Box("3D floor",new Vector3(point.x*Cell,-.06f+height,-point.y*Cell),new Vector3(size.x*Cell,.1f,size.y*Cell),Quaternion.identity,Material(color));
        public void ObjectMarker(Vector2 point,string art=null,string subject=null,CampaignState state=null,JObject marker=null)
        {
            var catalog=Resources.Load<GameMapArt>("GameMapArt/catalog");var keyed=marker??(state==null?null:KeyedMissionLocations.Find(state,subject));if(keyed!=null){point=KeyedMissionLocations.Point(state,keyed);art=KeyedMissionLocations.Art(state,keyed,catalog);}art=catalog?.ObjectArt(subject,art)??art;
            var prefab=catalog?.Find(art);
            if(prefab!=null){var prop=Instantiate(prefab,World,false);Orionis.PropArt.PropPaint.Apply(prop,art);GameGateVisualBinding.Bind(prop,art,state);prop.name="Mission object art "+art;prop.transform.position=Position(point);var renderers=prop.GetComponentsInChildren<Renderer>();
                if(renderers.Length>0){var bounds=renderers[0].bounds;foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);var size=keyed==null?new Vector2(.44f,.32f):KeyedMissionLocations.Size(state,keyed);prop.transform.localScale*=Mathf.Min(1,Cell*size.x/Mathf.Max(.01f,bounds.size.x),Cell*size.y/Mathf.Max(.01f,bounds.size.z));if(keyed!=null)prop.transform.localRotation=Quaternion.Euler(0,(float)keyed["facing"],0);prop.transform.position+=Vector3.up*(-renderers.Min(r=>r.bounds.min.y));}
                foreach(var c in prop.GetComponentsInChildren<Collider>())c.enabled=false;foreach(var t in prop.GetComponentsInChildren<Transform>(true))t.gameObject.layer=31;return;}
            // Small neutral equipment marker for props without a promoted model.
            Box("Field equipment",new Vector3(point.x*Cell,.22f,-point.y*Cell),new Vector3(.55f,.38f,.40f),Quaternion.identity,Material(new Color(.30f,.39f,.43f)));
            Box("Equipment lid",new Vector3(point.x*Cell,.44f,-point.y*Cell),new Vector3(.61f,.08f,.46f),Quaternion.identity,Material(new Color(.55f,.64f,.67f)));
            Box("Equipment latch",new Vector3(point.x*Cell,.28f,-point.y*Cell+.22f),new Vector3(.10f,.15f,.04f),Quaternion.identity,Material(new Color(.85f,.73f,.32f)));
        }
        private void YardGround(GameMapArt catalog,Vector2[] cells)
        {
            float minX=cells.Min(p=>p.x),maxX=cells.Max(p=>p.x),minY=cells.Min(p=>p.y),maxY=cells.Max(p=>p.y);
            int index=0;
            foreach(var cell in cells){
                int seed=Mathf.Abs(Mathf.RoundToInt(cell.x*17+cell.y*31));
                Floor(cell,Vector2.one,new Color(.20f,.26f,.19f)*(1+(seed%5-2)*.035f),.015f);
                bool edge=cell.x==minX||cell.x==maxX||cell.y==minY||cell.y==maxY;
                if(!edge)continue;
                var point=cell+new Vector2(cell.x==minX?-.27f:cell.x==maxX?.27f:0,cell.y==minY?-.27f:cell.y==maxY?.27f:0);
                var prefab=index++%3==0?catalog.yardRocks:catalog.yardGrass;if(!prefab)continue;
                var prop=Instantiate(prefab,World,false);prop.name="Prototype yard ground "+prefab.name;prop.transform.position=Position(point,.015f);prop.transform.rotation=Quaternion.Euler(0,seed%360,0);
                var renderers=prop.GetComponentsInChildren<Renderer>();if(renderers.Length==0){Destroy(prop);continue;}
                var bounds=renderers[0].bounds;foreach(var renderer in renderers.Skip(1))bounds.Encapsulate(renderer.bounds);
                prop.transform.localScale*=Mathf.Min(1,Cell*.32f/Mathf.Max(.01f,bounds.size.x),Cell*.32f/Mathf.Max(.01f,bounds.size.z));
                prop.transform.position+=Vector3.up*(.015f-renderers.Min(r=>r.bounds.min.y));
                foreach(var renderer in renderers)renderer.sharedMaterials=renderer.sharedMaterials.Select(source=>{
                    var material=new Material(Shader.Find("Universal Render Pipeline/Lit"));materials.Add(material);
                    if(source){var map=source.HasProperty("_BaseMap")?source.GetTexture("_BaseMap"):source.HasProperty("_MainTex")?source.GetTexture("_MainTex"):null;if(map)material.SetTexture("_BaseMap",map);material.SetColor("_BaseColor",source.HasProperty("_BaseColor")?source.GetColor("_BaseColor"):source.HasProperty("_Color")?source.GetColor("_Color"):Color.white);}
                    material.SetFloat("_Smoothness",.05f);return material;
                }).ToArray();
                foreach(var collider in prop.GetComponentsInChildren<Collider>())collider.enabled=false;foreach(var node in prop.GetComponentsInChildren<Transform>(true))node.gameObject.layer=31;
            }
        }
        public void Furnish(string target,bool mission,Vector2[] cells,CampaignState state=null)
        {
            var catalog=Resources.Load<GameMapArt>("GameMapArt/catalog");if(catalog==null||cells.Length==0)return;if(!PresentationArt.RoomArtEnabled)return;var choices=catalog.Choices(target,mission);var center=cells.Aggregate(Vector2.zero,(a,b)=>a+b)/cells.Length;
            if(mission&&(target=="stage-gate-yard"||target=="stage-outer-yard"))YardGround(catalog,cells);
            if(state!=null&&KeyedMissionLocations.HasStage(state,target)){
                var actorCatalog=Resources.Load<OffworldCharacterCatalog>("OffworldCharacters/catalog");
                foreach(var marker in KeyedMissionLocations.Furniture(state,target))
                {
                    string subject=(string)marker["instanceId"];
                    var placement=actorCatalog?.sceneActors.FirstOrDefault(actor=>actor.id==subject&&actor.stage==target);
                    // Beds stay in the room when their patient leaves. Props
                    // tied to hidden or collected objects follow object visibility.
                    bool personFurniture=!string.IsNullOrWhiteSpace(placement?.profile);
                    if(subject!=null&&!personFurniture&&!OffworldSceneActors.IsVisible(state,target,subject,placement))continue;
                    ObjectMarker(KeyedMissionLocations.Point(state,marker),KeyedMissionLocations.Art(state,marker,catalog),subject,state,marker);
                }
                return;
            }
            if(catalog.Science(target,mission).Length>0){FurnishScience(catalog,choices,cells,center);return;}
            for(int i=0;i<choices.Length;i++){
                var prefab=catalog.Find(choices[i]);if(prefab==null)continue;var instance=Instantiate(prefab,World,false);Orionis.PropArt.PropPaint.Apply(instance,choices[i]);GameGateVisualBinding.Bind(instance,choices[i],state);instance.name="Map art "+choices[i];var anchor=cells.OrderBy(p=>(p-center).sqrMagnitude).ElementAt(Mathf.Min(i,cells.Length-1));instance.transform.position=Position(choices.Length==1?center:anchor);
                bool storageArt=choices[i].StartsWith("cargo-")||choices[i].StartsWith("storage-rack");
                if(storageArt){anchor=cells.OrderByDescending(p=>(p-center).sqrMagnitude).ThenBy(p=>p.x).First();instance.transform.position=Position(anchor+new Vector2(.12f,.12f));}
                // Fit each decorative choice inside the actual footprint; source scale stays intact.
                var bounds=new Bounds(instance.transform.position,Vector3.zero);foreach(var r in instance.GetComponentsInChildren<Renderer>())bounds.Encapsulate(r.bounds);float width=(cells.Max(p=>p.x)-cells.Min(p=>p.x)+1)*Cell,depth=(cells.Max(p=>p.y)-cells.Min(p=>p.y)+1)*Cell;float fit=choices[i]==catalog.gate?GameMapArt.GateScale:Mathf.Min(1,width*.78f/Mathf.Max(.01f,bounds.size.x),depth*.72f/Mathf.Max(.01f,bounds.size.z));instance.transform.localScale*=fit;
                if(storageArt)instance.transform.localScale*=Mathf.Min(1,Cell*.55f/Mathf.Max(.01f,bounds.size.x*fit),Cell*.55f/Mathf.Max(.01f,bounds.size.z*fit));
                // Keep the centered caption clear while retaining measured
                // clearance inside the footprint. This is decorative placement.
                if(choices.Length==1&&!storageArt)instance.transform.localPosition+=Vector3.forward*Mathf.Min(.2f*Cell,Mathf.Max(0,depth-bounds.size.z*fit)*.35f);
                foreach(var collider in instance.GetComponentsInChildren<Collider>())collider.enabled=false;foreach(var t in instance.GetComponentsInChildren<Transform>(true))t.gameObject.layer=31;
            }
        }
        private void FurnishScience(GameMapArt catalog,string[] choices,Vector2[] cells,Vector2 center)
        {
            // Decorative selections occupy distinct real floor cells. Small rooms
            // show the selected science model before older generic furnishings;
            // every alternative remains available in the catalog.
            var anchors=cells.Distinct().OrderBy(p=>(p-center).sqrMagnitude).ThenBy(p=>p.y).ThenBy(p=>p.x).ToArray();
            int slot=0;foreach(var id in choices){var prefab=catalog.Find(id);if(prefab==null)continue;if(slot==anchors.Length)break;
                var prop=Instantiate(prefab,World,false);Orionis.PropArt.PropPaint.Apply(prop,id);prop.name="Map art "+id;prop.transform.position=Position(anchors[slot++]);var renderers=prop.GetComponentsInChildren<Renderer>();
                if(renderers.Length>0){var bounds=renderers[0].bounds;foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);prop.transform.localScale*=Mathf.Min(1,Cell*.72f/Mathf.Max(.01f,bounds.size.x),Cell*.72f/Mathf.Max(.01f,bounds.size.z));
                    bounds=renderers[0].bounds;foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);prop.transform.position+=new Vector3(prop.transform.position.x-bounds.center.x,-bounds.min.y,prop.transform.position.z-bounds.center.z);}
                foreach(var collider in prop.GetComponentsInChildren<Collider>())collider.enabled=false;foreach(var node in prop.GetComponentsInChildren<Transform>(true))node.gameObject.layer=31;
            }
        }
        private void LateUpdate(){if(Camera==null||texture==null)return;foreach(var door in doors){float goal=model.DoorOpen.TryGetValue(door.id,out bool open)&&open?1:0;amounts[door.id]=Mathf.MoveTowards(amounts[door.id],goal,Time.unscaledDeltaTime*2);door.node.localPosition=door.closed+door.slide*amounts[door.id];}RenderPipeline.SubmitRenderRequest(Camera,new UniversalRenderPipeline.SingleCameraRequest{destination=texture});}
        private void OnDestroy(){if(World!=null)Destroy(World.gameObject);if(texture!=null){texture.Release();Destroy(texture);}foreach(var m in materials)Destroy(m);foreach(var m in meshes)Destroy(m);}
        private void OnDisable(){if(World!=null)World.gameObject.SetActive(false);}
        private void OnEnable(){if(World!=null)World.gameObject.SetActive(true);}
    }
    public sealed class MapWorldAnchor : MonoBehaviour
    {
        public MapWorldSurface Surface;public Vector2 Point;public float Height;private void LateUpdate(){if(Surface!=null)((RectTransform)transform).anchoredPosition=Surface.Project(Point,Height);}
    }
}
