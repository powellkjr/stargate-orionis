using System;
using System.Linq;
using Orionis.Application;
using Orionis.Domain;
using UnityEngine;
using UnityEngine.UI;
namespace Orionis.Presentation
{
    public sealed class MissionMapView : MonoBehaviour
    {
        private CampaignSession session; private RectTransform viewport; private GameObject grid; private Text status;
        private Vector2 lastSize; private bool dirty; private float cellPixels;private MapWorldSurface worldSurface;

        private GameObject dialogue;private string dialogueError;
        private void DialogueAction(Action action){try{dialogueError=null;action();}catch(Exception error){dialogueError=error.Message;}dirty=true;}
        private MissionMapNavigation.ViewState navigation; private MissionMiniMap minimap;
        public void Bind(CampaignSession value)
        {
            session=value;PresentationArt.AssignNpcPortraits(session);navigation=MissionMapNavigation.State(session);session.CombatChanged+=Changed;
            viewport=PrototypeUi.Rect("Mission map viewport",transform,new Vector2(.20f,.34f),new Vector2(.98f,.99f));
            viewport.gameObject.AddComponent<Image>().color=new Color(.035f,.055f,.07f);viewport.gameObject.AddComponent<RectMask2D>();
            var input=viewport.gameObject.AddComponent<MissionMapNavigation>();input.Scroll=Zoom;input.Drag=delta=>{navigation.Yaw+=delta.x*.25f;navigation.Pitch=Mathf.Clamp(navigation.Pitch+delta.y*.18f,0,60);dirty=true;};
            status=PrototypeUi.ScrollLabel("Mission action details",transform,new Vector2(.02f,.005f),new Vector2(.98f,.085f),"Hover an action on a party card for its description and requirements.",14);
            var objectives=PrototypeUi.Rect("Mission objective tracker",transform,new Vector2(.02f,DockTop+.045f),new Vector2(.19f,.99f));objectives.gameObject.AddComponent<MissionObjectivePanel>().Bind(session.State);
            var mini=PrototypeUi.Rect("Offworld minimap",viewport,new Vector2(1,0),new Vector2(1,0));mini.pivot=new Vector2(1,0);mini.sizeDelta=new Vector2(196,140);mini.anchoredPosition=new Vector2(-8,8);
            minimap=mini.gameObject.AddComponent<MissionMiniMap>();minimap.Bind(session,point=>{navigation.Center=point;navigation.Fit=false;dirty=true;});minimap.Controls(Zoom,()=>{FocusTeam();dirty=true;},()=>{navigation.Fit=true;dirty=true;});dirty=true;
        }
        private void Changed(){dirty=true;}
        private void OnDestroy(){if(session!=null)session.CombatChanged-=Changed;}
        public void Zoom(float amount){navigation.Zoom=Mathf.Clamp(navigation.Zoom*Mathf.Pow(1.25f,amount),.6f,4);navigation.Fit=false;dirty=true;}
        private void FocusTeam(){var f=session.State.Base.MissionMap.Stages.Single(s=>s.Id==session.State.Expedition.StageId);navigation.Center=new Vector2((float)f.Cells.Average(c=>c.X)+.5f,(float)f.Cells.Average(c=>c.Y)+.5f);navigation.Stage=session.State.Expedition.StageId;navigation.Fit=false;}
        private void OnRectTransformDimensionsChange(){dirty=true;}
        private void LateUpdate()
        {
            if(viewport==null||session?.State.Expedition==null)return;
            if(viewport.rect.width<=0||viewport.rect.height<=0)return;
            if(dirty||lastSize!=viewport.rect.size)
            {
                lastSize=viewport.rect.size;
                dirty=false;
                Render();
            }
            if(navigation.ConfirmOnArrival)ConfirmAction();
        }
        private RectTransform Tile(string name,Transform parent,float x,float y,float width,float height){var r=PrototypeUi.Rect(name,parent,new Vector2(.5f,.5f),new Vector2(.5f,.5f));r.pivot=new Vector2(.5f,.5f);r.sizeDelta=new Vector2(width,height);var anchor=r.gameObject.AddComponent<MapWorldAnchor>();anchor.Surface=worldSurface;anchor.Point=new Vector2(x/cellPixels,y/cellPixels);r.anchoredPosition=worldSurface.Project(anchor.Point);return r;}
        private void ShowActors(RectTransform root,float tileSize)
        {
            var bootstrap=GetComponentInParent<PrototypeBootstrap>();if(bootstrap==null)return;
            foreach(var actor in OffworldSceneActors.Visible(session.State))
            {
                var point=string.IsNullOrWhiteSpace(actor.profile)?KeyedMissionLocations.ObjectPoint(session.State,actor.id,actor.point):KeyedMissionLocations.ActorPoint(session.State,actor.id,actor.point);var marker=Tile("Map NPC "+actor.id,root,point.x*tileSize,point.y*tileSize,tileSize*.2f,tileSize*.2f);
                if(!string.IsNullOrWhiteSpace(actor.profile)){var visual=marker.gameObject.AddComponent<OffworldMapUnit>();if(!visual.Bind(OffworldCharacterPool.For(bootstrap,session),"npc/"+actor.id,actor.profile,point,session.State.Expedition.MissionId+"/"+session.State.Expedition.StartedTick,tileSize))Destroy(visual);}
                else{var icon=marker.gameObject.AddComponent<Image>();icon.color=Color.clear;icon.raycastTarget=false;if((actor.id!="gate-01"||Resources.Load<GameMapArt>("GameMapArt/catalog")==null)&&
                        (!PresentationArt.RoomArtEnabled||KeyedMissionLocations.Find(session.State,actor.id)==null))
                        worldSurface.ObjectMarker(point,actor.objectArt,actor.id,session.State);}
                var hit=marker.GetComponent<Graphic>();if(hit!=null)hit.raycastTarget=true;
                bool marked=session.State.Base.Cargo?.Caches.Any(c=>c.ContainerId==actor.id&&RecoveredCargo.CacheRevealed(session.State,c))==true||session.State.Base.ResourceProcessing?.InstanceId==actor.id&&ResourceCargo.Collected(session.State);
                var hint=marker.gameObject.AddComponent<MissionMapSubjectHint>();hint.Details=status;hint.Description=actor.label+" / "+(string.IsNullOrWhiteSpace(actor.profile)?"object":"NPC")+(marked?" / marked for extraction; remains at source":"")+". Actions are on eligible party cards below.";
            }
        }
        private GameObject partyDock,referenceLegend;
        private System.Collections.Generic.List<MissionRoomAction> actions;
        private System.Collections.Generic.List<MissionRoomTarget> targets;
        private void ClearPending(){navigation.PendingAction=null;navigation.PendingActor=null;navigation.PendingStage=null;navigation.ConfirmOnArrival=false;navigation.ResumeApproach=false;}
        private void RunAction(Action action){try{dialogueError=null;action();}catch(Exception error){dialogueError=error.Message;if(status!=null)status.text=error.Message;}dirty=true;}
        private void SelectAction(MissionRoomAction action,string actor)
        {
            if(action.Operation==MissionRoomOperation.Continue){RunAction(()=>{ClearPending();navigation.SelectedResponse=null;session.ContinueConversation();});return;}
            RunAction(()=>{navigation.ConfirmOnArrival=false;navigation.PendingAction=action.Id;navigation.PendingActor=actor;navigation.PendingStage=session.State.Expedition.StageId;if(action.IsWork||action.Operation==MissionRoomOperation.Talk||action.Operation==MissionRoomOperation.Response)GetComponentInParent<PrototypeBootstrap>()?.GetComponent<OffworldCharacterPool>()?.Approach(actor,action.Target);try{MissionRoomActions.Begin(session,action,actor);}catch{ClearPending();throw;}});
        }
        private void ConfirmAction()
        {
            var pool=GetComponentInParent<PrototypeBootstrap>()?.GetComponent<OffworldCharacterPool>();
            var work=session.State.Expedition.Travel.Field.Work;
            bool moving=pool!=null&&(work?.GroupId!=null
                ? work.Assignments.Any(assignment=>pool.Approaching(assignment.ActorId))
                : pool.Approaching(navigation.PendingActor));
            if(moving)
            {
                navigation.ConfirmOnArrival=true;
                status.text="Moving to the keyed interaction position…";
                return;
            }
            navigation.ConfirmOnArrival=false;
            RunAction(()=>{
                var id=navigation.PendingAction;var actor=navigation.PendingActor;var stage=navigation.PendingStage;
                var current=MissionRoomActions.Build(session.State,navigation.SelectedResponse).SingleOrDefault(a=>a.Id==id)??throw new InvalidOperationException("This action is no longer available.");
                if(stage!=session.State.Expedition.StageId||!current.Actors(session.State).Contains(actor))throw new InvalidOperationException("The target or Actor changed.");
                ClearPending();try{MissionRoomActions.Commit(session,current,actor,transform.parent);navigation.SelectedResponse=null;}catch{navigation.PendingAction=id;navigation.PendingActor=actor;navigation.PendingStage=stage;throw;}
            });
        }
        private void AbortAction()
        {
            RunAction(()=>
            {
                var pool=GetComponentInParent<PrototypeBootstrap>()?.GetComponent<OffworldCharacterPool>();
                var work=session.State.Expedition.Travel.Field.Work;
                if(work?.GroupId!=null)
                    foreach(var assignment in work.Assignments)pool?.CancelApproach(assignment.ActorId);
                else pool?.CancelApproach(navigation.PendingActor);
                ClearPending();
                if(work!=null)session.CancelFieldWork();
            });
        }
        private void PrepareActions()
        {
            var state=session.State;var expedition=state.Expedition;
            if(navigation.PendingStage!=null&&navigation.PendingStage!=expedition.StageId){ClearPending();navigation.SelectedResponse=null;}
            actions=MissionRoomActions.Build(state,navigation.SelectedResponse);targets=MissionRoomActions.Targets(state,actions);MissionRoomActions.Number(session,targets);
            var work=expedition.Travel.Field.Work;
            if(work!=null)
            {
                var selected=actions.SingleOrDefault(a=>work.GroupId!=null?a.Operation==MissionRoomOperation.Group&&a.Argument==work.GroupId:a.Operation==MissionRoomOperation.Field&&a.Recipe.Id==work.RecipeId);
                if(selected!=null){navigation.PendingAction=selected.Id;navigation.PendingStage=expedition.StageId;if(work.GroupId==null||navigation.PendingActor==null)navigation.PendingActor=work.ActorId;}
            }
            else if(actions.FirstOrDefault(a=>a.Id==navigation.PendingAction)?.IsWork==true)ClearPending();
            if(navigation.PendingAction!=null&&!actions.Any(a=>a.Id==navigation.PendingAction))ClearPending();
            var pending=actions.FirstOrDefault(a=>a.Id==navigation.PendingAction);var target=pending==null?null:targets.FirstOrDefault(t=>t.Id==pending.Target);
            status.text=dialogueError??(pending!=null&&target!=null?pending.Description(state,navigation.PendingActor,target.Number,target.Label)+"\nConfirm to begin / Abort to return.":"Hover an action on a party card for its description and requirements. 0 refers to the current room.");
            if(pending==null&&expedition.Travel.SceneId==null)
            {
                var panel=transform.parent.GetComponentInChildren<MissionTravelPanel>();var context=panel?.GetComponentsInChildren<Text>().FirstOrDefault(t=>t.transform.parent.name=="Travel status"&&!string.IsNullOrEmpty(t.text)||t.transform.parent.name=="Combat health");if(context!=null)status.text=context.text;var outcome=LastWorkOutcome(state);if(outcome!=null)status.text=outcome;
            }
        }
        private string LastWorkOutcome(CampaignState state)=>state.Expedition.Travel.Field.Completed.Where(w=>w.StageId==state.Expedition.StageId).Select(w=>MissionField.Requirements(state,w.RecipeId)).OfType<FieldActionRecipe>().LastOrDefault(a=>!string.IsNullOrEmpty(a.OutcomeText))?.OutcomeText;
        private float DockTop=>.095f+Mathf.Max(.20f,150f/Mathf.Max(300,((RectTransform)transform).rect.height));
        private void DrawParty()
        {
            if(partyDock!=null){partyDock.SetActive(false);Destroy(partyDock);}if(referenceLegend!=null){referenceLegend.SetActive(false);Destroy(referenceLegend);}
            var dock=PrototypeUi.Rect("Mission party action dock",transform,new Vector2(.02f,.095f),new Vector2(.98f,DockTop));partyDock=dock.gameObject;dock.gameObject.AddComponent<MissionPartyDock>().Show(session,actions,targets,status,navigation,SelectAction,ConfirmAction,AbortAction);
            var legend=PrototypeUi.Rect("Room target legend",transform,new Vector2(.02f,DockTop+.005f),new Vector2(.98f,DockTop+.04f));referenceLegend=legend.gameObject;legend.gameObject.AddComponent<Image>().color=new Color(.07f,.16f,.20f);
            var room=session.State.Base.Mission.Travel.Stages.Single(s=>s.Id==session.State.Expedition.StageId);
            var name=MissionPartyDock.Label(PrototypeUi.Rect("Legend room name",legend,new Vector2(.01f,0),new Vector2(.18f,1)),room.Name,14);name.alignment=TextAnchor.MiddleLeft;name.resizeTextForBestFit=true;name.resizeTextMinSize=10;name.resizeTextMaxSize=14;
            var viewport=PrototypeUi.Rect("Target reference viewport",legend,new Vector2(.19f,0),new Vector2(.99f,1));viewport.gameObject.AddComponent<RectMask2D>();viewport.gameObject.AddComponent<Image>().color=Color.clear;
            var text=MissionPartyDock.Label(PrototypeUi.Rect("Target reference list",viewport,new Vector2(0,0),new Vector2(0,1)),string.Join("    |    ",targets.Select(t=>t.Number+" "+t.Label)),13);text.horizontalOverflow=HorizontalWrapMode.Overflow;text.alignment=TextAnchor.MiddleLeft;text.rectTransform.pivot=new Vector2(0,.5f);text.rectTransform.sizeDelta=new Vector2(text.preferredWidth+12,0);
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.content=text.rectTransform;scroll.viewport=viewport;scroll.vertical=false;scroll.horizontal=true;scroll.scrollSensitivity=35;scroll.movementType=ScrollRect.MovementType.Clamped;
        }
        private void DrawReferences(RectTransform root,float tileSize)
        {
            var occupied=new System.Collections.Generic.List<(Vector2 point,float size)>();
            var footprint=session.State.Base.MissionMap.Stages.Single(room=>room.Id==session.State.Expedition.StageId);
            var pool=GetComponentInParent<PrototypeBootstrap>()?.GetComponent<OffworldCharacterPool>();
            var offsets=new[]{new Vector2(.28f,.03f),new Vector2(-.28f,.03f),new Vector2(0,.28f),new Vector2(0,-.28f),new Vector2(.27f,.27f),new Vector2(-.27f,.27f),Vector2.zero};
            foreach(var target in targets.OrderByDescending(value=>value.Id.StartsWith("door-",StringComparison.Ordinal)))
            {
                bool door=target.Id.StartsWith("door-",StringComparison.Ordinal);
                float size=door?44:Mathf.Clamp(tileSize*.20f,28,36);
                var anchor=target.Point;
                if(pool!=null&&pool.TryPosition("npc/"+target.Id,out var actorPosition))anchor=actorPosition;
                var point=anchor;
                if(!door)
                {
                    foreach(var offset in offsets)
                    {
                        var candidate=anchor+offset;
                        if(!footprint.Cells.Any(cell=>cell.X==Mathf.FloorToInt(candidate.x)&&cell.Y==Mathf.FloorToInt(candidate.y)))continue;
                        if(occupied.Any(item=>Vector2.Distance(item.point,candidate)*tileSize<(item.size+size)*.45f))continue;
                        point=candidate;
                        break;
                    }
                }
                occupied.Add((point,size));
                var rect=Tile("map-target-"+target.Id,root,point.x*tileSize,point.y*tileSize,size,size);var graphic=rect.gameObject.AddComponent<MapActionHex>();graphic.BorderColor=new Color(.4f,.85f,.82f);graphic.color=new Color(.04f,.15f,.18f);graphic.Details=status;graphic.Description=target.Number+": "+target.Label;
                var move=actions.FirstOrDefault(a=>a.Target==target.Id&&a.Operation==MissionRoomOperation.Move);
                if(move!=null){var click=rect.gameObject.AddComponent<Button>();click.targetGraphic=graphic;click.transition=Selectable.Transition.None;click.interactable=session.State.Expedition.Travel.Field.Work==null&&navigation.PendingAction==null;click.onClick.AddListener(()=>RunAction(()=>session.MoveParty(move.Argument)));var arrow=PrototypeUi.Rect("Door travel direction",rect,new Vector2(.13f,.13f),new Vector2(.87f,.87f)).gameObject.AddComponent<MissionSkillGraphic>();arrow.Kind="MOVE";var direction=worldSurface.Direction(move.Direction);arrow.Direction=new Vector2(direction.x,-direction.y);arrow.raycastTarget=false;}
                else if(target.Id.StartsWith("door-")){var click=rect.gameObject.AddComponent<Button>();click.targetGraphic=graphic;click.onClick.AddListener(()=>status.text=target.Number+": "+target.Label+" / locked. Choose an eligible Unit's Hack hex below.");}
                var marker=rect.gameObject.AddComponent<MissionTargetReference>();marker.TargetId=target.Id;marker.ReferenceNumber=target.Number;var number=MissionPartyDock.Label(rect,target.Number.ToString(),16);number.alignment=TextAnchor.MiddleCenter;if(move!=null){number.rectTransform.anchorMin=new Vector2(.70f,.70f);number.rectTransform.anchorMax=new Vector2(1.10f,1.10f);number.fontSize=12;number.gameObject.AddComponent<Outline>().effectColor=Color.black;}
            }
        }
        private FieldWork assignedSearch;
        private void Render()
        {
            var map=session.State.Base.MissionMap;if(map==null){status.text="No authored map geometry is available.";return;}
            viewport.anchorMin=new Vector2(.20f,DockTop+.045f);
            var objectiveRect=(RectTransform)transform.Find("Mission objective tracker");objectiveRect.anchorMin=new Vector2(.02f,DockTop+.045f);
            PrepareActions();DrawParty();
            bool talking=session.State.Expedition.Travel.SceneId!=null;viewport.gameObject.SetActive(true);minimap.gameObject.SetActive(true);
            if(dialogue!=null){dialogue.SetActive(false);Destroy(dialogue);}
            if(grid!=null){grid.SetActive(false);Destroy(grid);}var definition=session.State.Base.Mission.Travel;var expedition=session.State.Expedition;var travel=MissionTravel.Current(session.State);
            var travelPanel=transform.parent.GetComponentInChildren<MissionTravelPanel>();
            if(travelPanel!=null){var hidden=travelPanel.GetComponent<CanvasGroup>();if(hidden==null)hidden=travelPanel.gameObject.AddComponent<CanvasGroup>();hidden.alpha=0;hidden.blocksRaycasts=false;hidden.interactable=false;}
            foreach(var source in transform.parent.GetComponentsInChildren<Button>().Where(b=>new[]{"Maintain Gate","Close Gate","Redial Gate","Extract to SGC"}.Contains(b.name))){var hidden=source.GetComponent<CanvasGroup>();if(hidden==null)hidden=source.gameObject.AddComponent<CanvasGroup>();hidden.alpha=0;hidden.blocksRaycasts=false;hidden.interactable=false;}
            var container=PrototypeUi.Rect("Mission map content",viewport,Vector2.zero,Vector2.one);grid=container.gameObject;
            bool Known(string id)=>definition.Stages.Single(s=>s.Id==id).Known||travel.Visits.ContainsKey(id);
            var cells=map.Stages.Where(s=>Known(s.Id)).SelectMany(s=>s.Cells).ToArray();float left=cells.Min(c=>c.X)-1,right=cells.Max(c=>c.X)+2,top=cells.Min(c=>c.Y)-1,bottom=cells.Max(c=>c.Y)+2;
            if(navigation.Stage!=expedition.StageId)FocusTeam();var fit=Mathf.Min(viewport.rect.width/(right-left),viewport.rect.height/(bottom-top));
            float tileSize=navigation.Fit?fit:96*navigation.Zoom;cellPixels=tileSize;if(navigation.Fit)navigation.Center=new Vector2((left+right)*.5f,(top+bottom)*.5f);
            var surfaceRect=PrototypeUi.Rect("Mission 3D surface",container,Vector2.zero,Vector2.one);worldSurface=surfaceRect.gameObject.AddComponent<MapWorldSurface>();worldSurface.Initialize(viewport);worldSurface.View(navigation.Center,tileSize,navigation.Pitch,navigation.Yaw);
            var bootstrapRoot=GetComponentInParent<PrototypeBootstrap>();if(bootstrapRoot!=null)OffworldCharacterPool.For(bootstrapRoot,session).WorldSurface=worldSurface;
            var root=PrototypeUi.Rect("Mission grid",container,Vector2.zero,Vector2.one);
            minimap.SetWindow(navigation.Center,MapOrbit.Window(viewport.rect.size,tileSize,navigation.Pitch,navigation.Yaw));
            foreach(var footprint in map.Stages.Where(s=>Known(s.Id)))
            {
                var stage=definition.Stages.Single(s=>s.Id==footprint.Id);bool current=stage.Id==expedition.StageId,visited=travel.Visits.ContainsKey(stage.Id);
                foreach(var cell in footprint.Cells)worldSurface.Floor(new Vector2(cell.X+.5f,cell.Y+.5f),Vector2.one,current?new Color(.13f,.42f,.48f):visited?new Color(.16f,.3f,.38f):new Color(.16f,.2f,.25f));
                if(current||visited)worldSurface.Furnish(stage.Id,true,footprint.Cells.Select(c=>new Vector2(c.X+.5f,c.Y+.5f)).ToArray(),session.State);
                int x0=footprint.Cells.Min(c=>c.X),y0=footprint.Cells.Min(c=>c.Y),columns=footprint.Cells.Max(c=>c.X)-x0+1;
                var label=PrototypeUi.Label(Tile("map-label-"+stage.Id,root,(x0+columns*.5f)*tileSize,(y0+.15f)*tileSize,columns*tileSize-8,26),stage.Name,Mathf.Clamp((int)(tileSize*.15f),14,20));label.alignment=TextAnchor.UpperLeft;label.rectTransform.offsetMin=Vector2.zero;label.rectTransform.offsetMax=Vector2.zero;
                if(current){int index=0;foreach(var member in expedition.Party){var point=new Vector2(x0+.15f+(index%2)*.55f,y0+.45f+(index/2)*.30f);point=KeyedMissionLocations.SafePoint(session.State,point);index++;var marker=Tile("Map team member "+member.UnitId,root,point.x*tileSize,point.y*tileSize,tileSize*.2f,tileSize*.2f);var bootstrap=GetComponentInParent<PrototypeBootstrap>();var visual=marker.gameObject.AddComponent<OffworldMapUnit>();bool animated=bootstrap!=null&&visual.Bind(OffworldCharacterPool.For(bootstrap,session),member.UnitId,session.State.Base.Units.Single(u=>u.Id==member.UnitId).Profession,point,expedition.MissionId+"/"+expedition.StartedTick,tileSize);if(!animated){Destroy(visual);PresentationArt.FieldUnit(marker,member.UnitId);}}}
            }
            worldSurface.Structure(Structure.RoomStructureAdapter.Mission(session.State));
            foreach(var child in root.Cast<Transform>().Where(c=>c.name.StartsWith("map-label-")||c.name.StartsWith("Map team member ")).ToArray())child.SetAsLastSibling();
            ShowActors(root,tileSize);
            var activeWork=expedition.Travel.Field.Work;
            if(!ReferenceEquals(assignedSearch,activeWork))
            {
                assignedSearch=activeWork;
                if(activeWork?.GroupId!=null)
                {
                    var pool=bootstrapRoot?.GetComponent<OffworldCharacterPool>();
                    foreach(var assignment in activeWork.Assignments)
                    {
                        string subject=MissionRoomActions.WorkTarget(session.State,assignment.RecipeId);
                        if(subject!=null)pool?.Approach(assignment.ActorId,subject,true);
                    }
                }
            }
            if(navigation.ResumeApproach)
            {
                navigation.ResumeApproach=false;
                var pending=actions.FirstOrDefault(action=>action.Id==navigation.PendingAction);
                if(pending!=null&&(pending.IsWork||pending.Operation==MissionRoomOperation.Talk||pending.Operation==MissionRoomOperation.Response))
                    bootstrapRoot?.GetComponent<OffworldCharacterPool>()?.Approach(navigation.PendingActor,pending.Target);
            }
            DrawReferences(root,tileSize);
            foreach(var t in root.Cast<Transform>().Where(t=>t.name.StartsWith("map-label-")||t.name.StartsWith("Map team member ")||t.name.StartsWith("Map NPC ")||t.name.StartsWith("map-target-")))MapOrbit.Billboard(t);
            if(talking)DrawSpeech();
            minimap.transform.SetAsLastSibling();

        }
        private void DrawSpeech()
        {
            PresentationArt.AssignNpcPortraits(session);
            var t=session.State.Expedition.Travel;var scene=session.State.Base.Mission.Travel.Conversations.Single(c=>c.Id==t.SceneId);var node=scene.Nodes.Single(n=>n.Id==t.NodeId);
            if(!DialogueRules.SpeakerPresent(session.State,scene))return;
            var actor=OffworldSceneActors.Visible(session.State).FirstOrDefault(a=>a.id==scene.NpcId);var label=t.Npcs.FirstOrDefault(n=>n.Id==scene.NpcId)?.Label??actor?.label??scene.NpcId;
            var bubble=PrototypeUi.Rect("Guard speech bubble",viewport,new Vector2(.5f,.5f),new Vector2(.5f,.5f));dialogue=bubble.gameObject;bubble.pivot=new Vector2(0,0);
            float width=Mathf.Clamp(viewport.rect.width*.52f,300,680);bubble.sizeDelta=new Vector2(Mathf.Min(width,viewport.rect.width-16),Mathf.Clamp(62+node.Text.Length*.16f,100,172));
            bubble.gameObject.AddComponent<Image>().color=new Color(.055f,.12f,.15f,.98f);
            var portrait=PrototypeUi.Rect("Speaker portrait",bubble,Vector2.zero,new Vector2(0,1));portrait.offsetMin=new Vector2(4,4);portrait.offsetMax=new Vector2(76,-4);PresentationArt.NpcPortrait(portrait,session,scene.NpcId);
            var speech=PrototypeUi.Rect("Speaker text",bubble,Vector2.zero,Vector2.one);speech.offsetMin=new Vector2(84,6);speech.offsetMax=new Vector2(-8,-6);PrototypeUi.ScrollLabel("Guard speech",speech,Vector2.zero,Vector2.one,label+":\n"+node.Text,17);
            var anchor=bubble.gameObject.AddComponent<MissionSpeechAnchor>();anchor.Surface=worldSurface;anchor.Viewport=viewport;anchor.Point=KeyedMissionLocations.ActorPoint(session.State,scene.NpcId,actor?.point??targets.FirstOrDefault(x=>x.Id==scene.NpcId)?.Point??navigation.Center);
        }
    }
    public sealed class MissionSpeechAnchor : MonoBehaviour
    {
        public MapWorldSurface Surface;public RectTransform Viewport;public Vector2 Point;
        private void LateUpdate(){if(Surface==null||Viewport==null)return;var rect=(RectTransform)transform;var p=Surface.Project(Point,1.3f)+new Vector2(28,18);var half=Viewport.rect.size*.5f;rect.anchoredPosition=new Vector2(Mathf.Clamp(p.x,-half.x+8,half.x-rect.rect.width-8),Mathf.Clamp(p.y,-half.y+8,half.y-rect.rect.height-8));}
    }
}
