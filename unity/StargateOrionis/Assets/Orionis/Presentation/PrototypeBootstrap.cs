using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Orionis.Application;
using Orionis.Domain;
using Orionis.Infrastructure;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Orionis.Presentation
{
    public sealed partial class PrototypeBootstrap : MonoBehaviour
    {
        [SerializeField] private TextAsset snapshot;
        private ICampaignSaveStore saveStore;
        [SerializeField] private GameObject canvasRoot;
        private CampaignClockController clockController;
        private bool showDebug = UnityEngine.Application.isEditor;
        private bool showMission;
        private CampaignDebugTrace debugTrace;
        private bool showOperations;
        private bool showCargo;
        private string cargoRoomId;
        private bool showPlanning;
        private bool showManifest;
        private string readyRoomId;
        private string equipmentRoomId;
        public CampaignSession Session { get; private set; }
        public void OpenReceiving()
        {
            readyRoomId=null;equipmentRoomId=null;showMission=false;showPlanning=false;showOperations=false;showCargo=true;
            cargoRoomId=Session.State.Base.Rooms.First(r=>r.Definition.Id=="receiving").Id;
            BuildView("Recovered cargo / Receiving queue");
        }
        public void Configure(TextAsset value, ICampaignSaveStore saves = null, bool? debugControls = null) { snapshot = value; saveStore = saves; if (debugControls.HasValue) showDebug = debugControls.Value; }
        private void Start()
        {
            try
            {
                if (snapshot == null) throw new InvalidOperationException("Bootstrap snapshot is missing. Use Orionis > Rebuild Bootstrap Scene.");
                var data = BootstrapReader.Read(snapshot.text);
                EnsureSaveStore();
                // Fixed technical seed while no gameplay RNG consumer exists; never reroll on load.
                Session = new CampaignSession(RoomConstruction.SeedStaff(new CampaignState(data, new RandomState(1, 1))), saveStore);
                clockController = new CampaignClockController(Session);
                clockController.SetPaused(false);
                Session.MissionChanged += MissionChanged;
                Session.BaseChanged += BaseChanged;
                BuildView("Ready. Save or load your session.");
                if (!UnityEngine.Application.isEditor)
                    Debug.Log("Orionis campaign UI ready; debug controls " + (showDebug ? "shown" : "hidden") + ".");
                if (EventSystem.current == null)
                {
                    var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                    events.transform.SetParent(transform, false);
                }
                if(PlayerSaveVerification.Requested)StartCoroutine(PlayerSaveVerification.Run(this,clockController,snapshot.text));
            }
            catch (Exception error) { Debug.LogException(error, this); enabled = false; }
        }
        private void EnsureSaveStore()
        {
            saveStore??=new FileCampaignSaveStore(PlayerSaveVerification.SavePath??Path.Combine(UnityEngine.Application.persistentDataPath,
                UnityEngine.Application.isEditor?"prototype-save.json":"campaign-save.json"),new CampaignSaveCodec(snapshot.text));
        }
        private void Load()
        {
            Session.Load();
            readyRoomId = null; equipmentRoomId = null; showCargo = false; showPlanning = false; showOperations=false;
            if (Session.State.Expedition != null) showMission = true;
            BuildView("Campaign loaded.");
        }
        private void MissionChanged() { readyRoomId = null; equipmentRoomId = null; showCargo = false; showPlanning = false; showOperations=false; showMission = true; BuildView(Session.State.Expedition == null ? "Mission briefing ready. Existing save unchanged until Save." : Session.State.Expedition.Returned ? "Returned to SGC. Save preserves the debrief." : "Mission ready. Save preserves progress."); }
        private void BaseChanged() { BuildView("Room work complete. Base capacity updated."); }
        private void OnDestroy() { if (Session != null) { Session.MissionChanged -= MissionChanged; Session.BaseChanged -= BaseChanged; } }
        private JObject DebugContext()
        {
            var current=GetComponentInChildren<MissionPanel>();var ui=new JObject{["screen"]=showMission?"MISSION":"BASE",["operations"]=showOperations,["manifest"]=showManifest,["planning"]=showPlanning,["cargo"]=showCargo,["cargoRoom"]=cargoRoomId,["equipmentRoom"]=equipmentRoomId,["readyRoom"]=readyRoomId,["teamDetails"]=current?.TeamDetailsVisible??false,["paused"]=clockController.Paused,["speed"]=clockController.Speed,["width"]=Screen.width,["height"]=Screen.height,["assembly"]=typeof(PrototypeBootstrap).Assembly.ManifestModule.ModuleVersionId.ToString()};
            if(Session.State.Expedition!=null){var n=MissionMapNavigation.State(Session);ui["map"]=new JObject{["stage"]=n.Stage,["zoom"]=n.Zoom,["pitch"]=n.Pitch,["yaw"]=n.Yaw,["centerX"]=n.Center.x,["centerY"]=n.Center.y,["fit"]=n.Fit,["pendingAction"]=n.PendingAction,["pendingActor"]=n.PendingActor,["pendingStage"]=n.PendingStage,["selectedResponse"]=n.SelectedResponse,["confirmOnArrival"]=n.ConfirmOnArrival};}
            return ui;
        }
        private void BuildView(string message)
        {
            if (canvasRoot != null) { canvasRoot.SetActive(false); Destroy(canvasRoot); }
            var canvas = new GameObject("Orionis UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasRoot = canvas;
            canvas.transform.SetParent(transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 900); scaler.matchWidthOrHeight = .5f;
            var background = PrototypeUi.Rect("Background", canvas.transform, Vector2.zero, Vector2.one);
            background.gameObject.AddComponent<Image>().color = new Color(.055f, .075f, .1f);
            var toolbar = PrototypeUi.Rect("Save controls", background, new Vector2(0, .955f), Vector2.one);
            toolbar.gameObject.AddComponent<SaveLoadToolbar>().Bind(Session.Save, Load, message, showDebug ? (showMission?Session.ResetMission:(Action)(()=>{var cargo=GetComponentInChildren<CargoPanel>();if(cargo==null)throw new InvalidOperationException("Open the inventory and select an object first.");cargo.ResetSelected();})) : (Action)null,
                () => { showDebug = !showDebug; BuildView(showDebug ? "Debug controls shown." : "Debug controls hidden."); }, showDebug,showMission?"Reset mission":"Reset object");
            if(showDebug)
            {
                debugTrace??=new CampaignDebugTrace(snapshot.text,Path.Combine(UnityEngine.Application.persistentDataPath,"debug-states"));
                PrototypeUi.Rect("Current debug state",toolbar,new Vector2(.005f,0),new Vector2(.50f,1)).gameObject.AddComponent<DebugStatePanel>().Bind(Session,debugTrace,DebugContext);
            }
            var common=PrototypeUi.Rect("Shared status row",background,new Vector2(0,.91f),new Vector2(1,.955f));
            var resources=PrototypeUi.Rect("Resource header",common,Vector2.zero,new Vector2(.405f,1));resources.gameObject.AddComponent<ResourceHeader>().Bind(Session);
            var commands=PrototypeUi.Rect("Screen commands",common,new Vector2(.415f,0),new Vector2(.65f,1));
            if(showMission)
            {
                var captives=PrototypeUi.Button("Captives and Loot",commands,new Vector2(0,.12f),new Vector2(.49f,.88f),"Captives & Loot",new Color(.12f,.25f,.30f),()=>{showManifest=!showManifest;BuildView("Known mission people and loot.");});captives.interactable=Session.State.Expedition!=null;
                var team=PrototypeUi.Button("Toggle team details",commands,new Vector2(.50f,.12f),new Vector2(1,.88f),"Team & equipment",new Color(.13f,.25f,.31f),()=>{var panel=GetComponentInChildren<MissionPanel>();panel?.ToggleTeamDetails();});team.interactable=Session.State.Expedition!=null&&!Session.State.Expedition.Returned;
            }
            else
            {
                PrototypeUi.Button("Base operations",commands,new Vector2(0,.12f),new Vector2(.49f,.88f),"Operations",new Color(.12f,.30f,.36f),()=>{showOperations=!showOperations;BuildView("Base operations");});
                PrototypeUi.Button("Open Doctrine",commands,new Vector2(.50f,.12f),new Vector2(1,.88f),"Doctrine",new Color(.12f,.30f,.36f),()=>DoctrinePanel.Open(canvas.transform,Session));
            }
            foreach(var command in commands.GetComponentsInChildren<Button>())command.GetComponentInChildren<Text>().fontSize=13;
            var clock=PrototypeUi.Rect("Clock controls",common,new Vector2(.66f,0),Vector2.one);
            clock.gameObject.AddComponent<CampaignClockPanel>().Bind(Session,clockController,showDebug,on=>{readyRoomId=null;equipmentRoomId=null;showCargo=false;showPlanning=false;showOperations=false;showManifest=false;showMission=on;BuildView(on?"Mission view.":"Base view.");},showMission);
            var workspace = PrototypeUi.Rect("Workspace", background, Vector2.zero, new Vector2(1, .91f));
            if(showMission&&showManifest&&Session.State.Expedition!=null){workspace.gameObject.AddComponent<MissionManifestPanel>().Bind(Session,()=>{showManifest=false;BuildView("Mission view.");});return;}
            if(showOperations){workspace.gameObject.AddComponent<BaseOperationsPanel>().Bind(Session,()=>{showOperations=false;BuildView("Back to base.");},job=>{showOperations=false;showMission=false;showPlanning=job.Kind=="construction"||job.Kind=="clearing";showCargo=!showPlanning&&job.Kind!="core";cargoRoomId=showCargo?job.RoomId:null;readyRoomId=null;equipmentRoomId=null;BuildView("Base work / "+job.Name);if(!showPlanning&&job.RoomId!=null)Session.Selection.SelectRoom(job.RoomId);if(job.Kind=="core")GetComponentInChildren<RoomInteriorView>()?.ShowTab("cores");else if(showCargo)GetComponentInChildren<CargoPanel>()?.FocusItem(job.Id);});return;}
            if (showPlanning && Session.State.Base.Planning != null)
            {
                workspace.gameObject.AddComponent<BasePlanningPanel>().Bind(Session, () => { showPlanning = false; BuildView("Returned to base."); }); return;
            }
            if (equipmentRoomId != null)
            {
                workspace.gameObject.AddComponent<EquipmentStoragePanel>().Bind(Session, equipmentRoomId, () => { equipmentRoomId = null; BuildView("Returned to base."); }); return;
            }
            if (showCargo)
            {
                workspace.gameObject.AddComponent<CargoPanel>().Bind(Session, () => { showCargo = false; cargoRoomId = null; showPlanning = false; BuildView("Returned to base."); }, showDebug, cargoRoomId); return;
            }
            if (readyRoomId != null)
            {
                workspace.gameObject.AddComponent<ReadyRoomPanel>().Bind(Session, readyRoomId, () => { readyRoomId = null; BuildView("Ready Room configuration retained."); }); return;
            }
            if (showMission && Session.State.Base.Mission != null)
            {
                workspace.gameObject.AddComponent<MissionPanel>().Bind(Session);
                return;
            }
            var hasReceiving = Session.State.Base.Receiving != null;
            var rooms = PrototypeUi.Rect("Rooms", workspace, new Vector2(0, hasReceiving ? .45f : 0), new Vector2(.53f, 1));
            rooms.gameObject.AddComponent<RoomMapView>().Bind(Session, id => { readyRoomId = id; showMission = false; BuildView("Configure a permanent SG team."); }, id => { equipmentRoomId = id; showMission = false; showCargo = false; showPlanning = false; BuildView("Equipment inventory"); }, Session.State.Base.Planning == null ? (Action)null : () => { showPlanning = true; BuildView("Preview base expansion."); },()=>BuildView("Base presentation updated."),id=>{cargoRoomId=id;showCargo=true;showMission=false;BuildView("Room queue");});
            if (hasReceiving)
            {
                var receiving = PrototypeUi.Rect("Receiving work", workspace, Vector2.zero, new Vector2(.53f, .45f));
                receiving.gameObject.AddComponent<RoomInteriorView>().Bind(Session, id => { showCargo=true;cargoRoomId=id;BuildView("Room queue"); },showDebug);
            }
            var roster = PrototypeUi.Rect("Roster", workspace, new Vector2(.53f, 0), new Vector2(.78f, 1));
            roster.gameObject.AddComponent<RosterView>().Bind(Session);
            var details = PrototypeUi.Rect("Selection", workspace, new Vector2(.79f, 0), Vector2.one);
            details.gameObject.AddComponent<SelectionPanel>().Bind(Session, id => { cargoRoomId = id; showCargo = true; BuildView("Room inventory"); });
        }
    }
}
