using System;
using UnityEngine;

namespace GrimmchildCoopMod
{
    public class GrimmchildHurtbox : MonoBehaviour
    {
        private Player2Controller controller;
        private bool hitProcessed;

        private CircleCollider2D hurtboxCircle;

        private int explosionLayerMask;

        private readonly Collider2D[] explosionResults =
            new Collider2D[32];
        private const float GasExplosionCheckInterval = 0.03f;

        private float gasExplosionCheckTimer;


        private void Awake()
        {
            controller =
                GetComponentInParent<Player2Controller>();

            hurtboxCircle =
                GetComponent<CircleCollider2D>();

            int attackLayer =
                LayerMask.NameToLayer("Attack");

            explosionLayerMask =
                attackLayer >= 0 ? 1 << attackLayer : 0;
        }

        private void Update()
        {
            if (controller == null ||
                !controller.isActiveAndEnabled ||
                controller.IsDead ||
                controller.IsDodging ||
                hitProcessed ||
                !GrimmchildCoopMod.Settings.GrimmchildVulnerable ||
                hurtboxCircle == null ||
                !hurtboxCircle.enabled ||
                explosionLayerMask == 0)
            {
                return;
            }

            gasExplosionCheckTimer -= Time.deltaTime;

            if (gasExplosionCheckTimer > 0f)
                return;

            gasExplosionCheckTimer =
                GasExplosionCheckInterval;

            // Get Grimmchild's hurtbox position and radius.
            Vector2 center =
                hurtboxCircle.transform.TransformPoint(
                    hurtboxCircle.offset);

            Vector3 scale =
                hurtboxCircle.transform.lossyScale;

            float radius =
                hurtboxCircle.radius *
                Mathf.Max(
                    Mathf.Abs(scale.x),
                    Mathf.Abs(scale.y));

            // Search only objects on the Attack layer.
            Collider2D[] nearby =
                Physics2D.OverlapCircleAll(
                    center,
                    radius,
                    explosionLayerMask);

            foreach (Collider2D other in nearby)
            {
                if (other == null ||
                    !other.enabled ||
                    !other.gameObject.activeInHierarchy)
                {
                    continue;
                }

                // Only recognize the verified vanilla explosion.
                if (other.gameObject.name !=
                    "Gas Explosion L(Clone)")
                {
                    continue;
                }

                if (!(other is CircleCollider2D))
                    continue;

                // Apply damage using the existing health system.
                hitProcessed = true;

                controller.Kill();

                break;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryReceiveDamage(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryReceiveDamage(other);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision != null)
            {
                TryReceiveDamage(collision.collider);
            }
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (collision != null)
            {
                TryReceiveDamage(collision.collider);
            }
        }

        public void ResetHit()
        {
            hitProcessed = false;
        }

        private void TryReceiveDamage(Collider2D other)
        {
            if (hitProcessed)
                return;

            if (controller == null ||
                controller.IsDead ||
                controller.IsDodging ||
                other == null)
            {
                return;
            }

            // Vulnerability disabled in the mod settings.
            if (!GrimmchildCoopMod.Settings.GrimmchildVulnerable)
                return;

            if (other.transform == transform ||
                other.transform.IsChildOf(controller.transform))
            {
                return;
            }

            DamageHero damageHero = FindDamageHero(other);

            bool isNormalDamage =
                damageHero != null &&
                damageHero.isActiveAndEnabled &&
                damageHero.damageDealt > 0;

            bool isGasExplosion =
                IsKnownGasExplosion(other);

            if (!isNormalDamage && !isGasExplosion)
            {
                return;
            }

            Modding.Logger.LogDebug(
                "[GrimmchildCoopMod] Grimmchild received damage from: " +
                other.gameObject.name +
                " | Damage source: " +
                damageHero.gameObject.name +
                " | Damage: " +
                damageHero.damageDealt);

            hitProcessed = true;

            controller.Kill();
        }

        private DamageHero FindDamageHero(Collider2D other)
        {
            if (other == null)
                return null;

            /*
             * First, check the collider itself.
             */
            DamageHero damageHero =
                other.GetComponent<DamageHero>();

            if (damageHero != null)
                return damageHero;

            /*
             * Check the collider's parent hierarchy.
             * This supports enemies whose damage component
             * is attached to a parent object.
             */
            damageHero =
                other.GetComponentInParent<DamageHero>();

            if (damageHero != null)
                return damageHero;

            /*
             * Check only the attached Rigidbody2D object.
             * Do not search through unrelated child objects.
             */
            Rigidbody2D attachedBody =
                other.attachedRigidbody;

            if (attachedBody != null)
            {
                damageHero =
                    attachedBody.GetComponent<DamageHero>();

                if (damageHero != null)
                    return damageHero;
            }

            return null;
        }

        private bool IsKnownGasExplosion(Collider2D other)
        {
            if (other == null ||
                !other.enabled ||
                !other.gameObject.activeInHierarchy)
            {
                return false;
            }

            return other.gameObject.name == "Gas Explosion L(Clone)" &&
                   other.gameObject.layer ==
                       LayerMask.NameToLayer("Attack") &&
                   other is CircleCollider2D;
        }

        
    }
}
