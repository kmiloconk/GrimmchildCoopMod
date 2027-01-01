
using System.Collections.Generic;
using UnityEngine;

namespace GrimmchildCoopMod
{
    public class GrimmchildGeoCollector : MonoBehaviour
    {
        private const float PickupRadius = 0.95f;
        private const float SearchInterval = 0.08f;

        // Let the Knight handle nearby Geo normally.
        private const float KnightPriorityRadius = 0.95f;

        private Player2Controller controller;
        private float searchTimer;

        // Prevent collecting the same Geo multiple times.
        private readonly HashSet<GeoControl> claimedGeo =
            new HashSet<GeoControl>();
        private GrimmchildGeoPickupEffects pickupEffects;

        private void Awake()
        {
            controller = GetComponent<Player2Controller>();

            pickupEffects =
                GetComponent<GrimmchildGeoPickupEffects>();

            if (pickupEffects == null)
            {
                pickupEffects =
                    gameObject.AddComponent<GrimmchildGeoPickupEffects>();
            }
        }

        private void Update()
        {
            searchTimer -= Time.deltaTime;

            if (searchTimer > 0f)
                return;

            searchTimer = SearchInterval;

            if (controller == null ||
                !controller.isActiveAndEnabled ||
                controller.IsDead ||
                HeroController.instance == null)
            {
                return;
            }

            // Remove inactive pooled Geo from the claim list.
            claimedGeo.RemoveWhere(geo =>
                geo == null ||
                !geo.gameObject.activeInHierarchy);

            CollectNearbyGeo();
        }

        private void CollectNearbyGeo()
        {
            Collider2D[] nearby =
                Physics2D.OverlapCircleAll(
                    transform.position,
                    PickupRadius,
                    ~0);

            foreach (Collider2D collider in nearby)
            {
                if (collider == null)
                    continue;

                GeoControl geo =
                    collider.GetComponentInParent<GeoControl>();

                if (geo == null ||
                    !geo.enabled ||
                    !geo.gameObject.activeInHierarchy ||
                    claimedGeo.Contains(geo))
                {
                    continue;
                }

                // Avoid racing the Knight's own pickup.
                Vector2 knightPosition =
                    HeroController.instance.transform.position;

                Vector2 geoPosition =
                    geo.transform.position;

                float knightDistanceSquared =
                    (knightPosition - geoPosition).sqrMagnitude;

                if (knightDistanceSquared <
                    KnightPriorityRadius * KnightPriorityRadius)
                {
                    continue;
                }

                int amount = GetGeoValue(geo);

                if (amount <= 0)
                    continue;

                Vector3 pickupPosition = geo.transform.position;

                claimedGeo.Add(geo);

                geo.Disable(0f);

                HeroController.instance.AddGeo(amount);

                // Play the pickup effects after successful collection.
                if (pickupEffects != null)
                {
                    pickupEffects.Play(pickupPosition);
                }

                Modding.Logger.LogDebug(
                    "[GrimmchildCoopMod] Grimmchild collected Geo: " +
                    amount);
            }
        }

        private int GetGeoValue(GeoControl geo)
        {
            if (geo == null)
                return 0;

            // Original Hollow Knight Geo values.
            switch ((int)geo.type)
            {
                case 0:
                    return 1;

                case 1:
                    return 5;

                case 2:
                    return 25;

                default:
                    return 0;
            }
        }

        private void OnDisable()
        {
            claimedGeo.Clear();
            searchTimer = 0f;
        }
    }
}

