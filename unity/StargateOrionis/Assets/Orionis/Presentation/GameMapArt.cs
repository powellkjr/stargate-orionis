using System;
using System.Linq;
using UnityEngine;
namespace Orionis.Presentation
{
    [Serializable] public sealed class MapArtChoice {public string id;public GameObject prefab;}
    [Serializable] public sealed class MapArtPlacement {public string target,id;public bool mission;}
    [Serializable] public sealed class MapArtObject {public string subject,id;}
    public sealed class GameMapArt : ScriptableObject
    {
        public const float CharacterScale=.6f,GateScale=1.05f;
        public MapArtChoice[] alternatives;
        public GameObject yardGrass,yardRocks;
        public MapArtPlacement[] warehouse=Array.Empty<MapArtPlacement>();
        public MapArtPlacement[] science=Array.Empty<MapArtPlacement>();
        public MapArtObject[] objects=Array.Empty<MapArtObject>();
        public string gate="stargate-platform__concept-01",bed="medical-bed__military",table="inspection-table__military",workbench="fabrication-workbench__military";
        public GameObject Find(string id)=>alternatives?.FirstOrDefault(a=>a.id==id)?.prefab;
        public string ObjectArt(string subject,string fallback)=>objects?.FirstOrDefault(p=>p.subject==subject)?.id??fallback;
        public string[] Science(string target,bool mission)=>(science??Array.Empty<MapArtPlacement>()).Where(p=>p.target==target&&p.mission==mission).Select(p=>p.id).ToArray();
        public string[] Choices(string target,bool mission)
        {return Science(target,mission).Concat(Furniture(target,mission)).Concat(warehouse.Where(p=>p.target==target&&p.mission==mission).Select(p=>p.id)).Distinct().ToArray();}
        private string[] Furniture(string target,bool mission)
        {
            if(mission){if(new[]{"stage-gate-yard","relay-gate-clearing"}.Contains(target))return new[]{gate};if(target=="relay-maintenance-shelter")return new[]{bed,workbench};if(target=="stage-holding-area")return new[]{bed};if(target=="stage-analysis-lab")return new[]{table};if(target=="stage-processing")return new[]{workbench};}
            else{if(target=="gate_room")return new[]{gate};if(target=="infirmary")return new[]{bed};if(new[]{"receiving","analysis"}.Contains(target))return new[]{table};if(new[]{"workshop","maintenance","tech_platform"}.Contains(target))return new[]{workbench};}
            return Array.Empty<string>();
        }
    }
}
