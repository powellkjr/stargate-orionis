using UnityEngine;
namespace Orionis.Scale
{
 // For generated comparison scenes, never for authored mission placements.
 [ExecuteAlways] public sealed class GameScaleReference:MonoBehaviour
 {
  [SerializeField] Vector3 importedScale=Vector3.one;
  [SerializeField] bool initialized;
  void OnEnable(){Apply();}
  public void Apply()
  {
   if(!initialized){importedScale=transform.localScale;initialized=true;}
   var scale=importedScale*GameScale.FurnitureScale;
   if(transform.localScale!=scale)transform.localScale=scale;
  }
 }
}
