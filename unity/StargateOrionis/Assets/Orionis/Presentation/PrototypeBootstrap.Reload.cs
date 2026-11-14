#if UNITY_EDITOR
using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Orionis.Application;
using Orionis.Infrastructure;
using UnityEditor;
using UnityEngine;

namespace Orionis.Presentation
{
    public sealed partial class PrototypeBootstrap
    {
        private string ReloadKey => "Orionis.PlayCheckpoint."+GetEntityId();

        private void OnEnable()
        {
            AssemblyReloadEvents.beforeAssemblyReload+=CheckpointBeforeReload;
            EditorApplication.delayCall+=ResumeAfterReload;
        }
        private void OnDisable()
        {
            AssemblyReloadEvents.beforeAssemblyReload-=CheckpointBeforeReload;
            EditorApplication.delayCall-=ResumeAfterReload;
        }
        private void CheckpointBeforeReload()
        {
            if(!EditorApplication.isPlaying||Session==null||canvasRoot==null)return;
            try
            {
                var codec=new CampaignSaveCodec(snapshot.text);
                var record=new JObject
                {
                    ["campaign"]=codec.Serialize(Session.Capture()),
                    ["view"]=DebugContext(),
                    ["debug"]=showDebug
                };
                SessionState.SetString(ReloadKey,record.ToString(Formatting.None));
            }
            catch(Exception error) { Debug.LogException(error,this); }
        }
        private void ResumeAfterReload()
        {
            if(!this||!EditorApplication.isPlaying||Session!=null||canvasRoot==null)return;
            string checkpoint=SessionState.GetString(ReloadKey,"");
            if(checkpoint.Length==0)return;
            try
            {
                var record=JObject.Parse(checkpoint);
                var saved=new CampaignSaveCodec(snapshot.text).Deserialize((string)record["campaign"]);
                EnsureSaveStore();
                var session=new CampaignSession(saved.Campaign,saveStore);
                session.Restore(saved);
                var view=(JObject)record["view"];
                var clock=new CampaignClockController(session,speed:(int)view["speed"]);
                clock.SetPaused((bool)view["paused"]||saved.Campaign.Expedition is {Returned:false});
                if(view["map"] is JObject map)
                {
                    var nav=MissionMapNavigation.State(session);
                    nav.Stage=(string)map["stage"];
                    nav.Zoom=(float)map["zoom"];
                    nav.Pitch=(float)map["pitch"];
                    nav.Yaw=(float)map["yaw"];
                    nav.Center=new Vector2((float)map["centerX"],(float)map["centerY"]);
                    nav.Fit=(bool)map["fit"];
                    nav.PendingAction=(string)map["pendingAction"];
                    nav.PendingActor=(string)map["pendingActor"];
                    nav.PendingStage=(string)map["pendingStage"];
                    nav.SelectedResponse=(string)map["selectedResponse"];
                    nav.ConfirmOnArrival=(bool?)map["confirmOnArrival"]??false;
                    nav.ResumeApproach=nav.PendingAction!=null;
                }
                showDebug=(bool)record["debug"];
                showMission=(string)view["screen"]=="MISSION";
                showOperations=(bool)view["operations"];
                showManifest=(bool)view["manifest"];
                showPlanning=(bool)view["planning"];
                showCargo=(bool)view["cargo"];
                cargoRoomId=(string)view["cargoRoom"];
                equipmentRoomId=(string)view["equipmentRoom"];
                readyRoomId=(string)view["readyRoom"];
                Session=session;
                clockController=clock;
                Session.MissionChanged+=MissionChanged;
                Session.BaseChanged+=BaseChanged;
                GetComponent<OffworldCharacterPool>()?.DiscardReloadedRigs();
                BuildView("Play session resumed after script reload.");
                SessionState.EraseString(ReloadKey);
            }
            catch(Exception error) { Debug.LogException(error,this); }
        }
    }
}
#endif
