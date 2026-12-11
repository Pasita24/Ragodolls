using UnityEngine;
using UnityEngine.InputSystem;

namespace LumenariArena
{
    public sealed partial class LumenariPlayerController
    {
        private LumenariCombat combat;
        private HealthComponent combatHealth;
        private InputAction nova, spear, dodge, training;
        private float CombatSpeedScale => combat ? combat.MovementScale : 1f;

        private void BindCombat()
        {
            combat = GetComponent<LumenariCombat>();
            if (!combat)
                return;

            combatHealth = GetComponent<HealthComponent>();
            combatHealth.Died += OnCombatDeath;
            nova = input.AddAction("FrostNova", InputActionType.Button, "<Keyboard>/q");
            spear = input.AddAction("GlacialSpear", InputActionType.Button, "<Keyboard>/e");
            dodge = input.AddAction("DirectionalDodge", InputActionType.Button, "<Keyboard>/leftAlt");
            training = input.AddAction("ToggleTraining", InputActionType.Button, "<Keyboard>/t");
        }

        private void OnCombatDeath(DamageInfo hit)
        {
            if (!dead)
                Die();
        }

        private void ReadCombat(bool primary, bool ableToAct, Vector2 direction, float cameraYaw)
        {
            if (!combat || !captured || dead)
                return;

            if (training.WasPressedThisFrame())
                combat.ToggleTraining();
            if (!ableToAct)
                return;

            if (dodge.WasPressedThisFrame())
            {
                var horizontal = Quaternion.Euler(0, cameraYaw, 0);
                Vector3 forward = Airborne && orbitCamera ? orbitCamera.ViewForward : horizontal * Vector3.forward;
                Vector3 heading = forward * direction.y + horizontal * Vector3.right * direction.x;
                if (Airborne)
                    heading += Vector3.up * ((ascend.IsPressed() ? 1f : 0f) - (descend.IsPressed() ? 1f : 0f));
                if (combat.TryDodge(heading))
                {
                    requestedVelocity = Vector3.zero;
                    return;
                }
            }

            if (primary)
                combat.TryIceBolt();
            else if (nova.WasPressedThisFrame())
                combat.TryNova();
            else if (spear.WasPressedThisFrame())
                combat.TrySpear();
        }

        private void MoveDodge(float dt)
        {
            Vector3 displacement = combat.DodgeStep(dt);
            if (Airborne)
                LimitFlightDisplacement(ref displacement);
            else
                displacement.y = -2f * dt;
            MoveController(displacement, dt);
        }
    }
}
