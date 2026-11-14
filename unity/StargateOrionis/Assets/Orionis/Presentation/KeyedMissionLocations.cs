using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using Orionis.Domain;
using Orionis.Presentation.Navigation;
using UnityEngine;
namespace Orionis.Presentation
{
    // Saved map presentation only. These positions do not grant access or Knowledge.
    public static class KeyedMissionLocations
    {
        private static JObject data;
        private static JObject Document(CampaignState s)=>(data??=JObject.Parse(Resources.Load<TextAsset>("GameMapArt/mission-locations")?.text??"{}"))["missions"]?[s.Expedition?.MissionId??""] as JObject;
        private static IEnumerable<JObject> Markers(CampaignState s,string stage)=>Document(s)?["markers"]?.OfType<JObject>().Where(m=>(string)m["stageId"]==stage)??Enumerable.Empty<JObject>();
        private static JObject Type(CampaignState s,JObject marker)=>Document(s)?["markerTypes"]?.OfType<JObject>().SingleOrDefault(t=>(string)t["id"]==(string)marker["typeId"]);
        public static bool HasStage(CampaignState s,string stage)=>Markers(s,stage).Any();
        public static MissionDoorAnchor Door(CampaignState s,string id){var original=s.Base.MissionMap.Doors.Single(d=>d.Id==id);var marker=Document(s)?["doorAnchors"]?.FirstOrDefault(a=>(string)a["transitionId"]==id);return marker==null?original:new MissionDoorAnchor{Id=id,From=original.From,To=original.To,FromDirection=original.FromDirection,ToDirection=original.ToDirection,FromCell=new MapCell((int)marker["fromCell"]["x"],(int)marker["fromCell"]["y"]),ToCell=new MapCell((int)marker["toCell"]["x"],(int)marker["toCell"]["y"]),Provisional=false};}
        public static IEnumerable<JObject> Furniture(CampaignState s,string stage)=>Markers(s,stage).Where(m=>(string)Type(s,m)?["kind"]=="FURNITURE");
        public static JObject Find(CampaignState s,string subject,bool approach=false){if(subject==null)return null;var markers=Markers(s,s.Expedition.StageId).ToArray();var direct=markers.FirstOrDefault(m=>(string)m["instanceId"]==subject&&(string)Type(s,m)?["kind"]==(approach?"ACTOR_DESTINATION":"FURNITURE"));if(direct!=null||!approach)return direct;var furniture=markers.FirstOrDefault(m=>(string)m["instanceId"]==subject&&(string)Type(s,m)?["kind"]=="FURNITURE");return furniture==null?null:markers.FirstOrDefault(m=>(string)m["furnitureMarkerId"]==(string)furniture["id"]); }
        private static Vector2 Origin(CampaignState s,string stage){var cells=s.Base.MissionMap.Stages.Single(f=>f.Id==stage).Cells;return new Vector2(cells.Min(c=>c.X),cells.Min(c=>c.Y));}
        public static Vector2 Point(CampaignState s,JObject marker)=>Origin(s,(string)marker["stageId"])+new Vector2((float)marker["x"],(float)marker["y"]);
        public static Vector2 Size(CampaignState s,JObject marker){var type=Type(s,marker);return new Vector2((float)(marker["width"]??type["width"]),(float)(marker["depth"]??type["depth"]));}
        public static Vector2 ActorPoint(CampaignState s,string id,Vector2 fallback){var marker=Find(s,id,true)??Find(s,id);return marker==null?fallback:Point(s,marker);}
        public static Vector2 ObjectPoint(CampaignState s,string id,Vector2 fallback){var marker=Find(s,id);return marker==null?fallback:Point(s,marker);}
        public static float Facing(CampaignState s,string id,float fallback=0)=>(float?)Find(s,id,true)?["facing"]??fallback;
        private static JObject cachedDocument;private static MissionMapDefinition cachedMap;
        private static readonly Dictionary<string,FurnitureNavigation> navigation=new Dictionary<string,FurnitureNavigation>();
        public static FurnitureNavigation Navigation(CampaignState s,string stage=null){
            var document=Document(s);if(!ReferenceEquals(document,cachedDocument)||!ReferenceEquals(s.Base.MissionMap,cachedMap)){navigation.Clear();cachedDocument=document;cachedMap=s.Base.MissionMap;}
            stage=stage??s.Expedition.StageId;
            if(!navigation.TryGetValue(stage,out var nav))navigation[stage]=nav=new FurnitureNavigation(s.Base.MissionMap.Stages.Single(f=>f.Id==stage).Cells.Select(c=>new Vector2Int(c.X,c.Y)),Furniture(s,stage).Select(m=>new FurnitureNavigation.Obstacle(Point(s,m),Size(s,m),(float)m["facing"])));
            return nav;
        }
        public static Vector2 SafePoint(CampaignState s,Vector2 preferred,string stage=null){stage=stage??s.Expedition.StageId;if(!HasStage(s,stage))return preferred;var nav=Navigation(s,stage);if(nav.CanStand(preferred))return preferred;var candidates=Standable(s,nav,stage).OrderBy(p=>(p-preferred).sqrMagnitude).ToArray();return candidates.Length==0?preferred:candidates[0];}
        private static IEnumerable<Vector2> Standable(CampaignState s,FurnitureNavigation nav,string stage){foreach(var c in s.Base.MissionMap.Stages.Single(f=>f.Id==stage).Cells)for(int y=1;y<8;y++)for(int x=1;x<8;x++){var p=new Vector2(c.X+x/8f,c.Y+y/8f);if(nav.CanStand(p))yield return p;}}
        public static IReadOnlyList<Vector2> ThroughRooms(CampaignState s,string fromStage,string toStage,Vector2 from,Vector2 to)
        {
            if(!HasStage(s,fromStage)||!HasStage(s,toStage))return OffworldRoute.ThroughRooms(s.Base.MissionMap,fromStage,toStage,from,to);
            try{
                if(fromStage==toStage)return new[]{from}.Concat(Navigation(s,fromStage).Plan(from,to)).ToArray();
                var door=s.Base.MissionMap.Doors.FirstOrDefault(d=>d.From==fromStage&&d.To==toStage||d.To==fromStage&&d.From==toStage);if(door==null)return new[]{from};
                var keyed=Document(s)?["doorAnchors"]?.FirstOrDefault(a=>(string)a["transitionId"]==door.Id);var a=keyed?["fromCell"];var b=keyed?["toCell"];
                var fromCell=a==null?new Vector2(door.FromCell.X+.5f,door.FromCell.Y+.5f):new Vector2((float)a["x"]+.5f,(float)a["y"]+.5f);var toCell=b==null?new Vector2(door.ToCell.X+.5f,door.ToCell.Y+.5f):new Vector2((float)b["x"]+.5f,(float)b["y"]+.5f);
                if(door.From!=fromStage){var swap=fromCell;fromCell=toCell;toCell=swap;}
                var exit=SafePoint(s,fromCell,fromStage);var entry=SafePoint(s,toCell,toStage);var middle=(fromCell+toCell)*.5f;
                var obstacles=Furniture(s,fromStage).Concat(Furniture(s,toStage)).Select(m=>new FurnitureNavigation.Obstacle(Point(s,m),Size(s,m),(float)m["facing"]));if(obstacles.Any(o=>o.Blocks(exit,middle,.1f)||o.Blocks(middle,entry,.1f)))return new[]{from};
                return new[]{from}.Concat(Navigation(s,fromStage).Plan(from,exit)).Concat(new[]{middle,entry}).Concat(Navigation(s,toStage).Plan(entry,to)).ToArray();
            }catch(InvalidOperationException){return new[]{from};}
        }
        public static DestinationActorMotion Motion(CampaignState state,Vector2 from,float facing,IEnumerable<Vector2> blockers=null)
        {
            string stage=state.Expedition.StageId;
            var cells=state.Base.MissionMap.Stages.Single(room=>room.Id==stage).Cells.Select(cell=>new Vector2Int(cell.X,cell.Y));
            var obstacles=Furniture(state,stage).Select(marker=>new FurnitureNavigation.Obstacle(Point(state,marker),Size(state,marker),(float)marker["facing"]));
            if(blockers!=null)
            {
                float diameter=2*(ActorAvoidance.Separation-FurnitureNavigation.DefaultClearance);
                obstacles=obstacles.Concat(blockers.Select(point=>new FurnitureNavigation.Obstacle(point,Vector2.one*diameter,0)));
            }
            var motion=new DestinationActorMotion(cells,from,facing,obstacles);
            // The planned route already bends around parked NPCs. Check its
            // actual next segment so a forecast chord cannot cut across a bend.
            if(blockers!=null)motion.AvoidanceLookAhead=0;
            return motion;
        }
        public static DestinationActorMotion CorridorMotion(CampaignState s,string fromStage,string toStage,Vector2 from,float facing,IReadOnlyList<Vector2> route,float targetFacing){
            var stages=s.Base.MissionMap.Stages.Where(r=>r.Id==fromStage||r.Id==toStage||r.Cells.Any(c=>route.Any(p=>Mathf.FloorToInt(p.x)==c.X&&Mathf.FloorToInt(p.y)==c.Y))).Select(r=>r.Id).ToArray();
            var cells=s.Base.MissionMap.Stages.Where(r=>stages.Contains(r.Id)).SelectMany(r=>r.Cells).Select(c=>new Vector2Int(c.X,c.Y));
            var furniture=stages.SelectMany(stage=>Furniture(s,stage)).Select(m=>new FurnitureNavigation.Obstacle(Point(s,m),Size(s,m),(float)m["facing"]));
            var motion=new DestinationActorMotion(cells,from,facing,furniture){Speed=4,AllowsDetours=false};motion.FollowRoute(route,targetFacing);return motion;
        }
        public static string Art(CampaignState s,JObject m,GameMapArt catalog){if(catalog==null)return null;var subject=(string)m["instanceId"];var bound=catalog.ObjectArt(subject,null);if(bound!=null)return bound;switch((string)m["typeId"]){case "rough-gate":return catalog.gate;case "rough-bed":return catalog.bed;case "rough-machine":return "experimental-apparatus__science";case "rough-rack":return "instrument-rack__science";case "rough-wall":case "rough-terminal":case "rough-report":return "data-processing-terminal__science";case "rough-cabinet":return "scientific-equipment-cabinet__science";case "rough-desk":return "research-console__science";case "rough-mount":return "artifact-examination-pedestal__science";case "rough-bench":case "rough-table":return "analysis-table__science";default:return "cargo-container__military";}}
    }
}
