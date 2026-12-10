using UnityEngine;

namespace LumenariArena
{
    [DisallowMultipleComponent]
    public sealed class LumenariAnimationPreview : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private string[] states;
        [SerializeField] private ParticleSystem[] effects;
        [SerializeField] private Camera previewCamera;
        [SerializeField] private Vector3 frontPosition;
        [SerializeField] private Vector3 rearPosition;
        [SerializeField] private Vector3 threeQuarterPosition;
        private int cameraView = 2;
        private bool paused;

        public void Configure(Animator target, string[] animationStates, ParticleSystem[] visualEffects,
            Camera camera, Vector3 front, Vector3 rear, Vector3 threeQuarter)
        {
            animator = target;
            states = animationStates;
            effects = visualEffects;
            previewCamera = camera;
            frontPosition = front;
            rearPosition = rear;
            threeQuarterPosition = threeQuarter;
        }

        private void Update()
        {
            for (int i = 0; i < states.Length; i++)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)))
                    Play(i);

            for (int i = 0; i < effects.Length; i++)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.F1 + i)))
                    PlayEffect(i);

            if (Input.GetKeyDown(KeyCode.Space))
            {
                paused = !paused;
                animator.speed = paused ? 0 : 1;
            }

            if (Input.GetKeyDown(KeyCode.C))
            {
                cameraView = (cameraView + 1) % 3;
                previewCamera.transform.position = cameraView == 0 ? frontPosition :
                    cameraView == 1 ? rearPosition : threeQuarterPosition;
                previewCamera.transform.LookAt(animator.transform.position + Vector3.up * 1.04f);
            }
        }

        public void Play(int index)
        {
            animator.Play(states[index], 0, 0f);
        }

        public void PlayEffect(int index)
        {
            var effect = effects[index];
            bool stop = effect.main.loop && effect.isPlaying;
            effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (!stop)
                effect.Play(true);
        }
    }
}
