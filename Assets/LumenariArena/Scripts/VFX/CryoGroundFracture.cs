using UnityEngine;

namespace LumenariArena
{
    [RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
    public sealed class CryoGroundFracture : MonoBehaviour
    {
        [SerializeField,Min(.01f)] private float spreadTime=.43f;
        [SerializeField,Min(.1f)] private float fadeBegins=1.12f, fadeEnd=2.95f;
        [SerializeField,Min(.002f)] private float lift=.022f;
        private static readonly int Reveal=Shader.PropertyToID("_Reveal");
        private static readonly int Fade=Shader.PropertyToID("_Fade");
        private MaterialPropertyBlock properties;
        private Mesh mesh;
        private float since;

        public void Begin(Collider surface,Vector3 normal)
        {
            var filter=GetComponent<MeshFilter>();
            mesh=Instantiate(filter.sharedMesh);
            mesh.name="Surface Conformed Cryo Fracture";
            var vertices=mesh.vertices;
            var valid=new bool[vertices.Length];
            for(int i=0;i<vertices.Length;i++)
            {
                Vector3 p=transform.TransformPoint(vertices[i]);
                if(surface.Raycast(new Ray(p+normal*.7f,-normal),out var hit,1.55f) &&
                    Vector3.Dot(hit.normal,normal)>.70f)
                {
                    vertices[i]=transform.InverseTransformPoint(hit.point+hit.normal*lift);
                    valid[i]=true;
                }
            }
            var indices=mesh.triangles;
            var clipped=new System.Collections.Generic.List<int>(indices.Length);
            for(int i=0;i<indices.Length;i+=3)
                if(valid[indices[i]] && valid[indices[i+1]] && valid[indices[i+2]])
                {
                    clipped.Add(indices[i]);clipped.Add(indices[i+1]);clipped.Add(indices[i+2]);
                }
            mesh.vertices=vertices;
            mesh.SetTriangles(clipped,0,true);
            filter.sharedMesh=mesh;
            properties=new MaterialPropertyBlock();
            since=Time.time;
            Tick();
        }

        private void LateUpdate()
        {
            if(mesh)
                Tick();
        }

        private void Tick()
        {
            float age=Time.time-since;
            properties.SetFloat(Reveal,Mathf.SmoothStep(0,1,Mathf.Clamp01(age/spreadTime)));
            properties.SetFloat(Fade,Mathf.InverseLerp(fadeBegins,fadeEnd,age));
            GetComponent<MeshRenderer>().SetPropertyBlock(properties);
        }

        private void OnDestroy()
        {
            if(mesh)
                Destroy(mesh);
        }
    }
}
