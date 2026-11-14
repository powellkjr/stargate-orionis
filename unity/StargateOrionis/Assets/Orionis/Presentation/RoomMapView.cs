using Orionis.Application;
using Orionis.Domain;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;

namespace Orionis.Presentation
{
    public sealed class RoomMapView : MonoBehaviour
    {
        private CampaignSession session;
        private sealed class OrbitState{public Vector2 Center;public float Pitch=30,Yaw,Zoom=1;public bool Ready;}
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<CampaignSession,OrbitState> orbits=new System.Runtime.CompilerServices.ConditionalWeakTable<CampaignSession,OrbitState>();
        private Vector2 lastViewportSize;private MapWorldSurface worldSurface;private RectTransform worldViewport;private readonly Dictionary<string,RectTransform> roomButtons=new Dictionary<string,RectTransform>();private RectTransform orbitBoard;private OrbitState orbit;private Vector2 dimensions;
        private void UpdateOrbit(){if(worldSurface==null)return;worldSurface.View(orbit.Center,72*orbit.Zoom,orbit.Pitch,orbit.Yaw);foreach(var room in session.State.Base.Rooms){if(!roomButtons.TryGetValue(room.Id,out var rect))continue;rect.anchoredPosition=worldSurface.Project(new Vector2(room.Col+room.Definition.Width*.5f,room.Row+room.Definition.Height*.5f),.05f);rect.sizeDelta=new Vector2(Mathf.Clamp(room.Definition.Width*64*orbit.Zoom,40,150),Mathf.Clamp(room.Definition.Height*36*orbit.Zoom,25,65));}}

        private readonly Dictionary<string, Text> labels = new Dictionary<string, Text>();
        private readonly Dictionary<string,Text> structureLabels=new Dictionary<string,Text>();
        private Structure.RoomStructureGraphic structure;private string structureKey;
        public void Bind(CampaignSession value, System.Action<string> openReadyRoom = null, System.Action<string> openEquipment = null, System.Action openPlanning = null, System.Action repaint = null,System.Action<string> openRoom = null)
        {
            session = value;
            var data = session.State.Base; var selection = session.Selection;
            var heading = PrototypeUi.Label(PrototypeUi.Rect("Heading", transform, new Vector2(0, .9f), Vector2.one), data.BaseName, 22);
            var caption = PrototypeUi.Label(PrototypeUi.Rect("Caption", transform, new Vector2(0, .81f), new Vector2(repaint==null?(openPlanning == null ? 1 : .70f):.44f, .9f)),
                "Click: select / drag: tilt & rotate / minimap: pan.", 14);
            foreach (var text in new[] { heading, caption })
            { text.rectTransform.offsetMin = new Vector2(8, 2); text.rectTransform.offsetMax = new Vector2(-8, -2); }
            if (openPlanning != null) PrototypeUi.Button("Open base planning", transform, new Vector2(.70f, .81f), new Vector2(.99f, .9f),
                "Base planning", new Color(.12f, .3f, .36f), () => openPlanning()).GetComponentInChildren<Text>().fontSize = 14;
            if(repaint!=null)PrototypeUi.Button("Toggle room art",transform,new Vector2(.46f,.81f),new Vector2(.68f,.9f),PresentationArt.RoomArtEnabled?"Art: on":"Schematic",new Color(.12f,.25f,.3f),()=>{PresentationArt.RoomArtEnabled=!PresentationArt.RoomArtEnabled;repaint();}).GetComponentInChildren<Text>().fontSize=13;
            var board = PrototypeUi.Rect("Room grid", transform, new Vector2(.02f, .05f), new Vector2(.98f, .8f));
            board.gameObject.AddComponent<Image>().color=new Color(.035f,.05f,.07f);
            board.gameObject.AddComponent<RectMask2D>();
            var viewport=board;
            worldViewport=viewport;Canvas.ForceUpdateCanvases();
            var surfaceRect=PrototypeUi.Rect("Base 3D surface",viewport,Vector2.zero,Vector2.one);worldSurface=surfaceRect.gameObject.AddComponent<MapWorldSurface>();worldSurface.Initialize(viewport);
            board=PrototypeUi.Rect("Base floor grid",viewport,Vector2.zero,Vector2.one);orbitBoard=board;
            float columns=data.Planning?.Columns??12,rows=data.Planning?.Rows??10;dimensions=new Vector2(columns,rows);orbit=orbits.GetValue(session,_=>new OrbitState());
            if(!orbit.Ready){orbit.Center=new Vector2(data.Rooms.Average(r=>r.Col+r.Definition.Width*.5f),data.Rooms.Average(r=>r.Row+r.Definition.Height*.5f));orbit.Ready=true;}
            var input=viewport.gameObject.AddComponent<MissionMapNavigation>();input.Drag=delta=>{orbit.Yaw+=delta.x*.25f;orbit.Pitch=Mathf.Clamp(orbit.Pitch+delta.y*.18f,0,60);UpdateOrbit();};input.Scroll=amount=>{orbit.Zoom=Mathf.Clamp(orbit.Zoom*Mathf.Pow(1.2f,amount),.5f,3);UpdateOrbit();};
            var mini=PrototypeUi.Rect("Base minimap",viewport,new Vector2(.77f,.02f),new Vector2(.99f,.34f));mini.gameObject.AddComponent<BaseMiniMap>().Bind(session,point=>{orbit.Center=point;UpdateOrbit();});
            int left=0,top=0;
            for(int y=0;y<rows;y++)for(int x=0;x<columns;x++)worldSurface.Floor(new Vector2(x+.5f,y+.5f),Vector2.one,data.Construction==null||RoomConstruction.IsClear(session.State,x,y)?new Color(.075f,.095f,.12f):new Color(.18f,.19f,.21f));
            foreach (var room in data.Rooms)
            {
                var min = new Vector2((room.Col - left) / columns, 1f - (room.Row - top + room.Definition.Height) / rows);
                var max = new Vector2((room.Col - left + room.Definition.Width) / columns, 1f - (room.Row - top) / rows);
                var button = PrototypeUi.Button(room.Id, board, min, max, room.Definition.Name,
                    new Color(.025f,.045f,.06f,.40f), () => { selection.SelectRoom(room.Id); if (room.Definition.TeamSlots > 0) openReadyRoom?.Invoke(room.Id); else if (data.Storage?.Find(room.Definition.Id)?.Tabs.Any(t => t.Classes.Contains("EQ")) == true) openEquipment?.Invoke(room.Id); else if(room.Definition.Id=="receiving"||room.Definition.Id==data.Processing?.RoomDefinitionId||data.Storage?.Find(room.Definition.Id)!=null&&room.Definition.Id!="holding")openRoom?.Invoke(room.Id); });
                var footprint=button.GetComponent<RectTransform>();footprint.anchorMin=footprint.anchorMax=new Vector2(.5f,.5f);footprint.pivot=new Vector2(.5f,.5f);roomButtons.Add(room.Id,footprint);
                button.gameObject.AddComponent<SelectionOutline>().Bind(selection,SelectionKind.Room,room.Id);
                var label=button.GetComponentInChildren<Text>();label.fontSize=11;label.resizeTextForBestFit=true;label.resizeTextMinSize=8;label.resizeTextMaxSize=14;label.color=Color.white;
                worldSurface.Floor(new Vector2(room.Col+room.Definition.Width*.5f,room.Row+room.Definition.Height*.5f),new Vector2(room.Definition.Width,room.Definition.Height),PrototypeUi.ParseColor(room.Definition.Color),.02f);
                var occupied=(from y in BaseGrid.Covered(room.Row,room.Definition.Height) from x in BaseGrid.Covered(room.Col,room.Definition.Width) select new Vector2(x+.5f,y+.5f)).ToArray();worldSurface.Furnish(room.Definition.Id,false,occupied,session.State);
                labels.Add(room.Id, label);
            }
            session.StaffingChanged += Refresh;
            session.ConstructionChanged+=Refresh;
            UpdateOrbit();mini.SetAsLastSibling();Refresh();
        }
        private void Refresh()
        {
            var key=Structure.RoomStructureAdapter.BaseKey(session.State)+string.Join(";",session.BaseDoors.Select(d=>d.Key+":"+d.Value));if(key!=structureKey){structureKey=key;worldSurface.Structure(Structure.RoomStructureAdapter.Base(session.State,session.BaseDoors),true);}
            foreach (var room in session.State.Base.Rooms)
            {
                // An outgoing canvas may receive one final event before Unity destroys it.
                if (!labels.ContainsKey(room.Id)) continue;
                int reserved = session.State.Transfers.Count(t => t.DestinationRoomId == room.Id);
                if (room.Definition.TeamSlots > 0)
                {
                    var team = session.State.Teams.SingleOrDefault(t => t.RoomId == room.Id);
                    labels[room.Id].text = "Ready Room\n" + (team?.Designation ?? "Create SG team") + "\n" + (team?.Members.Count ?? 0) + "/" + room.TeamCapacity;
                    continue;
                }
                if (session.State.Base.Storage?.Find(room.Definition.Id) != null)
                {
                    labels[room.Id].text = room.Definition.Name + (room.StaffingCapacity > 0 ? "\nStaff " + session.State.Assignments.Count(a => a.RoomInstanceId == room.Id) + "/" + room.StaffingCapacity : "");
                    continue;
                }
                labels[room.Id].text = room.Definition.Name + (room.StaffingCapacity > 0 ? "\n" + session.State.Assignments.Count(a => a.RoomInstanceId == room.Id) + "/" + room.StaffingCapacity : "") +
                    (reserved > 0 ? "\n+" + reserved + " reserved" : "");
            }
            UpdateOrbit();
        }
        private void LateUpdate(){if(worldViewport!=null&&lastViewportSize!=worldViewport.rect.size){lastViewportSize=worldViewport.rect.size;UpdateOrbit();}}
        private void OnDestroy() { if (session != null){session.StaffingChanged -= Refresh;session.ConstructionChanged-=Refresh;} }
    }
}
