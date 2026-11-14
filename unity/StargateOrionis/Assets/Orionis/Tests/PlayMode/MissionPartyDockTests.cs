#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Orionis.Application;
using Orionis.Domain;
using Orionis.Infrastructure;
using Orionis.Presentation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
namespace Orionis.Tests
{
    public sealed class MissionPartyDockTests
    {
        private string Json=>File.ReadAllText("Assets/Orionis/Data/Generated/bootstrap.json");
        [Test] public void ScienceModelsKeepTheirAnchorsLodsAndUrpDependencies()
        {
            var art=Resources.Load<GameMapArt>("GameMapArt/catalog");Assert.That(art.alternatives.Length,Is.EqualTo(43));var props=art.alternatives.Where(p=>p.id.EndsWith("__science")).ToArray();Assert.That(props.Length,Is.EqualTo(16));
            foreach(var p in props){Assert.That(p.prefab.GetComponent<LODGroup>().lodCount,Is.EqualTo(2),p.id);Assert.That(p.prefab.GetComponent<BoxCollider>(),Is.Not.Null,p.id);var anchors=p.prefab.transform.Find("Placement anchors");Assert.That(anchors,Is.Not.Null,p.id);Assert.That(anchors.childCount,Is.EqualTo(9),p.id);Assert.That(p.prefab.GetComponentsInChildren<MeshFilter>().All(f=>f.sharedMesh!=null),Is.True,p.id);Assert.That(p.prefab.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).All(m=>m&&m.shader.name=="Universal Render Pipeline/Lit"),Is.True,p.id);}
            Assert.That(art.science.Length,Is.EqualTo(18));Assert.That(art.ObjectArt("security-terminal-01",null),Is.EqualTo("data-processing-terminal__science"));Assert.That(art.ObjectArt("unmapped","existing"),Is.EqualTo("existing"));
        }
        [UnityTest] public IEnumerator ScienceDecorationsStayInsideDistinctFloorCellsWithoutChangingTheCatalog()
        {
            var art=Resources.Load<GameMapArt>("GameMapArt/catalog");var old=PresentationArt.RoomArtEnabled;PresentationArt.RoomArtEnabled=true;var root=new GameObject("Science placement validation",typeof(RectTransform));
            try{var viewport=root.GetComponent<RectTransform>();viewport.sizeDelta=new Vector2(800,600);var surface=root.AddComponent<MapWorldSurface>();surface.Initialize(viewport);var cells=new[]{new Vector2(.5f,.5f),new Vector2(1.5f,.5f),new Vector2(.5f,1.5f)};surface.Furnish("analysis",false,cells);yield return null;
                var roots=surface.World.Cast<Transform>().Where(t=>t.name.StartsWith("Map art ")).ToArray();Assert.That(roots.Length,Is.EqualTo(3));Assert.That(roots.Select(t=>t.position).Distinct().Count(),Is.EqualTo(3));
                foreach(var p in roots){var rs=p.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);Assert.That(cells.Any(c=>{var center=surface.Position(c);return b.min.x>=center.x-MapWorldSurface.Cell*.5f&&b.max.x<=center.x+MapWorldSurface.Cell*.5f&&b.min.z>=center.z-MapWorldSurface.Cell*.5f&&b.max.z<=center.z+MapWorldSurface.Cell*.5f;}),Is.True,p.name);Assert.That(p.GetComponentsInChildren<Collider>().All(c=>!c.enabled),Is.True);}
                Assert.That(art.alternatives.Length,Is.EqualTo(43));LogAssert.NoUnexpectedReceived();
            }finally{PresentationArt.RoomArtEnabled=old;UnityEngine.Object.Destroy(root);}
        }
        private CampaignSession Start(){var s=new CampaignSession(new CampaignState(BootstrapReader.Read(Json),new RandomState(1,1)),null);s.Deploy(new[]{"unit-6","unit-25","unit-37","unit-46"});s.ChooseGate(false);s.MoveParty("door-gate-to-yard");return s;}
        private void Work(CampaignSession s,string id){var a=MissionField.Candidates(s.State,MissionField.Requirements(s.State,id)).First();s.StartFieldWork(id,a.ActorId,a.ToolId);s.AdvanceFieldWork();}
        private static void AccountWarning(string message,string stack,LogType type){if(type==LogType.Warning&&message=="Account API did not become accessible within 30 seconds. This may be due to network issues or editor focus.")LogAssert.Expect(LogType.Warning,message);}
        private static void Capture(MapWorldSurface surface,string name)
        {
            string dir=Path.GetFullPath("../../artwork/game-3d-proof");Directory.CreateDirectory(dir);var target=surface.Camera.targetTexture;var previous=RenderTexture.active;RenderTexture.active=target;var png=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,target.width,target.height),0,0);png.Apply();File.WriteAllBytes(Path.Combine(dir,name+"-map.png"),png.EncodeToPNG());RenderTexture.active=previous;UnityEngine.Object.Destroy(png);ScreenCapture.CaptureScreenshot(Path.Combine(dir,name+"-game.png"));
        }
        [UnityTest] public IEnumerator LastTransmissionMappingsRenderThroughTheGameAdapterWithoutClaimingMissionRuntime()
        {
            var authored=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText("../../demos/shared/data/offworld/last-transmission-001.finalized.json"));var art=Resources.Load<GameMapArt>("GameMapArt/catalog");Assert.That(art.alternatives.Length,Is.EqualTo(43));
            foreach(string id in new[]{"relay-gate-clearing","relay-maintenance-shelter"}){
                var stage=authored["stages"].Single(s=>(string)s["stageId"]==id);var cells=stage["cells"].Select(c=>new Vector2((float)c["x"]+.5f,(float)c["y"]+.5f)).ToArray();var root=new GameObject("Last Transmission art adapter preview",typeof(RectTransform),typeof(Canvas));root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
                try{var viewport=new GameObject("Authored Stage render",typeof(RectTransform)).GetComponent<RectTransform>();viewport.SetParent(root.transform,false);viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;viewport.offsetMin=viewport.offsetMax=Vector2.zero;Canvas.ForceUpdateCanvases();var surface=viewport.gameObject.AddComponent<MapWorldSurface>();surface.Initialize(viewport);surface.View(cells.Aggregate(Vector2.zero,(a,b)=>a+b)/cells.Length,120,40,20);foreach(var point in cells)surface.Floor(point,Vector2.one,new Color(.18f,.28f,.25f));surface.Furnish(id,true,cells);if(id=="relay-maintenance-shelter")surface.Structure(Orionis.Presentation.Structure.RoomStructureModel.Build(new[]{new Orionis.Presentation.Structure.RoomStructureGroup{Id=id,Cells=cells.Select(c=>new Vector2Int(Mathf.FloorToInt(c.x),-Mathf.FloorToInt(c.y)-1)).ToArray()}}));yield return null;yield return null;foreach(var choice in art.Choices(id,true))Assert.That(surface.World.GetComponentsInChildren<Transform>().Count(t=>t.name=="Map art "+choice),Is.EqualTo(1));Capture(surface,"last-transmission-"+id);yield return null;yield return null;LogAssert.NoUnexpectedReceived();}
                finally{UnityEngine.Object.Destroy(root);}yield return null;
            }
        }
        [UnityTest] public IEnumerator SecurityAndOverseerDialogueLoadThroughActualCardsOnTheShared3DMap()
        {
            var s=Start();s.Respond("yard-ignore","unit-6");s.MoveParty("door-yard-to-mainhall");s.MoveParty("door-mainhall-to-security");var path=Path.Combine(Path.GetTempPath(),"orionis-office-"+Guid.NewGuid().ToString("N")+".json");var asset=new TextAsset(Json);var store=new FileCampaignSaveStore(path,new CampaignSaveCodec(Json));store.Save(new SavedSession(s.State,null));var root=new GameObject("Office actual controls");var b=root.AddComponent<PrototypeBootstrap>();b.Configure(asset,store);
            Button Button(string name)=>root.GetComponentsInChildren<Button>().Single(x=>x.name==name);
            try{
                yield return null;Button("Load prototype").onClick.Invoke();yield return null;yield return null;
                Assert.That(root.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("Don't wander.")),Is.True);Button("party-action-response-reynolds-routine-actor-unit-6").onClick.Invoke();yield return null;Button("party-confirm-unit-6").onClick.Invoke();yield return null;yield return null;Button("map-target-door-security-to-office").onClick.Invoke();yield return null;yield return null;
                Assert.That(b.Session.State.Expedition.Travel.NodeId,Is.EqualTo("mcguffin-security-entry"));Assert.That(root.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("mercenary crew")),Is.True);var world=root.GetComponentInChildren<MapWorldSurface>();var pool=root.GetComponent<OffworldCharacterPool>();Assert.That(pool.WorldSurface,Is.SameAs(world));Assert.That(world.World.GetComponentsInChildren<MeshRenderer>().Length,Is.GreaterThan(0));
                foreach(var id in b.Session.State.Expedition.Party.Select(p=>p.UnitId)){var rig=root.GetComponentsInChildren<Transform>().Single(t=>t.name=="Offworld render "+id);Assert.That(Vector3.Distance(rig.position,world.World.position),Is.LessThan(150),"Units inhabit the shared3D world rather than offscreen portrait slots.");}
                yield return new WaitForSecondsRealtime(2);Capture(world,"office");yield return null;yield return null;
                Button("party-action-response-mcguffin-mercenary-yes-actor-unit-6").onClick.Invoke();yield return null;Button("party-confirm-unit-6").onClick.Invoke();yield return null;yield return null;Button("party-continue-unit-6").onClick.Invoke();yield return null;yield return null;Button("Save prototype").onClick.Invoke();Button("Load prototype").onClick.Invoke();yield return null;yield return null;Button("map-target-door-security-to-office").onClick.Invoke();yield return null;yield return null;
                Assert.That(b.Session.State.Expedition.Travel.NodeId,Is.EqualTo("reynolds-return"));Button("party-action-response-reynolds-return-leave-actor-unit-6").onClick.Invoke();yield return null;Button("party-confirm-unit-6").onClick.Invoke();yield return null;Assert.That(b.Session.State.Expedition.Travel.SceneId,Is.Null);b.Session.MoveParty("door-mainhall-to-security");b.Session.MoveParty("door-yard-to-mainhall");b.Session.MoveParty("door-gate-to-yard");yield return null;yield return null;world=root.GetComponentInChildren<MapWorldSurface>();Assert.That(world.World.GetComponentsInChildren<Transform>().Any(t=>t.name=="Map art "+Resources.Load<GameMapArt>("GameMapArt/catalog").gate),Is.True);yield return new WaitForSecondsRealtime(4);foreach(var member in b.Session.State.Expedition.Party){Assert.That(pool.TryPosition(member.UnitId,out var point),Is.True);Assert.That(b.Session.State.Base.MissionMap.Stages.Single(f=>f.Id==b.Session.State.Expedition.StageId).Cells.Any(c=>c.X==Mathf.FloorToInt(point.x)&&c.Y==Mathf.FloorToInt(point.y)),Is.True,"A batch of committed moves cannot strand the rendered Unit in an earlier room.");}Capture(world,"mission-gate");yield return null;yield return null;LogAssert.NoUnexpectedReceived();
            }finally{UnityEngine.Object.Destroy(root);UnityEngine.Object.Destroy(asset);if(File.Exists(path))File.Delete(path);}
        }
        [SetUp] public void SetUp()=>UnityEngine.Application.logMessageReceived+=AccountWarning;
        [TearDown] public void TearDown()=>UnityEngine.Application.logMessageReceived-=AccountWarning;
        [Test] public void ReferenceNumbersAndDoorSidesSurviveSaveWithoutReusingRetiredNumbers()
        {
            var s=Start();var a=new MissionRoomTarget{Id="guard-yard-01",Number=1};MissionRoomActions.Number(s,new[]{a});int first=a.Number;
            var b=new MissionRoomTarget{Id="door-yard-to-mainhall",Number=1};MissionRoomActions.Number(s,new[]{b});Assert.That(b.Number,Is.GreaterThan(first));s.SetBaseDoor("r2",3);
            var codec=new CampaignSaveCodec(Json);var loaded=codec.Deserialize(codec.Serialize(new SavedSession(s.State,null,s.MissionReferences,s.BaseDoors)));s=new CampaignSession(loaded.Campaign,null);foreach(var entry in loaded.MissionReferences)s.MissionReferences.Add(entry.Key,entry.Value);
            Assert.That(loaded.BaseDoors["r2"],Is.EqualTo(3));var again=new MissionRoomTarget{Id="guard-yard-01",Number=1};var next=new MissionRoomTarget{Id="worker-yard-01",Number=2};MissionRoomActions.Number(s,new[]{again,next});Assert.That(again.Number,Is.EqualTo(first));Assert.That(next.Number,Is.GreaterThan(b.Number));
            var shell=Orionis.Presentation.Structure.RoomStructureAdapter.Base(loaded.Campaign,loaded.BaseDoors);Assert.That(shell.Boxes.Any(box=>box.DoorId=="base-door-r2"),Is.True);
        }
        [Test] public void NpcPortraitsPersistAndAlternateAccessActionsDisappearWhenResolved()
        {
            var s=Start();PresentationArt.AssignNpcPortraits(s);var portraits=s.NpcPortraits.ToArray();
            Assert.That(portraits.Length,Is.GreaterThan(10));Assert.That(portraits.Select(p=>p.Value).Distinct().Count(),Is.EqualTo(portraits.Length));
            Assert.That(portraits.Any(p=>s.State.Expedition.Party.Any(u=>u.UnitId==p.Value)),Is.False);
            var codec=new CampaignSaveCodec(Json);var loaded=codec.Deserialize(codec.Serialize(new SavedSession(s.State,null,npcPortraits:s.NpcPortraits)));
            Assert.That(loaded.NpcPortraits,Is.EquivalentTo(s.NpcPortraits));PresentationArt.AssignNpcPortraits(s);Assert.That(s.NpcPortraits,Is.EquivalentTo(portraits));
            var fresh=Start();PresentationArt.AssignNpcPortraits(fresh);Assert.That(fresh.NpcPortraits,Is.Not.EquivalentTo(portraits));
            s.Respond("yard-ignore","unit-6");s.MoveParty("door-yard-to-mainhall");Work(s,"hack-door-mainhall-to-processing");
            Assert.That(MissionRoomActions.Build(s.State).Any(a=>a.Argument=="enter-code-door-mainhall-to-processing"),Is.False);
            s.MoveParty("door-mainhall-to-security");s.Respond("reynolds-routine","unit-6");s.MoveParty("door-security-to-office");s.Respond("mcguffin-mercenary-yes","unit-6");s.ContinueConversation();
            Work(s,"question-mcguffin");Work(s,"enter-security-code");
            Assert.That(MissionRoomActions.Build(s.State).Any(a=>a.Argument=="hack-security-terminal"||a.Argument=="destroy-security-terminal-tech"||a.Argument=="destroy-security-terminal-soldier"),Is.False);
            var replies=s.State.Base.Mission.Travel.Conversations.SelectMany(c=>c.Nodes).SelectMany(n=>n.Responses);
            Assert.That(replies.Single(r=>r.Id=="mcguffin-processing-correct").Profession,Is.EqualTo("TECHNICIAN"));Assert.That(replies.Single(r=>r.Id=="mcguffin-lab-correct").Profession,Is.EqualTo("SCIENTIST"));
            s.Engage("incident-office-guards");s.DisengageCombat();
            foreach(var id in new[]{"negotiate-mcguffin","intimidate-mcguffin"})Assert.That(MissionRoomActions.Build(s.State).Single(a=>a.Argument==id).ActorBlocker(s.State,id.StartsWith("negotiate")?"unit-46":"unit-6"),Is.Null);
        }
        [UnityTest] public IEnumerator BothMapsOrbitWhileTheirMinimapsPanWithoutChangingRotation()
        {
            RectTransform Rect(string name,Transform parent){var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;return rect;}
            var s=Start();s.Respond("yard-ignore","unit-6");var root=new GameObject("Orbit actual controls",typeof(RectTransform),typeof(Canvas));root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;root.AddComponent<GraphicRaycaster>();var events=EventSystem.current==null?new GameObject("Orbit test events",typeof(EventSystem)):null;
            try{
                var map=Rect("Mission orbit",root.transform);map.gameObject.AddComponent<MissionMapView>().Bind(s);yield return null;yield return null;
                float initialPitch=MissionMapNavigation.State(s).Pitch;var input=map.GetComponentsInChildren<MissionMapNavigation>().Single();input.OnDrag(new PointerEventData(EventSystem.current){delta=new Vector2(80,-100)});yield return null;var view=MissionMapNavigation.State(s);Assert.That(view.Yaw,Is.GreaterThan(0));Assert.That(view.Pitch,Is.LessThan(initialPitch));Assert.That(map.GetComponentInChildren<MapWorldSurface>().World.GetComponentsInChildren<MeshRenderer>().Length,Is.GreaterThan(0));
                var mini=map.GetComponentInChildren<MissionMiniMap>();var oldCenter=view.Center;float yaw=view.Yaw,pitch=view.Pitch;mini.OnDrag(new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,mini.transform.position)});yield return null;Assert.That(view.Center,Is.Not.EqualTo(oldCenter));Assert.That(view.Yaw,Is.EqualTo(yaw));Assert.That(view.Pitch,Is.EqualTo(pitch));
                foreach(var action in MissionRoomActions.Build(s.State).Where(a=>a.Operation==MissionRoomOperation.Move)){var anchor=s.State.Base.MissionMap.Doors.Single(d=>d.Id==action.Argument);string side=anchor.From==s.State.Expedition.StageId?anchor.FromDirection:anchor.ToDirection;Assert.That(action.Direction,Is.EqualTo(side=="WEST"?Vector2.left:side=="EAST"?Vector2.right:side=="NORTH"?Vector2.down:Vector2.up));}
                map.gameObject.SetActive(false);var baseMap=Rect("Base orbit",root.transform);baseMap.gameObject.AddComponent<RoomMapView>().Bind(s);yield return null;var board=baseMap.GetComponentsInChildren<Transform>().Single(t=>t.name=="Base floor grid");baseMap.GetComponentInChildren<MissionMapNavigation>().OnDrag(new PointerEventData(EventSystem.current){delta=new Vector2(100,-80)});var surface=baseMap.GetComponentInChildren<MapWorldSurface>();var rotation=surface.Camera.transform.rotation;Assert.That(Quaternion.Angle(rotation,Quaternion.Euler(60,0,0)),Is.GreaterThan(1));var before=surface.Camera.transform.position;var baseMini=baseMap.GetComponentInChildren<BaseMiniMap>();baseMini.OnDrag(new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,baseMini.transform.position)});Assert.That(surface.Camera.transform.rotation,Is.EqualTo(rotation));Assert.That(surface.Camera.transform.position,Is.Not.EqualTo(before));foreach(var room in s.State.Base.Rooms){var rect=(RectTransform)board.Find(room.Id);Assert.That(Vector2.Distance(rect.anchoredPosition,surface.Project(new Vector2(room.Col+room.Definition.Width*.5f,room.Row+room.Definition.Height*.5f),.05f)),Is.LessThan(.1f),room.Id+" label follows its room through orbit and pan");}LogAssert.NoUnexpectedReceived();
            }finally{UnityEngine.Object.Destroy(root);UnityEngine.Object.Destroy(events);}
        }
        [UnityTest] public IEnumerator RoomZeroHoverReferencesAndStickyConfirmationUseActualPartyControls()
        {
            var s=Start();s.Respond("yard-ignore","unit-6");s.MoveParty("door-yard-to-mainhall");Work(s,"hack-door-mainhall-to-processing");s.MoveParty("door-mainhall-to-processing");Work(s,"isolate-mining-power");Work(s,"hack-door-processing-to-lab");s.MoveParty("door-processing-to-lab");
            var path=Path.Combine(Path.GetTempPath(),"orionis-party-dock-"+Guid.NewGuid().ToString("N")+".json");var asset=new TextAsset(Json);var store=new FileCampaignSaveStore(path,new CampaignSaveCodec(Json));store.Save(new SavedSession(s.State,null));var root=new GameObject("Party dock actual controls");var b=root.AddComponent<PrototypeBootstrap>();b.Configure(asset,store);
            Button Button(string name)=>root.GetComponentsInChildren<Button>().Single(x=>x.name==name);
            Button Action(string id,string actor)=>Button("party-action-"+id+"-actor-"+actor);
            Text Details()=>root.GetComponentsInChildren<Text>().Single(t=>t.transform.parent.name=="Mission action details");
            void Reach(Button button){var scroll=button.GetComponentsInParent<ScrollRect>().First();Canvas.ForceUpdateCanvases();scroll.content.anchoredPosition=new Vector2(-Mathf.Clamp(button.GetComponent<RectTransform>().anchoredPosition.x-4,0,Mathf.Max(0,scroll.content.rect.width-scroll.viewport.rect.width)),0);Canvas.ForceUpdateCanvases();}
            void Raycast(Button button){Reach(button);var rect=(RectTransform)button.transform;var point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);Assert.That(hits.FirstOrDefault().gameObject?.GetComponentInParent<Button>(),Is.SameAs(button),button.name);}
            try
            {
                yield return null;Button("Load prototype").onClick.Invoke();yield return null;yield return null;
                Assert.That(root.GetComponentsInChildren<Transform>().Count(t=>t.name.StartsWith("Mission party card ")),Is.EqualTo(4));
                Assert.That(root.GetComponentsInChildren<MissionTargetReference>().Single(t=>t.TargetId=="room").ReferenceNumber,Is.Zero);
                Assert.That(root.GetComponentsInChildren<Text>().Single(t=>t.transform.parent.name=="Legend room name").text,Is.EqualTo("Analysis Lab"));
                Assert.That(root.GetComponentsInChildren<Text>().Single(t=>t.transform.parent.name=="Target reference list").text,Does.Not.Contain("SCT").And.Not.Contain("charge"));
                Assert.That(root.GetComponentsInChildren<Button>().Any(t=>t.name.StartsWith("map-action-")),Is.False,"The map contains reference markers, not action controls.");
                foreach(var actor in b.Session.State.Expedition.Party.Select(p=>p.UnitId))Assert.That(Action("group-search-analysis-lab",actor).GetComponent<MissionPartyActionButton>().ReferenceNumber,Is.Zero);
                var search=Action("group-search-analysis-lab","unit-6");Raycast(search);var start=b.Session.State.Clock.ElapsedTicks;search.onClick.Invoke();yield return null;
                Assert.That(b.Session.State.Expedition.Travel.Field.Work.Assignments.Count,Is.EqualTo(4));Button("party-abort-unit-6").onClick.Invoke();yield return null;Assert.That(b.Session.State.Expedition.Travel.Field.Work,Is.Null);Assert.That(b.Session.State.Clock.ElapsedTicks,Is.EqualTo(start));
                Action("group-search-analysis-lab","unit-6").onClick.Invoke();yield return null;Button("party-confirm-unit-6").onClick.Invoke();
                float deadline=Time.realtimeSinceStartup+20;
                while(b.Session.State.Expedition.Travel.Field.Work!=null&&Time.realtimeSinceStartup<deadline)yield return null;
                yield return null;yield return null;
                Assert.That(b.Session.State.Clock.ElapsedTicks,Is.EqualTo(start+20));
                var analyze=Action("action-characterize-lab-device","unit-25");var detach=Action("action-detach-lab-device","unit-25");Assert.That(analyze.interactable,Is.True);Assert.That(detach.interactable,Is.False);
                var reference=root.GetComponentsInChildren<MissionTargetReference>().Single(t=>t.TargetId=="lab-mounted-rifle-01").ReferenceNumber;Assert.That(analyze.GetComponent<MissionPartyActionButton>().ReferenceNumber,Is.EqualTo(reference));Assert.That(detach.GetComponent<MissionPartyActionButton>().ReferenceNumber,Is.EqualTo(reference));
                var marker=root.GetComponentsInChildren<MissionTargetReference>().Single(t=>t.TargetId=="lab-mounted-rifle-01");Assert.That(marker.GetComponent<Button>(),Is.Null);
                Assert.That(root.GetComponentsInChildren<MissionPartyActionButton>().Where(x=>x.ActionId=="action-detach-lab-device").Select(x=>x.ReferenceNumber),Is.All.EqualTo(reference));
                Assert.That(ColorUtility.TryParseHtmlString(b.Session.State.Base.Units.Single(u=>u.Id=="unit-25").Color,out var color),Is.True);Assert.That(analyze.GetComponent<MapActionHex>().BorderColor,Is.EqualTo(color));
                Raycast(analyze);ExecuteEvents.Execute(analyze.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerEnterHandler);Assert.That(Details().text,Does.Contain("Inspect this target").And.Contain("SCT1").And.Contain("3 min"));Assert.That(Details().text,Does.Not.Contain("ASGARD").And.Not.Contain("output diverges"));
                var card=(RectTransform)root.GetComponentsInChildren<Transform>().Single(t=>t.name=="Mission party card unit-25");var corners=new Vector3[4];card.GetWorldCorners(corners);var detailCorners=new Vector3[4];Details().rectTransform.GetWorldCorners(detailCorners);Assert.That(detailCorners[1].y,Is.LessThan(corners[0].y));
                var point=analyze.transform.position;var original=b.Session.State.Expedition.Party.Single(u=>u.UnitId=="unit-25").Tools.Single(t=>t.Services.Contains("SCT1")).Charges;start=b.Session.State.Clock.ElapsedTicks;analyze.onClick.Invoke();yield return null;yield return null;
                Assert.That(Button("party-confirm-unit-25").transform.position,Is.EqualTo(point));Assert.That(b.Session.State.Clock.ElapsedTicks,Is.EqualTo(start));Assert.That(b.Session.State.Expedition.Travel.Field.Work.ActorId,Is.EqualTo("unit-25"));
                Button("Save prototype").onClick.Invoke();Button("Load prototype").onClick.Invoke();yield return null;yield return null;
                Assert.That(Button("party-confirm-unit-25").transform.position,Is.EqualTo(point));Assert.That(root.GetComponentsInChildren<MissionTargetReference>().Single(t=>t.TargetId=="lab-mounted-rifle-01").ReferenceNumber,Is.EqualTo(reference));
                Raycast(Button("party-abort-unit-25"));Button("party-abort-unit-25").onClick.Invoke();yield return null;Assert.That(b.Session.State.Expedition.Travel.Field.Work,Is.Null);Assert.That(b.Session.State.Clock.ElapsedTicks,Is.EqualTo(start));Assert.That(b.Session.State.Expedition.Party.Single(u=>u.UnitId=="unit-25").Tools.Single(t=>t.Services.Contains("SCT1")).Charges,Is.EqualTo(original));
                Action("action-characterize-lab-device","unit-25").onClick.Invoke();yield return null;Button("party-confirm-unit-25").onClick.Invoke();
                deadline=Time.realtimeSinceStartup+20;
                while(b.Session.State.Expedition.Travel.Field.Work!=null&&Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(b.Session.State.Clock.ElapsedTicks,Is.EqualTo(start+1));Assert.That(b.Session.State.Expedition.Party.Single(u=>u.UnitId=="unit-25").Tools.Single(t=>t.Services.Contains("SCT1")).Charges,Is.EqualTo(original-1));Assert.That(MissionField.Records(b.Session.State,true).Count(),Is.EqualTo(1));
                LogAssert.NoUnexpectedReceived();
            }finally{UnityEngine.Object.Destroy(root);UnityEngine.Object.Destroy(asset);if(File.Exists(path))File.Delete(path);}
        }
        [UnityTest] public IEnumerator DialogueUsesPartyConfirmAndDoorsMoveWithoutActorChoice()
        {
            var s=Start();var path=Path.Combine(Path.GetTempPath(),"orionis-party-dialogue-"+Guid.NewGuid().ToString("N")+".json");var asset=new TextAsset(Json);var store=new FileCampaignSaveStore(path,new CampaignSaveCodec(Json));store.Save(new SavedSession(s.State,null));var root=new GameObject("Party dialogue controls");var b=root.AddComponent<PrototypeBootstrap>();b.Configure(asset,store);
            Button Button(string name)=>root.GetComponentsInChildren<Button>().Single(x=>x.name==name);
            try{
                yield return null;Button("Load prototype").onClick.Invoke();yield return null;yield return null;long tick=b.Session.State.Clock.ElapsedTicks;var node=b.Session.State.Expedition.Travel.NodeId;
                Assert.That(root.GetComponentsInChildren<Transform>().Any(t=>t.name=="Guard speech bubble"),Is.True);Assert.That(root.GetComponentsInChildren<Button>().Any(t=>t.name.StartsWith("Choose response ")),Is.False);Button("party-action-response-yard-diplomat-smalltalk-actor-unit-46").onClick.Invoke();yield return null;Button("party-abort-unit-46").onClick.Invoke();yield return null;Assert.That(b.Session.State.Expedition.Travel.NodeId,Is.EqualTo(node));Assert.That(b.Session.State.Expedition.Travel.Knowledge,Does.Not.Contain("reynolds-is-security-supervisor"));
                Button("party-action-response-yard-diplomat-smalltalk-actor-unit-46").onClick.Invoke();yield return null;Button("party-confirm-unit-46").onClick.Invoke();yield return null;yield return null;
                Assert.That(b.Session.State.Expedition.Travel.Knowledge,Does.Contain("reynolds-is-security-supervisor"));Assert.That(root.GetComponentsInChildren<Button>().Count(x=>x.name.StartsWith("party-continue-")),Is.EqualTo(4));Assert.That(root.GetComponentsInChildren<Image>().Any(x=>x.name=="NPC profile portrait guard-yard-01"),Is.True);Button("party-continue-unit-6").onClick.Invoke();yield return null;yield return null;Assert.That(b.Session.State.Expedition.Travel.SceneId,Is.Null);Assert.That(b.Session.State.Clock.ElapsedTicks,Is.EqualTo(tick));
                Assert.That(root.GetComponentsInChildren<MissionPartyActionButton>().Any(t=>t.ActionId.StartsWith("move-")),Is.False);Button("map-target-door-yard-to-mainhall").onClick.Invoke();yield return null;yield return null;Assert.That(b.Session.State.Expedition.StageId,Is.EqualTo("stage-main-hall"));Assert.That(b.Session.State.Clock.ElapsedTicks,Is.EqualTo(tick+1));LogAssert.NoUnexpectedReceived();
            }finally{UnityEngine.Object.Destroy(root);UnityEngine.Object.Destroy(asset);if(File.Exists(path))File.Delete(path);}
        }
    }
}
#endif
