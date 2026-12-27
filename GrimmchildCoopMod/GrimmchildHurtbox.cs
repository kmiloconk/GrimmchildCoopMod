using System;
using UnityEngine;

namespace GrimmchildCoopMod
{
    public class GrimmchildHurtbox : MonoBehaviour
    {
        private Player2Controller controller;
        private bool hitProcessed;

        private void Awake()
        {
            controller =
                GetComponentInParent<Player2Controller>();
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

            /*
             * Only active, positive-damage sources
             * can hurt Grimmchild.
             */
            if (damageHero == null ||
                !damageHero.isActiveAndEnabled ||
                damageHero.damageDealt <= 0)
            {
                return;
            }

            Modding.Logger.Log(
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

        
    }
}
