using UnityEngine;

namespace LumenariArena
{
    public sealed class EnemyRagdollExhibit : MonoBehaviour
    {
        [SerializeField] private LumenariCombat combat;
        [SerializeField] private Transform playerAim;
        [SerializeField] private EnemyAI[] prefabs;
        private GameObject group;

        public void Configure(LumenariCombat owner, Transform aim, EnemyAI[] variants)
        {
            combat=owner; playerAim=aim; prefabs=variants;
        }

        private void Start()
        {
            combat.CombatReset += Rebuild;
            Rebuild();
        }

        private void OnDestroy()
        {
            if (combat) combat.CombatReset -= Rebuild;
        }

        private void Rebuild()
        {
            if (group)
            {
                group.SetActive(false);
                Destroy(group);
            }
            group = new GameObject("Ragdoll demonstration actors");
            group.transform.SetParent(transform,false);
            for (int i=0;i<prefabs.Length;i++)
            {
                Vector3 position = transform.TransformPoint(new Vector3((i-1.5f)*3.4f,0,0));
                var enemy = Instantiate(prefabs[i],position,Quaternion.Euler(0,180,0),group.transform);
                enemy.Initialize(combat.Health,playerAim,combat,resetWithCombat:false);
            }
        }
    }
}
