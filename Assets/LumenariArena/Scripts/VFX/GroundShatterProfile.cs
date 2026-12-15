using UnityEngine;

namespace LumenariArena
{
    [CreateAssetMenu(menuName="Lumenari/VFX/Ground Shatter Profile")]
    public sealed class GroundShatterProfile : ScriptableObject
    {
        public enum Distribution { Radial, Directional, Landing }
        public Distribution distribution;
        [Min(.1f)] public float impactRadius=2.4f;
        [Min(0)] public float clearCore, propagationDelayPerMeter;
        [Range(0,12)] public int slabCount=4;
        [Range(0,60)] public int debrisCount=23;
        [Min(.01f)] public float minimumSize=.095f, maximumSize=.39f;
        [Min(0)] public float radialForce=4.5f, verticalForce=4.3f, angularVelocity=7f, gravity=1.35f;
        [Range(0,1)] public float bounce=.21f;
        [Min(.1f)] public float lifetime=1.82f;
        [Min(0)] public float eruptionDelay=.072f, dissolveDuration=.68f;
        public Color groundMaterialProfile=new Color(.32f,.36f,.42f);
        [Range(0,1)] public float frostAmount=.38f;
        public int randomSeed=2176;
        public AnimationCurve uplift=new AnimationCurve(new Keyframe(0,0,0,9),
            new Keyframe(.13f,1,0,0),new Keyframe(.38f,.77f,-1,-1),new Keyframe(.62f,.12f,-2,-2),new Keyframe(1,0));
    }
}
