using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LumenariArena.VisualDevelopment
{
    public sealed class VisualDevelopmentLab : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Light key;
        [SerializeField] private Volume bloom;
        [SerializeField] private Transform[] stations;
        [SerializeField] private Vector3[] center;
        [SerializeField] private float[] framing;
        private int active, lightMode;
        private float yaw=-13f, pitch=12f;
        public int ActiveStation => active;

        public void Configure(Camera camera,Light lighting,Volume glow,Transform[] exhibits,Vector3[] focus,float[] sizes)
        {
            view=camera;key=lighting;bloom=glow;stations=exhibits;center=focus;framing=sizes;
        }

        private void Start() => Show(0);

        public void Show(int exhibit)
        {
            active=Mathf.Clamp(exhibit,0,stations.Length-1);
            for(int i=0;i<stations.Length;i++)
                stations[i].gameObject.SetActive(i==active);
            SetAngle(-13f,12f);
        }

        public void SetAngle(float direction,float elevation)
        {
            yaw=direction;pitch=elevation;
            Vector3 focus=stations[active].position+center[active];
            view.transform.SetPositionAndRotation(focus+Quaternion.Euler(pitch,yaw,0)*Vector3.back*13,
                Quaternion.Euler(pitch,yaw,0));
            view.orthographicSize=framing[active];
        }

        public void SetLight(int mode)
        {
            lightMode=mode%3;
            key.transform.rotation=Quaternion.Euler(48,lightMode==0 ? -36 : lightMode==1 ? 2 : 157,0);
        }

        public void SetBloom(bool on)
        {
            bloom.weight=on ? 1f : 0f;
            view.GetUniversalAdditionalCameraData().renderPostProcessing=on;
        }

        private void Update()
        {
            var input=Keyboard.current;
            if(input==null) return;
            if(input.digit1Key.wasPressedThisFrame) Show(0);
            if(input.digit2Key.wasPressedThisFrame) Show(1);
            if(input.digit3Key.wasPressedThisFrame) Show(2);
            if(input.digit4Key.wasPressedThisFrame) Show(3);
            if(input.digit5Key.wasPressedThisFrame && stations.Length>4) Show(4);
            if(input.digit6Key.wasPressedThisFrame && stations.Length>5) Show(5);
            if(input.digit7Key.wasPressedThisFrame && stations.Length>6) Show(6);
            if(input.lKey.wasPressedThisFrame) SetLight(lightMode+1);
            if(input.bKey.wasPressedThisFrame) SetBloom(bloom.weight<.1f);
            float horizontal=(input.rightArrowKey.isPressed ? 1 : 0)-(input.leftArrowKey.isPressed ? 1 : 0);
            float vertical=(input.upArrowKey.isPressed ? 1 : 0)-(input.downArrowKey.isPressed ? 1 : 0);
            if(horizontal!=0 || vertical!=0)
                SetAngle(yaw+horizontal*65*Time.deltaTime,Mathf.Clamp(pitch+vertical*45*Time.deltaTime,-5,66));
        }
    }
}
