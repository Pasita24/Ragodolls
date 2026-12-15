using System;
using UnityEngine;

namespace LumenariArena
{
    [Serializable]
    public sealed class WaveDefinition
    {
        public EnemyAI prefab;
        public EnemyAI[] lineup;
        public EnemyAI PrefabFor(int index) => lineup != null && index < lineup.Length && lineup[index] ? lineup[index] : prefab;
        [Min(1)] public int total = 3;
        [Min(1)] public int concurrent = 3;
        [Min(1)] public float health = 45;
        [Min(0)] public float damage = 8;
        [Min(.1f)] public float projectileSpeed = 13;
        [Min(.05f)] public float spawnInterval = .75f;
        [Min(.1f)] public float attackInterval = 2.8f;
        [Min(0)] public float intermission = 4f;
    }
}
