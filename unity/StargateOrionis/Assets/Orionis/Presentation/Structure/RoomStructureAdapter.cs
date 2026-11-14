using System;
using System.Collections.Generic;
using System.Linq;
using Orionis.Domain;
using UnityEngine;
namespace Orionis.Presentation.Structure
{
    public static class RoomStructureAdapter
    {
        public static Vector2Int Cell(int x,int y)=>new Vector2Int(x,-y-1);
        public static string BaseKey(CampaignState s)=>string.Join(";",s.Base.Rooms.Select(r=>r.Id+":"+r.Col+","+r.Row+","+r.ConstructionTier+":"+RoomGroups.Reference(s,r.Id)));
        public static Vector2Int[] BaseCells(RoomInstance r)=>Enumerable.Range(Mathf.RoundToInt(r.Row*2),Mathf.RoundToInt(r.Definition.Height*2)).SelectMany(y=>Enumerable.Range(Mathf.RoundToInt(r.Col*2),Mathf.RoundToInt(r.Definition.Width*2)).Select(x=>Cell(x,y))).ToArray();
        public static bool CanDoorSide(CampaignState s,string id,int side)
        {var room=s.Base.Rooms.Single(r=>r.Id==id);var exterior=RoomArtTopology.Exterior(s.Base.Rooms.Where(r=>RoomGroups.Reference(s,r.Id)==RoomGroups.Reference(s,id)).SelectMany(BaseCells));return RoomArtTopology.Exterior(BaseCells(room)).Any(e=>(int)e.Side==side&&exterior.Contains(e));}
        public static RoomStructureModel Base(CampaignState s,IDictionary<string,int> doors=null)
        {
            // Contiguous circulation is a visual floor network, not a merged
            // physical room or Service Group. Other rooms retain explicit joins.
            var groups=s.Base.Rooms.GroupBy(r=>r.Definition.Circulation?"circulation":RoomGroups.Reference(s,r.Id)).Select(g=>new RoomStructureGroup{Id=g.Key,Tier=g.First().ConstructionTier,Cells=g.SelectMany(BaseCells).ToArray()}).ToArray();
            foreach(var room in s.Base.Rooms.Where(r=>!r.Definition.Circulation)){
                if(doors==null||!doors.TryGetValue(room.Id,out var side))continue;
                var group=groups.Single(g=>g.Id==RoomGroups.Reference(s,room.Id));var exterior=RoomArtTopology.Exterior(group.Cells);
                var candidates=RoomArtTopology.Exterior(BaseCells(room)).Where(e=>(int)e.Side==side&&exterior.Contains(e)).ToArray();
                if(candidates.Length==0)continue;var edge=candidates[candidates.Length/2];group.Doors[edge]="base-door-"+room.Id;
                // The same explicit opening owns the facing hallway boundary.
                var neighbor=edge.Cell+RoomArtTopology.Neighbor(edge.Side);var hall=groups.FirstOrDefault(g=>g.Id=="circulation"&&g.Cells.Contains(neighbor));
                if(hall!=null)hall.Doors[new RoomArtEdge(neighbor,(RoomArtSide)((side+2)%4))]="base-door-"+room.Id;
            }
            return RoomStructureModel.Build(groups);
        }
        public static RoomStructureModel Mission(CampaignState s)
        {
            var t=s.Expedition.Travel;var d=s.Base.Mission.Travel;
            bool Known(string id)=>d.Stages.Single(a=>a.Id==id).Known||t.Visits.ContainsKey(id);
            var groups=s.Base.MissionMap.Stages.Where(a=>Known(a.Id)&&PresentationArt.StageHasWalls(a.Id)).Select(a=>new RoomStructureGroup{Id=a.Id,Cells=a.Cells.Select(c=>Cell(c.X,c.Y)).ToArray()}).ToArray();
            var open=new Dictionary<string,bool>();
            foreach(var rawAnchor in s.Base.MissionMap.Doors){var anchor=KeyedMissionLocations.Door(s,rawAnchor.Id);var door=d.Transitions.Single(a=>a.Id==anchor.Id);if(!MissionTravel.DoorVisible(s,door))continue;open[door.Id]=door.InitialState=="OPEN"||t.OpenDoors.Contains(door.Id);
                foreach(var group in groups){MapCell cell;string side;if(group.Id==anchor.From){cell=anchor.FromCell;side=anchor.FromDirection;}else if(group.Id==anchor.To){cell=anchor.ToCell;side=anchor.ToDirection;}else continue;
                    if(!Enum.TryParse(side,true,out RoomArtSide parsed))throw new InvalidOperationException("Missing authored door orientation.");var edge=new RoomArtEdge(Cell(cell.X,cell.Y),parsed);if(RoomArtTopology.Exterior(group.Cells).Contains(edge))group.Doors[edge]=door.Id;
                }
            }
            var result=RoomStructureModel.Build(groups);foreach(var entry in open)result.DoorOpen[entry.Key]=entry.Value;return result;
        }
    }
}
