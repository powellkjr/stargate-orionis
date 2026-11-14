#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Orionis.Application;
using Orionis.Domain;
using Orionis.Infrastructure;
using Orionis.Presentation;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
namespace Orionis.Tests
{
    public sealed class OffworldFollowthroughTests
    {
        private sealed class MemoryStore:ICampaignSaveStore
        {
            private readonly CampaignSaveCodec codec;private string value;
            public MemoryStore(string json){codec=new CampaignSaveCodec(json);}
            public void Save(SavedSession s){value=codec.Serialize(s);}
            public SavedSession Load()=>codec.Deserialize(value);
        }
        private GameObject root;private TextAsset asset;
        private Button Button(string name)=>root.GetComponentsInChildren<Button>().Single(b=>b.name==name);
        private IEnumerator Click(string name){var toggle=root.GetComponentsInChildren<Toggle>().SingleOrDefault(t=>t.name==name);if(toggle!=null){Assert.That(toggle.interactable,Is.True,name);toggle.isOn=!toggle.isOn;}else{var button=Button(name);Assert.That(button.interactable,Is.True,name);button.onClick.Invoke();}yield return null;yield return null;}
        private IEnumerator Action(string name,string actor="unit-6"){yield return Click("party-action-"+name+"-actor-"+actor);yield return Click("party-confirm-"+actor);var pool=root.GetComponent<OffworldCharacterPool>();float deadline=Time.realtimeSinceStartup+60;while(pool!=null&&pool.Approaching(actor)&&Time.realtimeSinceStartup<deadline)yield return null;Assert.That(pool==null||!pool.Approaching(actor),Is.True,"Keyed approach must finish.");yield return null;yield return null;}
        private IEnumerator Move(string door){yield return Click("map-target-"+door);}
        private IEnumerator Start(MemoryStore store)
        {
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Orionis/Scenes/Bootstrap.unity",new LoadSceneParameters(LoadSceneMode.Single));
            UnityEngine.Object.Destroy(UnityEngine.Object.FindAnyObjectByType<PrototypeBootstrap>().gameObject);yield return null;
            root=new GameObject("Offworld follow-through actual controls");root.AddComponent<PrototypeBootstrap>().Configure(asset,store);yield return null;yield return null;
        }
        private IEnumerator Capture(string name){Directory.CreateDirectory("../../artwork/game-3d-proof");ScreenCapture.CaptureScreenshot(Path.GetFullPath("../../artwork/game-3d-proof/"+name+".png"));yield return null;yield return null;}
        [UnityTest] public IEnumerator OfficeDoorWalksToProcessingAndLabSearchUsesVisibleStations()
        {
            asset=new TextAsset(File.ReadAllText("Assets/Orionis/Data/Generated/bootstrap.json"));
            var fixture=new CampaignSession(new CampaignState(BootstrapReader.Read(asset.text),new RandomState(1,1)),null);
            var party=new[]{"unit-6","unit-25","unit-37","unit-46"};
            fixture.Deploy(party);
            fixture.ChooseGate(false);
            fixture.MoveParty("door-gate-to-yard");
            fixture.Respond("yard-ignore","unit-6");
            fixture.MoveParty("door-yard-to-mainhall");
            fixture.MoveParty("door-mainhall-to-security");
            fixture.Respond("reynolds-routine","unit-6");
            fixture.MoveParty("door-security-to-office");
            fixture.Respond("mcguffin-mercenary-yes","unit-6");
            fixture.ContinueConversation();
            var store=new MemoryStore(asset.text);
            store.Save(fixture.Capture());
            try
            {
                root=new GameObject("Equipment anchors test");
                var bootstrap=root.AddComponent<PrototypeBootstrap>();
                bootstrap.Configure(asset,store,false);
                yield return null;
                yield return null;
                yield return Click("Load prototype");
                var session=bootstrap.Session;
                var pool=root.GetComponent<OffworldCharacterPool>();
                var positions=party.Select(id=>{Assert.That(pool.TryPosition(id,out var point),Is.True);return point;}).ToArray();
                Button("map-target-door-processing-to-office").onClick.Invoke();
                var room=session.State.Base.MissionMap.Stages.Single(stage=>stage.Id=="stage-processing");
                bool InProcessing(Vector2 point)=>room.Cells.Any(cell=>cell.X==Mathf.FloorToInt(point.x)&&cell.Y==Mathf.FloorToInt(point.y));
                float deadline=Time.realtimeSinceStartup+25;
                do
                {
                    yield return null;
                    for(int index=0;index<party.Length;index++)
                    {
                        Assert.That(pool.TryPosition(party[index],out var point),Is.True);
                        Assert.That(Vector2.Distance(positions[index],point),Is.LessThanOrEqualTo(.41f),party[index]+" must walk each frame.");
                        positions[index]=point;
                    }
                }while((!positions.All(InProcessing)||party.Any(pool.Approaching))&&Time.realtimeSinceStartup<deadline);
                Assert.That(positions.All(InProcessing),Is.True);
                Assert.That(party.Any(pool.Approaching),Is.False);
                void AssertProp(string id)
                {
                    var surface=root.GetComponentInChildren<MapWorldSurface>();
                    var furniture=KeyedMissionLocations.Find(session.State,id);
                    Assert.That(furniture,Is.Not.Null,id);
                    var point=surface.Position(KeyedMissionLocations.Point(session.State,furniture));
                    Assert.That(surface.World.Cast<Transform>().Count(prop=>prop.name.StartsWith("Mission object art ",StringComparison.Ordinal)&&
                        Vector2.Distance(new Vector2(prop.position.x,prop.position.z),new Vector2(point.x,point.z))<.01f),Is.EqualTo(1),id);
                }
                AssertProp("supply-cache-01");
                var code=MissionRoomActions.Build(session.State).Single(action=>action.Id=="action-enter-code-door-processing-to-lab");
                yield return Action(code.Id,code.Actors(session.State).First(actor=>code.ActorBlocker(session.State,actor)==null));
                yield return Move("door-processing-to-lab");
                AssertProp("lab-search-station-3");
                yield return Click("party-action-group-search-analysis-lab-actor-unit-6");
                var work=session.State.Expedition.Travel.Field.Work;
                Assert.That(work.Assignments.Count,Is.EqualTo(4));
                deadline=Time.realtimeSinceStartup+30;
                while(work.Assignments.Any(assignment=>pool.Approaching(assignment.ActorId))&&Time.realtimeSinceStartup<deadline)yield return null;
                foreach(var assignment in work.Assignments)
                {
                    string target=MissionRoomActions.WorkTarget(session.State,assignment.RecipeId);
                    var key=KeyedMissionLocations.Find(session.State,target,true);
                    Assert.That(key,Is.Not.Null,assignment.RecipeId);
                    Assert.That(pool.TryPosition(assignment.ActorId,out var point),Is.True);
                    Assert.That(Vector2.Distance(point,KeyedMissionLocations.Point(session.State,key)),Is.LessThan(.45f),target);
                }
                yield return Click("party-confirm-unit-6");
                Assert.That(MissionField.GroupCompleted(session.State,"search-analysis-lab"),Is.True);
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                if(root!=null)UnityEngine.Object.Destroy(root);
                if(asset!=null)UnityEngine.Object.Destroy(asset);
            }
        }
        [UnityTest] public IEnumerator QueuedDoorsDeliverAllFourActorsAndCompleteTheReynoldsReply()
        {
            asset=new TextAsset(File.ReadAllText("Assets/Orionis/Data/Generated/bootstrap.json"));
            var fixture=new CampaignSession(new CampaignState(BootstrapReader.Read(asset.text),new RandomState(1,1)),null);
            var party=new[]{"unit-2","unit-12","unit-25","unit-54"};
            fixture.Deploy(party);
            fixture.ChooseGate(false);
            fixture.MoveParty("door-gate-to-yard");
            fixture.Respond("yard-ignore","unit-2");
            var store=new MemoryStore(asset.text);
            store.Save(fixture.Capture());
            try
            {
                root=new GameObject("Door follow-through test");
                var bootstrap=root.AddComponent<PrototypeBootstrap>();
                bootstrap.Configure(asset,store,false);
                yield return null;
                yield return null;
                yield return Click("Load prototype");
                yield return Move("door-yard-to-mainhall");
                yield return Move("door-mainhall-to-security");
                Assert.That(bootstrap.Session.State.Expedition.Travel.NodeId,Is.EqualTo("reynolds-start"));
                yield return Action("response-reynolds-routine","unit-12");
                Assert.That(bootstrap.Session.State.Expedition.Travel.NodeId,Is.Not.EqualTo("reynolds-start"));
                var pool=root.GetComponent<OffworldCharacterPool>();
                var state=bootstrap.Session.State;
                var floor=state.Base.MissionMap.Stages.Single(room=>room.Id==state.Expedition.StageId).Cells;
                bool InRoom(string actor)=>pool.TryPosition(actor,out var point)&&floor.Any(cell=>cell.X==Mathf.FloorToInt(point.x)&&cell.Y==Mathf.FloorToInt(point.y));
                float deadline=Time.realtimeSinceStartup+25;
                while(party.Any(actor=>!InRoom(actor)||pool.Approaching(actor))&&Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(party.All(InRoom),Is.True,"Every rendered actor must reach Security Hall.");
                Assert.That(party.Any(pool.Approaching),Is.False,"Every actor must settle after the doorway queue.");
                foreach(var actor in party)
                {
                    var heading=pool.transform.Find("Offworld render "+actor);
                    Assert.That(heading,Is.Not.Null);
                    var animator=heading.GetComponentInChildren<Animator>();
                    var shoulders=animator.GetBoneTransform(HumanBodyBones.RightUpperArm).position-animator.GetBoneTransform(HumanBodyBones.LeftUpperArm).position;
                    var spine=animator.GetBoneTransform(HumanBodyBones.Head).position-animator.GetBoneTransform(HumanBodyBones.Hips).position;
                    Assert.That(Vector3.Dot(Vector3.Cross(shoulders,spine).normalized,heading.forward),Is.GreaterThan(.5f),actor+" faces its map heading.");
                }
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                if(root!=null)UnityEngine.Object.Destroy(root);
                if(asset!=null)UnityEngine.Object.Destroy(asset);
            }
        }
        [UnityTest] public IEnumerator DownedYardGuardsExposeSeparateSecureHexesAndCapturedDetails()
        {
            asset=new TextAsset(File.ReadAllText("Assets/Orionis/Data/Generated/bootstrap.json"));var s=new CampaignSession(new CampaignState(BootstrapReader.Read(asset.text),new RandomState(1,1)),null);s.Deploy(new[]{"unit-6","unit-25","unit-37","unit-46"});s.ChooseGate(false);s.MoveParty("door-gate-to-yard");s.Respond("yard-ignore","unit-6");s.Engage("incident-yard-guards");for(int n=0;n<100&&MissionCombat.Active(s.State)!=null;n++)s.AdvanceCombatRound();Assert.That(MissionCombat.Active(s.State),Is.Null);
            var store=new MemoryStore(asset.text);store.Save(new SavedSession(s.State,null));
            try{
                yield return Start(store);yield return Click("Load prototype");var live=root.GetComponent<PrototypeBootstrap>().Session;long before=live.State.Clock.ElapsedTicks;
                foreach(var id in new[]{"guard-yard-01","guard-yard-02"}){var action=MissionRoomActions.Build(live.State).Single(a=>a.Id=="action-restrain-"+id);Assert.That(action.Target,Is.EqualTo(id));Assert.That(MissionPartyDock.Skill(action),Is.EqualTo("Secure"));Assert.That(Button("party-action-"+action.Id+"-actor-unit-6").interactable,Is.True);}
                yield return Action("action-restrain-guard-yard-01");Assert.That(live.State.Clock.ElapsedTicks,Is.EqualTo(before+1));Assert.That(MissionCombat.GuardState(live.State,"guard-yard-01","NEUTRAL"),Is.EqualTo("CAPTURED"));Assert.That(MissionCombat.GuardState(live.State,"guard-yard-02","NEUTRAL"),Is.EqualTo("DOWN"));
                yield return Click("Captives and Loot");yield return Click("Manifest people");yield return Click("manifest-person/guard-yard-01");Assert.That(root.GetComponentsInChildren<ScrollRect>().Single(v=>v.name=="Manifest selected details").GetComponentInChildren<Text>().text,Does.Contain("Captured in Outer Yard"));LogAssert.NoUnexpectedReceived();
            }finally{if(root!=null)UnityEngine.Object.Destroy(root);if(asset!=null)UnityEngine.Object.Destroy(asset);}
        }
        [UnityTest] public IEnumerator CaptivesLootNavigationShowsMarkedObjectsWithoutAdvancingTheMission()
        {
            asset=new TextAsset(File.ReadAllText("Assets/Orionis/Data/Generated/bootstrap.json"));var s=new CampaignSession(new CampaignState(BootstrapReader.Read(asset.text),new RandomState(1,1)),null);s.Deploy(new[]{"unit-6","unit-25","unit-37","unit-46"});s.ChooseGate(false);s.MoveParty("door-gate-to-yard");s.Respond("yard-ignore","unit-6");s.MoveParty("door-yard-to-mainhall");
            void Work(string id){var c=MissionField.Candidates(s.State,MissionField.Requirements(s.State,id)).First();s.StartFieldWork(id,c.ActorId,c.ToolId);s.AdvanceFieldWork();}
            Work("hack-door-mainhall-to-processing");s.MoveParty("door-mainhall-to-processing");Work("isolate-mining-power");Work("recover-advanced-component");long tick=s.State.Clock.ElapsedTicks;var store=new MemoryStore(asset.text);store.Save(new SavedSession(s.State,null));
            try{yield return Start(store);yield return Click("Load prototype");yield return Click("Captives and Loot");Assert.That(root.GetComponentInChildren<MissionManifestPanel>(),Is.Not.Null);yield return Click("manifest-loot/advanced-component-01");var details=root.GetComponentsInChildren<ScrollRect>().Single(v=>v.name=="Manifest selected details").GetComponentInChildren<Text>().text;Assert.That(details,Does.Contain("Marked for extraction").And.Contain("Processing"));Assert.That(details,Does.Not.Contain("ELECTROMAGNETIC"));yield return Click("Close mission manifest");var live=root.GetComponent<PrototypeBootstrap>().Session;Assert.That(live.State.Clock.ElapsedTicks,Is.EqualTo(tick));Assert.That(live.State.Expedition.StageId,Is.EqualTo("stage-processing"));Assert.That(root.GetComponentInChildren<MissionMapView>(),Is.Not.Null);LogAssert.NoUnexpectedReceived();}
            finally{if(root!=null)UnityEngine.Object.Destroy(root);if(asset!=null)UnityEngine.Object.Destroy(asset);}
        }
        [UnityTest] public IEnumerator LastTransmissionRunsThroughActualMissionCardsAndExtractionControls()
        {
            asset=new TextAsset(File.ReadAllText("Assets/Orionis/Data/Generated/bootstrap.json"));var store=new MemoryStore(asset.text);
            try{
                yield return Start(store);yield return Click("Base Mission toggle");yield return Click("Select mission last-transmission-001");
                foreach(var id in new[]{"unit-6","unit-25","unit-37","unit-46"})root.GetComponentsInChildren<Toggle>().Single(t=>t.name=="Select "+id).isOn=true;
                yield return Click("Deploy mission");yield return Action("Close Gate");yield return Move("relay-door-gate-trail");yield return Move("relay-door-trail-courtyard");yield return Action("response-arrival-acknowledge");yield return Action("talk-relay-dialogue-rhel");yield return Action("response-rhel-negotiate","unit-46");yield return Click("party-continue-unit-6");
                yield return Move("relay-door-courtyard-shelter");yield return Action("talk-relay-dialogue-taren");yield return Action("response-taren-plan");yield return Click("party-continue-unit-6");yield return Action("action-relay-stabilize-taren","unit-37");
                yield return Move("relay-door-courtyard-shelter");yield return Move("relay-door-courtyard-control");yield return Action("action-relay-verify-log","unit-25");yield return Action("action-relay-secure-log");yield return Action("action-relay-enter-service-code");yield return Move("relay-door-control-generator");yield return Action("talk-relay-dialogue-vessa");yield return Action("response-vessa-plan");yield return Click("party-continue-unit-6");yield return Capture("last-transmission-playable");yield return Action("action-relay-evacuate-vessa");
                yield return Move("relay-door-control-generator");yield return Move("relay-door-courtyard-control");yield return Move("relay-door-courtyard-shelter");yield return Action("action-relay-evacuate-taren");yield return Move("relay-door-courtyard-shelter");yield return Move("relay-door-trail-courtyard");yield return Move("relay-door-gate-trail");yield return Action("Redial Gate");yield return Action("Extract to SGC");yield return Click("Confirm extraction to SGC");
                var s=root.GetComponent<PrototypeBootstrap>().Session;Assert.That(s.State.Expedition.Travel.Field.Subjects.Count(x=>x.Evacuation=="EXTRACTED"),Is.EqualTo(2));Assert.That(s.State.Cargo.Single().Id,Is.EqualTo("relay-transmission-log-01"));yield return Click("Save prototype");yield return Click("Load prototype");Assert.That(s.MissionResults.Single().MissionId,Is.EqualTo("last-transmission-001"));yield return Capture("last-transmission-debrief");LogAssert.NoUnexpectedReceived();
            }finally{if(root!=null)UnityEngine.Object.Destroy(root);if(asset!=null)UnityEngine.Object.Destroy(asset);}
        }
        [UnityTest] public IEnumerator WarehousePropsRenderInExistingMissingOperativeProcessingStage()
        {
            asset=new TextAsset(File.ReadAllText("Assets/Orionis/Data/Generated/bootstrap.json"));var s=new CampaignSession(new CampaignState(BootstrapReader.Read(asset.text),new RandomState(1,1)),null);s.Deploy(new[]{"unit-6","unit-25","unit-37","unit-46"});s.ChooseGate(false);s.MoveParty("door-gate-to-yard");s.Respond("yard-ignore","unit-6");s.MoveParty("door-yard-to-mainhall");var a=MissionField.Candidates(s.State,MissionField.Requirements(s.State,"hack-door-mainhall-to-processing")).First();s.StartFieldWork("hack-door-mainhall-to-processing",a.ActorId,a.ToolId);s.AdvanceFieldWork();s.MoveParty("door-mainhall-to-processing");var store=new MemoryStore(asset.text);store.Save(new SavedSession(s.State,null));
            try{yield return Start(store);yield return Click("Load prototype");var surface=root.GetComponentInChildren<MapWorldSurface>();var props=surface.World.GetComponentsInChildren<Transform>();Assert.That(props.Count(t=>t.name=="Map art cargo-scanner__military"),Is.EqualTo(1));Assert.That(props.Count(t=>t.name=="Map art fabrication-workbench__military"),Is.EqualTo(1));Assert.That(props.Single(t=>t.name=="Map art cargo-scanner__military").GetComponentsInChildren<Collider>().All(c=>!c.enabled),Is.True);yield return Capture("warehouse-processing-mission");LogAssert.NoUnexpectedReceived();}
            finally{if(root!=null)UnityEngine.Object.Destroy(root);if(asset!=null)UnityEngine.Object.Destroy(asset);}
        }
        [UnityTest] public IEnumerator ResourceRailAndStatusAreScrollableAndWarehousePackRendersInTheBase()
        {
            asset=new TextAsset(File.ReadAllText("Assets/Orionis/Data/Generated/bootstrap.json"));var data=BootstrapReader.Read(asset.text);var d=data.ResourceProcessing;var item=new RecoveredItem(d.InstanceId,d.InstanceId,data.Mission.Id,0,d.Payload,null,resourceWork:new RecipeWorkState(d.Bubbles.Select(_=>new ClearingBubbleWork())));var state=new CampaignState(data,new RandomState(1,1),cargo:new[]{item});var s=new CampaignSession(state,null);s.AdmitResourceCache(item.Id,"r2");s.AssignUnit("unit-25","r2");s.AssignUnit("unit-6","r2");for(int i=0;i<3;i++)s.AdvanceOneTick();var store=new MemoryStore(asset.text);store.Save(new SavedSession(s.State,null));
            try{
                yield return Start(store);yield return Click("Load prototype");var art=Resources.Load<GameMapArt>("GameMapArt/catalog");Assert.That(art.alternatives.Length,Is.EqualTo(43));var surface=root.GetComponentInChildren<MapWorldSurface>();Assert.That(surface.World.GetComponentsInChildren<Transform>().Any(t=>t.name=="Map art storage-rack__military"),Is.True);yield return Capture("warehouse-base");root.GetComponent<PrototypeBootstrap>().OpenReceiving();yield return null;yield return null;Canvas.ForceUpdateCanvases();
                var panel=root.GetComponentInChildren<CargoPanel>();var scroll=panel.GetComponentsInChildren<ScrollRect>().Single(v=>v.name=="Cargo physical details");var inventory=panel.GetComponentsInChildren<ScrollRect>().Single(v=>v.name=="Cargo item viewport");var rail=inventory.GetComponentInChildren<InspectionProgressView>();var status=scroll.GetComponentsInChildren<Text>().Single(t=>t.transform.parent.name=="Resource blocker");var corners=new Vector3[4];status.rectTransform.GetWorldCorners(corners);Assert.That(status.text,Is.Not.Empty);Assert.That(scroll.content.rect.height,Is.GreaterThan(scroll.viewport.rect.height));Assert.That(status.rectTransform.rect.height,Is.GreaterThanOrEqualTo(status.preferredHeight));Assert.That(rail,Is.Not.Null);Assert.That(rail.transform.parent.name,Is.EqualTo("cargo-"+item.Id));Assert.That(scroll.GetComponentInChildren<InspectionProgressView>(),Is.Null,"Progress lives on the object card.");Assert.That(inventory.viewport.anchorMin.y,Is.LessThan(.2f),"Inventory uses the full left column.");yield return Capture("resource-processing-scroll");scroll.verticalNormalizedPosition=0;yield return null;Assert.That(scroll.content.anchoredPosition.y,Is.GreaterThan(0));LogAssert.NoUnexpectedReceived();
            }finally{if(root!=null)UnityEngine.Object.Destroy(root);if(asset!=null)UnityEngine.Object.Destroy(asset);}
        }
    }
}
#endif
