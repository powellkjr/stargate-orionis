using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Orionis.Application;
using Orionis.Domain;
using Orionis.Infrastructure;
using Orionis.Presentation;
using Orionis.Presentation.Navigation;
using UnityEngine;
namespace Orionis.Tests
{
    public sealed class KeyedMovementTests
    {
        private CampaignState State(){var s=new CampaignSession(new CampaignState(BootstrapReader.Read(File.ReadAllText("Assets/Orionis/Data/Generated/bootstrap.json")),new RandomState(1,1)),null);s.Deploy(new[]{"unit-6","unit-25","unit-37","unit-46"});s.ChooseGate(false);return s.State;}
        private JObject Load(){var value=JObject.Parse(File.ReadAllText("Assets/Orionis/Resources/GameMapArt/mission-locations.json"));typeof(KeyedMissionLocations).GetField("data",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,value);return (JObject)value["missions"]["missing-operative-001"];}
        [Test] public void BlockedApproachRecoversToClearFloorWithoutChangingCampaignState()
        {
            Load();
            var state=State();
            var stage=state.Base.MissionMap.Stages.Single(room=>room.Id==state.Expedition.StageId);
            var nav=KeyedMissionLocations.Navigation(state);
            var layout=new ActorRoomLayout(nav,stage.Cells.Select(cell=>new Vector2Int(cell.X,cell.Y)));
            var start=new Vector2(8.875f,8.875f);
            var target=new Vector2(9.375f,8.875f);
            var motion=new OffworldCharacterPool.Motion();
            motion.Move("blocked",start,0,state);
            motion.Move("blocked",target,0,state);
            var blocker=KeyedMissionLocations.Motion(state,target,0);
            var actors=new[]{motion.Local,blocker};
            bool recovered=false;
            for(int frame=0;frame<400&&!recovered;frame++)
            {
                ActorAvoidance.Step(actors,.02f);
                recovered=motion.RecoverStalledTravel(state,.02f,point=>layout.FindRecoveryPosition(point,new[]{blocker.Position}));
                if(frame<100)Assert.That(recovered,Is.False,"Normal short yields should still use avoidance.");
            }
            Assert.That(recovered,Is.True);
            Assert.That(motion.Approaching,Is.False);
            Assert.That(nav.CanStand(motion.Position(0)),Is.True);
            Assert.That(Vector2.Distance(motion.Position(0),blocker.Position),Is.GreaterThanOrEqualTo(ActorAvoidance.Separation));
            Assert.That(motion.Target,Is.EqualTo(target),"A redraw must not retry the failed cosmetic path.");
        }
        [Test] public void ActorFinishesAnOppositeFacingTurnAfterWalkingForwardToTheMarker()
        {
            var cells=Enumerable.Range(0,4).Select(x=>new Vector2Int(x,0));
            var motion=new DestinationActorMotion(cells,new Vector2(.5f,.5f),90);
            motion.GoTo(new Vector2(2.5f,.5f),270);
            for(int frame=0;frame<500&&motion.State!=DestinationActorMotion.MotionState.Arrived;frame++)
            {
                motion.Step(.02f);
                if(motion.State==DestinationActorMotion.MotionState.Moving)
                    Assert.That(Mathf.Abs(Mathf.DeltaAngle(90,motion.Facing)),Is.LessThanOrEqualTo(60.01f));
            }
            Assert.That(motion.State,Is.EqualTo(DestinationActorMotion.MotionState.Arrived));
            Assert.That(motion.Facing,Is.EqualTo(270));
        }
        [Test] public void YardPartyQueuesThroughBothDoorsBeforeApproachingReynolds()
        {
            Load();
            var session=new CampaignSession(State(),null);
            session.MoveParty("door-gate-to-yard");
            session.Respond("yard-ignore","unit-6");
            const string scope="door-regression";
            var starts=new[]{new Vector2(9.5575f,5.65525f),new Vector2(9.7375f,5.862f),new Vector2(9.455f,5.851f),new Vector2(9.525f,6.17f)};
            var party=starts.Select(point=>{var motion=new OffworldCharacterPool.Motion();motion.Move(scope,point,0,session.State);return motion;}).ToArray();
            ActorRoomLayout Layout()
            {
                var state=session.State;
                var cells=state.Base.MissionMap.Stages.Single(r=>r.Id==state.Expedition.StageId).Cells;
                var doors=state.Base.MissionMap.Doors.Where(d=>d.From==state.Expedition.StageId||d.To==state.Expedition.StageId)
                    .Select(d=>KeyedMissionLocations.Door(state,d.Id)).Select(d=>d.From==state.Expedition.StageId?d.FromCell:d.ToCell);
                return new ActorRoomLayout(KeyedMissionLocations.Navigation(state),cells.Select(c=>new Vector2Int(c.X,c.Y)),doors.Select(c=>new Vector2(c.X+.5f,c.Y+.5f)));
            }
            session.MoveParty("door-yard-to-mainhall");
            var hall=Layout();
            for(int n=0;n<party.Length;n++)party[n].Move(scope,hall.Reserve("party"+n,Vector2.zero,true),0,session.State);
            session.MoveParty("door-mainhall-to-security");
            var security=Layout();
            var stateAfterDoors=session.State;
            var npcIds=new[]{"guard-security-01","guard-security-02","reynolds-01"};
            var npcs=npcIds.Select(id=>KeyedMissionLocations.Motion(stateAfterDoors,security.Reserve(id,KeyedMissionLocations.ActorPoint(stateAfterDoors,id,Vector2.zero)),0)).ToArray();
            for(int n=0;n<party.Length;n++)party[n].Move(scope,security.Reserve("party"+n,Vector2.zero,true),0,stateAfterDoors);
            Assert.That(security.TryApproach(npcs[2].Position,party[1].Target,0,security.Positions.Where(p=>p.Key!="party1").Select(p=>p.Value),out var approach,out var heading),Is.True);
            party[1].Move(scope,approach,0,stateAfterDoors,heading);
            Assert.That(party.Select(m=>m.Position(0)),Is.EqualTo(starts),"Retargeting a reply must retain physical positions and both doorway legs.");
            Assert.That(party.All(m=>m.Local!=null&&!m.Local.AllowsDetours),Is.True);
            var visitedMainHall=new bool[party.Length];
            for(int frame=0;frame<1800&&party.Any(m=>m.Approaching);frame++)
            {
                foreach(var motion in party)motion.EnterDestinationRoom(stateAfterDoors,npcs.Select(npc=>npc.Position));
                ActorAvoidance.Step(party.Select(m=>m.Local).Concat(npcs).ToArray(),.02f);
                for(int n=0;n<party.Length;n++)visitedMainHall[n]|=KeyedMissionLocations.Navigation(stateAfterDoors,"stage-main-hall").CanStand(party[n].Position(0));
            }
            Assert.That(visitedMainHall,Is.All.True);
            Assert.That(party.All(m=>!m.Approaching),Is.True,string.Join(" | ",party.Select(m=>m.Position(0).ToString("F4")+" "+m.Local.State+" yield="+m.Local.IsYielding+" detour="+m.Local.AllowsDetours+" -> "+string.Join(",",m.Local.RemainingRoute.Take(4))))+" NPCs "+string.Join(",",npcs.Select(n=>n.Position)));
            Assert.That(party[1].Position(0),Is.EqualTo(approach));
            session.Respond("reynolds-routine","unit-25");
            Assert.That(session.State.Expedition.Travel.NodeId,Is.Not.EqualTo("reynolds-start"));
        }
        [Test] public void EarlierRoomGeometrySaveLoadsIntoDoubledRoomsWithoutResettingTheExpedition()
        {
            string current=File.ReadAllText("Assets/Orionis/Data/Generated/bootstrap.json");var old=JObject.Parse(current);
            void Compress(JObject map){map["width"]=(int)map["width"]/2;foreach(var stage in map["stages"].OfType<JObject>()){var cells=stage["cells"].OfType<JObject>().Select(c=>new{x=(int)c["x"]/2,y=(int)c["y"]}).Distinct();stage["cells"]=JArray.FromObject(cells);}foreach(var door in map["doors"].OfType<JObject>())foreach(string end in new[]{"fromCell","toCell"})door[end]["x"]=(int)door[end]["x"]/2;}
            Compress((JObject)old["missionMap"]);foreach(var package in old["missionPackages"].OfType<JObject>())Compress((JObject)package["missionMap"]);
            string original=old.ToString();var session=new CampaignSession(new CampaignState(BootstrapReader.Read(original),new RandomState(1,1)),null);session.Deploy(new[]{"unit-6","unit-25","unit-37","unit-46"});session.ChooseGate(false);session.MoveParty("door-gate-to-yard");
            var saved=new CampaignSaveCodec(original).Serialize(new SavedSession(session.State,null));var loaded=new CampaignSaveCodec(current).Deserialize(saved).Campaign;
            Assert.That(loaded.Expedition.StageId,Is.EqualTo(session.State.Expedition.StageId));Assert.That(loaded.Clock.ElapsedTicks,Is.EqualTo(session.State.Clock.ElapsedTicks));Assert.That(loaded.Expedition.StartedTick,Is.EqualTo(session.State.Expedition.StartedTick));Assert.That(loaded.Expedition.Party.Select(p=>p.UnitId),Is.EqualTo(session.State.Expedition.Party.Select(p=>p.UnitId)));Assert.That(loaded.Base.MissionMap.Stages.Sum(r=>r.Cells.Count),Is.EqualTo(session.State.Base.MissionMap.Stages.Sum(r=>r.Cells.Count)*2));
        }
        [Test] public void HoldingCrowdLeavesReachableApproachesForAWorkingPartyMember()
        {
            var document=Load();var state=State();const string stage="stage-holding-area";var room=state.Base.MissionMap.Stages.Single(r=>r.Id==stage);var cells=room.Cells.Select(c=>new Vector2Int(c.X,c.Y)).ToArray();var nav=KeyedMissionLocations.Navigation(state,stage);var doorPoints=state.Base.MissionMap.Doors.Where(d=>d.From==stage||d.To==stage).Select(d=>d.From==stage?d.FromCell:d.ToCell).Select(c=>new Vector2(c.X+.5f,c.Y+.5f));var layout=new ActorRoomLayout(nav,cells,doorPoints);
            var npcKeys=new[]{"rough-operative-talk","rough-bed-1-care","rough-bed-2-care","rough-bed-3-care"}.Select(id=>KeyedMissionLocations.Point(state,document["markers"].OfType<JObject>().Single(m=>(string)m["id"]==id))).Concat(new[]{new Vector2(7.5f,3.35f),new Vector2(5.5f,2.35f),new Vector2(6.5f,3.75f)}).ToArray();
            for(int n=0;n<4;n++)layout.Reserve("npc"+n,npcKeys[n]);for(int n=0;n<4;n++)layout.Reserve("party"+n,Vector2.zero,true);for(int n=4;n<npcKeys.Length;n++)layout.Reserve("npc"+n,npcKeys[n]);
            foreach(int subject in new[]{0,1,2,3}){
                var actors=layout.Positions.Select(p=>new{id=p.Key,motion=new DestinationActorMotion(cells,p.Value,0,KeyedMissionLocations.Furniture(state,stage).Select(m=>new FurnitureNavigation.Obstacle(KeyedMissionLocations.Point(state,m),KeyedMissionLocations.Size(state,m),(float)m["facing"])))}).ToArray();
                var worker=actors.Single(a=>a.id=="party0").motion;var center=layout.Positions["npc"+subject];
                Assert.That(layout.TryApproach(center,worker.Position,0,actors.Where(a=>a.motion!=worker).Select(a=>a.motion.Position),out var point,out var facing),Is.True,"No approach for NPC "+subject+" at "+center+" from "+worker.Position);worker.GoTo(point,facing);
                for(int n=0;n<2500&&worker.State!=DestinationActorMotion.MotionState.Arrived;n++)ActorAvoidance.Step(actors.Select(a=>a.motion).ToArray(),.02f);
                Assert.That(worker.State,Is.EqualTo(DestinationActorMotion.MotionState.Arrived),"Holding NPC "+subject);
            }
        }
        [Test] public void DoorArrivalReleasesCorridorRestrictionBeforeCrossingTheOccupiedRoom()
        {
            Load();var state=State();var door=KeyedMissionLocations.Door(state,"door-gate-to-yard");var session=new CampaignSession(state,null);session.MoveParty(door.Id);state=session.State;
            var from=KeyedMissionLocations.SafePoint(state,new Vector2(door.ToCell.X+.5f,door.ToCell.Y+.5f));
            var target=KeyedMissionLocations.SafePoint(state,from+new Vector2(.6f,.6f));var path=new[]{from}.Concat(KeyedMissionLocations.Navigation(state).Plan(from,target)).ToArray();
            var local=KeyedMissionLocations.CorridorMotion(state,door.From,door.To,from,0,path,90);var motion=new OffworldCharacterPool.Motion{Local=local,Stage=door.To,Target=target};
            Assert.That(local.AllowsDetours,Is.False);motion.EnterDestinationRoom(state);Assert.That(motion.Local.AllowsDetours,Is.True);Assert.That(motion.Local.Position,Is.EqualTo(from));Assert.That(motion.Local.Destination,Is.EqualTo(target));Assert.That(motion.Local.TargetFacing,Is.EqualTo(90));
        }
        [Test] public void EveryRoomParksFourPartyMembersAfterReservingAllNpcKeysAndFallbacks()
        {
            var document=Load();var state=State();var text=File.ReadAllText("Assets/Orionis/Resources/OffworldCharacters/catalog.asset");
            var rows=System.Text.RegularExpressions.Regex.Matches(text,@"(?m)^  - id: ([^\r\n]+)\r?\n    stage: ([^\r\n]+)\r?\n(?:(?!  - id:)[\s\S])*?    profile: ([^\r\n]*)\r?\n(?:(?!  - id:)[\s\S])*?    point: \{x: ([^,]+), y: ([^}]+)\}").Cast<System.Text.RegularExpressions.Match>().Where(m=>!string.IsNullOrWhiteSpace(m.Groups[3].Value)).ToArray();
            Assert.That(rows.Length,Is.GreaterThan(10));
            foreach(var room in state.Base.MissionMap.Stages){
                var nav=KeyedMissionLocations.Navigation(state,room.Id);var doorPoints=state.Base.MissionMap.Doors.Where(d=>d.From==room.Id||d.To==room.Id).Select(d=>d.From==room.Id?d.FromCell:d.ToCell).Select(c=>new Vector2(c.X+.5f,c.Y+.5f));var layout=new ActorRoomLayout(nav,room.Cells.Select(c=>new Vector2Int(c.X,c.Y)),doorPoints);
                var npcs=rows.Where(m=>m.Groups[2].Value==room.Id).Select(m=>new{id=m.Groups[1].Value,marker=document["markers"].OfType<JObject>().FirstOrDefault(k=>(string)k["stageId"]==room.Id&&(string)k["instanceId"]==m.Groups[1].Value&&(string)k["typeId"]=="rough-approach"),fallback=new Vector2(float.Parse(m.Groups[4].Value,System.Globalization.CultureInfo.InvariantCulture),float.Parse(m.Groups[5].Value,System.Globalization.CultureInfo.InvariantCulture))}).OrderByDescending(n=>n.marker!=null).ThenBy(n=>n.id,StringComparer.Ordinal).ToArray();
                foreach(var npc in npcs.Where(n=>n.marker!=null))layout.Reserve(npc.id,KeyedMissionLocations.Point(state,npc.marker));
                for(int n=0;n<4;n++){var point=layout.Reserve("party"+n,Vector2.zero,true);Assert.That(layout.Reserve("party"+n,Vector2.zero,true),Is.EqualTo(point));}
                foreach(var npc in npcs.Where(n=>n.marker==null))layout.Reserve(npc.id,npc.fallback);
                var positions=layout.Positions.Values.ToArray();foreach(var point in positions)Assert.That(nav.CanStand(point),Is.True,room.Id);
                for(int a=0;a<positions.Length;a++)for(int b=a+1;b<positions.Length;b++)Assert.That(Vector2.Distance(positions[a],positions[b]),Is.GreaterThanOrEqualTo(ActorRoomLayout.ParkingSeparation-.0001f),room.Id);
            }
        }
        [Test] public void OccupiedNpcKeyUsesAReachableSeparateApproachAndYieldsWithoutWalkingInPlace()
        {
            var cells=Enumerable.Range(0,9).Select(i=>new Vector2Int(i%3,i/3)).ToArray();var nav=new FurnitureNavigation(cells);var layout=new ActorRoomLayout(nav,cells);var npc=new Vector2(1.5f,1.5f);var start=new Vector2(.5f,1.5f);
            Assert.That(layout.TryApproach(npc,start,0,new[]{npc},out var point,out var facing),Is.True);Assert.That(Vector2.Distance(point,npc),Is.GreaterThanOrEqualTo(ActorRoomLayout.InteractionSeparation));
            var actor=new DestinationActorMotion(cells,start,0);var blocker=new DestinationActorMotion(cells,npc,0);actor.GoTo(point,facing);
            for(int n=0;n<2000&&actor.State!=DestinationActorMotion.MotionState.Arrived;n++)ActorAvoidance.Step(new[]{actor,blocker},.02f);
            Assert.That(actor.State,Is.EqualTo(DestinationActorMotion.MotionState.Arrived));Assert.That(blocker.Position,Is.EqualTo(npc));
            actor.Place(start,0);actor.GoTo(npc,0);for(int n=0;n<800;n++)ActorAvoidance.Step(new[]{actor,blocker},.02f);
            var motion=new OffworldCharacterPool.Motion{Local=actor};Assert.That(motion.Approaching,Is.True);Assert.That(actor.IsYielding,Is.True);Assert.That(motion.Walking(0),Is.False);
        }
        [Test] public void SavedRoomKeysMapAllInteractionPositionsToStandableFloorAndPreserveFacing()
        {
            var document=Load();var s=State();int checkedCount=0;foreach(var room in s.Base.MissionMap.Stages){var nav=KeyedMissionLocations.Navigation(s,room.Id);foreach(var m in document["markers"].OfType<JObject>().Where(m=>(string)m["stageId"]==room.Id&&(string)m["typeId"]=="rough-approach")){var point=KeyedMissionLocations.Point(s,m);Assert.That(nav.CanStand(point),Is.True,(string)m["id"]);checkedCount++;}}
            Assert.That(checkedCount,Is.GreaterThan(20));var marker=KeyedMissionLocations.Find(s,"gate-01",true);Assert.That(KeyedMissionLocations.ActorPoint(s,"gate-01",Vector2.zero),Is.EqualTo(KeyedMissionLocations.Point(s,marker)));Assert.That(KeyedMissionLocations.Facing(s,"gate-01"),Is.EqualTo((float)marker["facing"]));Assert.That(KeyedMissionLocations.Find(s,null),Is.Null);
        }
        [Test] public void RenderQueriesNeverAdvanceTheSharedMotionClock()
        {
            var local=new DestinationActorMotion(Enumerable.Range(0,3).Select(x=>new Vector2Int(x,0)),new Vector2(.5f,.5f),90);local.GoTo(new Vector2(2.5f,.5f),180);
            var motion=new OffworldCharacterPool.Motion{Local=local};var start=motion.Position(0);
            Assert.That(motion.Position(50),Is.EqualTo(start));Assert.That(motion.Position(100),Is.EqualTo(start));
            ActorAvoidance.Step(new[]{local},1);Assert.That(motion.Position(100),Is.EqualTo(local.Position));Assert.That(local.Position.x,Is.GreaterThan(start.x));
        }
        [Test] public void DoorCorridorUsesSharedAvoidanceWithoutDetouringAcrossWalls()
        {
            Load();var s=State();var door=KeyedMissionLocations.Door(s,"door-gate-to-yard");
            var from=KeyedMissionLocations.SafePoint(s,new Vector2(door.FromCell.X+.5f,door.FromCell.Y+.5f),door.From);var to=KeyedMissionLocations.SafePoint(s,new Vector2(door.ToCell.X+.5f,door.ToCell.Y+.5f),door.To);
            var path=KeyedMissionLocations.ThroughRooms(s,door.From,door.To,from,to);var motion=KeyedMissionLocations.CorridorMotion(s,door.From,door.To,from,0,path,180);
            Assert.That(motion.AllowsDetours,Is.False);for(int n=0;n<1000&&motion.State!=DestinationActorMotion.MotionState.Arrived;n++)ActorAvoidance.Step(new[]{motion},.02f);
            Assert.That(motion.Position,Is.EqualTo(to));Assert.That(motion.Facing,Is.EqualTo(180));
        }
        [Test] public void NavigationIsReusedUntilTheSavedPresentationChanges()
        {
            Load();var s=State();var nav=KeyedMissionLocations.Navigation(s);Assert.That(KeyedMissionLocations.Navigation(s),Is.SameAs(nav));Load();Assert.That(KeyedMissionLocations.Navigation(s),Is.Not.SameAs(nav));
        }
        [Test] public void FurnitureRoutesTurnDuringTravelAndKeepTheLabsSelectedPace()
        {
            var cells=Enumerable.Range(0,4).SelectMany(x=>Enumerable.Range(0,3).Select(y=>new Vector2Int(x,y))).ToArray();var obstacle=new FurnitureNavigation.Obstacle(new Vector2(1.7f,1.5f),new Vector2(.7f,.8f),30);var nav=new FurnitureNavigation(cells,new[]{obstacle});var motion=new DestinationActorMotion(cells,new Vector2(.5f,1.5f),90,new[]{obstacle});var target=new Vector2(3.5f,1.5f);motion.GoTo(target,180);var previous=motion.Position;bool turned=false;
            for(int n=0;n<1000&&motion.State!=DestinationActorMotion.MotionState.Arrived;n++){motion.Step(.02f);Assert.That(nav.Clear(previous,motion.Position),Is.True);turned|=motion.State==DestinationActorMotion.MotionState.Moving&&Mathf.Abs(Mathf.DeltaAngle(motion.Facing,90))>2;previous=motion.Position;}
            Assert.That(motion.Position,Is.EqualTo(target));Assert.That(motion.Facing,Is.EqualTo(180).Within(.01));Assert.That(turned,Is.True);var straight=new DestinationActorMotion(cells,new Vector2(.5f,.5f),90);straight.GoTo(new Vector2(2.5f,.5f),90);straight.Step(5);Assert.That(Vector2.Distance(straight.Position,new Vector2(2.5f,.5f)),Is.LessThan(.001));
        }
        [Test] public void KeyedDoorAnchorsDriveTheSamePresentationDoorUsedForReferencesAndRoutes()
        {
            var doc=Load();var s=State();var original=s.Base.MissionMap.Doors.First();((JArray)doc["doorAnchors"]).Add(JObject.FromObject(new{transitionId=original.Id,fromCell=new{x=original.FromCell.X,y=original.FromCell.Y},toCell=new{x=original.ToCell.X,y=original.ToCell.Y}}));var keyed=KeyedMissionLocations.Door(s,original.Id);Assert.That(keyed.Provisional,Is.False);Assert.That(keyed.FromCell.X,Is.EqualTo(original.FromCell.X));Assert.That(keyed.ToCell.Y,Is.EqualTo(original.ToCell.Y));
        }
        [Test] public void TravelBetweenKeyedRoomsUsesTheActualDoorCorridor()
        {
            Load();var s=State();var door=KeyedMissionLocations.Door(s,"door-gate-to-yard");var a=new Vector2(door.FromCell.X+.5f,door.FromCell.Y+.5f);var b=new Vector2(door.ToCell.X+.5f,door.ToCell.Y+.5f);var from=KeyedMissionLocations.SafePoint(s,a,door.From);var to=KeyedMissionLocations.SafePoint(s,b,door.To);var path=KeyedMissionLocations.ThroughRooms(s,door.From,door.To,from,to);Assert.That(path.Count,Is.GreaterThan(1));Assert.That(path.Any(p=>Vector2.Distance(p,(a+b)*.5f)<.001f),Is.True);Assert.That(path.First(),Is.EqualTo(from));Assert.That(path.Last(),Is.EqualTo(to));
        }
    }
}
