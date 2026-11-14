using System;
using System.Linq;
using UnityEngine;

namespace Orionis.PropArt
{
    public sealed class GateOpeningSurface : MonoBehaviour
    {
        [Serializable] sealed class Opening { public string id=""; public float[] center=Array.Empty<float>(),radius=Array.Empty<float>(); }
        [Serializable] sealed class Openings { public Opening[] entries=Array.Empty<Opening>(); }
        GameObject surface;Material ownedMaterial;Mesh ownedMesh;
        public bool IsOpen { get; private set; }
        public static GateOpeningSurface Attach(GameObject root,string id)
        {
            var existing=root.GetComponent<GateOpeningSurface>();if(existing)return existing;
            var data=Resources.Load<TextAsset>("PropColors/gate-openings");if(!data)return null;
            var opening=JsonUtility.FromJson<Openings>(data.text).entries.FirstOrDefault(e=>e.id==id);if(opening==null)return null;
            var visual=root.AddComponent<GateOpeningSurface>();visual.Build(opening);visual.SetOpen(false);return visual;
        }
        void Build(Opening opening)
        {
            surface=new GameObject("Open gate · event horizon");surface.transform.SetParent(transform,false);surface.layer=gameObject.layer;
            surface.transform.localPosition=new Vector3(opening.center[0],opening.center[1],opening.center[2]);
            surface.transform.localScale=new Vector3(opening.radius[0],opening.radius[1],1);
            const int segments=96;var vertices=new Vector3[segments+1];var uv=new Vector2[segments+1];var triangles=new int[segments*3];uv[0]=new Vector2(.5f,.5f);
            for(int i=0;i<segments;i++){float angle=i*Mathf.PI*2/segments;vertices[i+1]=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);uv[i+1]=new Vector2(vertices[i+1].x*.5f+.5f,vertices[i+1].y*.5f+.5f);triangles[i*3]=0;triangles[i*3+1]=i+1;triangles[i*3+2]=(i+1)%segments+1;}
            ownedMesh=new Mesh{name="Gate aperture disc"};ownedMesh.vertices=vertices;ownedMesh.uv=uv;ownedMesh.triangles=triangles;ownedMesh.RecalculateNormals();ownedMesh.RecalculateBounds();surface.AddComponent<MeshFilter>().sharedMesh=ownedMesh;
            var source=Resources.Load<Material>("PropColors/GateEventHorizon");ownedMaterial=source?new Material(source):new Material(Shader.Find("Orionis/Gate Event Horizon"));surface.AddComponent<MeshRenderer>().sharedMaterial=ownedMaterial;
        }
        public void SetOpen(bool value){IsOpen=value;if(surface)surface.SetActive(value);}
        void OnDestroy(){if(ownedMaterial){if(Application.isPlaying)Destroy(ownedMaterial);else DestroyImmediate(ownedMaterial);}if(ownedMesh){if(Application.isPlaying)Destroy(ownedMesh);else DestroyImmediate(ownedMesh);}}
    }
}
