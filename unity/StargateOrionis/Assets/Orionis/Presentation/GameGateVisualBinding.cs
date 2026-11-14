using Orionis.Domain;
using Orionis.PropArt;
using UnityEngine;
namespace Orionis.Presentation
{
    // Presentation only: read the existing authoritative connection state.
    public sealed class GameGateVisualBinding : MonoBehaviour
    {
        CampaignState state;GateOpeningSurface visual;
        public static void Bind(GameObject root,string art,CampaignState state)
        {
            var visual=GateOpeningSurface.Attach(root,art);if(!visual)return;
            var binding=root.AddComponent<GameGateVisualBinding>();binding.state=state;binding.visual=visual;binding.Refresh();
        }
        void Refresh(){if(visual)visual.SetOpen(state!=null&&state.Expedition!=null&&state.Expedition.GateOpen);}
        void LateUpdate(){Refresh();}
    }
}
