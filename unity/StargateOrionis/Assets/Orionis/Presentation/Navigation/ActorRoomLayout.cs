using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace Orionis.Presentation.Navigation
{
    // Stable presentation reservations. NPC keys take priority over party parking.
    public sealed class ActorRoomLayout
    {
        // Leave room for a moving actor between two parked actors.
        public const float ParkingSeparation=ActorAvoidance.Separation*2+.02f;
        public const float InteractionSeparation=ActorAvoidance.Separation+.02f;
        private readonly FurnitureNavigation navigation;
        private readonly Vector2[] candidates,doors;
        private readonly Vector2 center,parkingAxis;
        private readonly Dictionary<string,Vector2> positions=new Dictionary<string,Vector2>();
        public IReadOnlyDictionary<string,Vector2> Positions=>positions;
        public ActorRoomLayout(FurnitureNavigation nav,IEnumerable<Vector2Int> roomCells,IEnumerable<Vector2> doorPoints=null)
        {
            navigation=nav;var cells=roomCells.ToArray();doors=(doorPoints??Enumerable.Empty<Vector2>()).ToArray();
            center=new Vector2((float)cells.Average(c=>c.x)+.5f,(float)cells.Average(c=>c.y)+.5f);
            // In a one-tile hall, park against one wall and leave a lane
            // through the middle for the rest of the party.
            if(cells.All(cell=>cell.y==cells[0].y))parkingAxis=Vector2.up;
            else if(cells.All(cell=>cell.x==cells[0].x))parkingAxis=Vector2.right;
            candidates=cells.SelectMany(c=>Enumerable.Range(1,7).SelectMany(x=>Enumerable.Range(1,7).Select(y=>new Vector2(c.x+x/8f,c.y+y/8f)))).Where(nav.CanStand).ToArray();
        }
        private bool ClearOfDoors(Vector2 point) => doors.All(door => Vector2.Distance(door,point)>.45f);
        private bool Free(Vector2 point)=>positions.Values.All(p=>Vector2.Distance(p,point)>=ParkingSeparation);
        public bool TryApproach(Vector2 center,Vector2 from,float facing,IEnumerable<Vector2> occupied,out Vector2 point,out float heading,bool stayNearTarget=false)
        {
            var blockers=occupied.ToArray();point=center;heading=facing;
            bool Available(Vector2 p)=>navigation.CanStand(p)&&ClearOfDoors(p)&&blockers.All(b=>Vector2.Distance(b,p)>=InteractionSeparation);
            var options=new[]{center}.Concat(candidates.Where(p=>Vector2.Distance(p,center)<=1.25f)
                .OrderBy(p=>stayNearTarget?(p-center).sqrMagnitude:(p-from).sqrMagnitude+.3f*(p-center).sqrMagnitude));
            foreach(var option in options){if(!Available(option))continue;try{navigation.Plan(from,option);}catch(InvalidOperationException){continue;}point=option;if(point!=center){var delta=center-point;heading=Mathf.Atan2(delta.x,-delta.y)*Mathf.Rad2Deg;}return true;}
            return false;
        }
        public Vector2? FindRecoveryPosition(Vector2 target,IEnumerable<Vector2> occupied)
        {
            var blockers=occupied.ToArray();
            bool Clear(Vector2 point)=>navigation.CanStand(point)&&ClearOfDoors(point)
                &&blockers.All(other=>Vector2.Distance(point,other)>=InteractionSeparation);
            if(Clear(target))return target;
            return candidates.Where(Clear).OrderBy(point=>(point-target).sqrMagnitude).Select(point=>(Vector2?)point).FirstOrDefault();
        }
        public Vector2 Reserve(string id,Vector2 preferred,bool parking=false)
        {
            if(positions.TryGetValue(id,out var reserved))return reserved;
            if(!parking&&navigation.CanStand(preferred)&&ClearOfDoors(preferred)&&Free(preferred))return positions[id]=preferred;
            var choices=candidates.Where(Free).Where(ClearOfDoors)
                .OrderBy(p=>parking?Mathf.Abs(Vector2.Dot(p-center,parkingAxis)-.375f):0)
                .ThenBy(p=>(p-(parking?center:preferred)).sqrMagnitude).ToArray();
            if(choices.Length==0)throw new InvalidOperationException("No separate actor parking position fits in this room.");
            if(!parking)return positions[id]=choices[0];
            var entrance=candidates.OrderBy(p=>(p-(doors.Length>0?doors[0]:center)).sqrMagnitude).First();
            string reason="";foreach(var choice in choices)try{navigation.Plan(entrance,choice);return positions[id]=choice;}catch(InvalidOperationException error){reason=error.Message;}
            throw new InvalidOperationException("No reachable actor parking position fits for "+id+" from "+entrance+" among "+choices.Length+" candidates: "+reason);
        }
    }
}
