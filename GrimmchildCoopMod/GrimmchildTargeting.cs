using InControl;
using UnityEngine;

namespace GrimmchildCoopMod
{
    public class GrimmchildTargeting : MonoBehaviour
    {
        // ===== TARGETING SETTINGS =====
        private const float SearchInterval = 0.25f;
        private const float AcquireDistance = 12f;
        private const float LoseDistance = 15f;
        private const float StickPressThreshold = 0.70f;
        private const float StickReleaseThreshold = 0.30f;
        private const float DirectionDotThreshold = 0.50f;

        // ===== MARKER SETTINGS =====
        private const float MarkerVerticalOffset = 0f;
        private const float MarkerWorldWidth = 3f;
        private static readonly Color MarkerColor =
            new Color(1f, 0.18f, 0.22f, 0.95f);

        private Player2Controller controller;
        private HealthManager currentTarget;
        private float searchTimer;
        private InputDevice previousDevice;
        private bool stickArmed;

        private GameObject markerObject;
        private SpriteRenderer markerRenderer;
        private Texture2D generatedTexture;
        private Sprite generatedSprite;

        public HealthManager CurrentTarget
        {
            get { return currentTarget; }
        }

        private void Awake()
        {
            controller = GetComponent<Player2Controller>();
            CreateMarker();
        }

        private void OnEnable()
        {
            searchTimer = 0f;
            previousDevice = null;
            stickArmed = false;
            currentTarget = null;

            if (markerObject == null)
                CreateMarker();
            else
                markerObject.SetActive(false);
        }

        private void Update()
        {
            
            if (controller == null || !controller.CanTargetEnemies ||
                GameManager.instance == null ||
                !GameManager.instance.IsGameplayScene())
            {
                currentTarget = null;
                HideMarker();
                ResetStickInput();
                return;
            }

            searchTimer -= Time.deltaTime;

            if (searchTimer <= 0f)
            {
                searchTimer = SearchInterval;

                if (!IsValidTarget(currentTarget, LoseDistance))
                    currentTarget = FindNearestTarget();
            }

            HandleRightStick();
        }

        private void LateUpdate()
        {
            if (markerObject == null)
                CreateMarker();

            if (currentTarget == null ||
                !IsValidTarget(currentTarget, LoseDistance))
            {
                HideMarker();
                return;
            }

            if (!markerObject.activeSelf)
                markerObject.SetActive(true);

            Vector3 targetPosition = currentTarget.transform.position;
            markerObject.transform.position = new Vector3(
                targetPosition.x,
                targetPosition.y + MarkerVerticalOffset,
                targetPosition.z - 1f);
        }

        private void HandleRightStick()
        {
            InputDevice device = InputManager.GetPlayer2Device();

            if (device == null)
            {
                ResetStickInput();
                return;
            }

            Vector2 stick = new Vector2(
                device.RightStickX.Value,
                device.RightStickY.Value);

            // A changed controller must be released before switching.
            if (!object.ReferenceEquals(device, previousDevice))
            {
                previousDevice = device;
                stickArmed =
                    stick.sqrMagnitude <=
                    StickReleaseThreshold * StickReleaseThreshold;
                return;
            }

            if (stick.sqrMagnitude <=
                StickReleaseThreshold * StickReleaseThreshold)
            {
                stickArmed = true;
                return;
            }

            if (!stickArmed ||
                stick.sqrMagnitude <
                StickPressThreshold * StickPressThreshold)
            {
                return;
            }

            // Require returning the stick to center for the next selection.
            stickArmed = false;
            SelectTargetInDirection(stick.normalized);
        }

        private void ResetStickInput()
        {
            previousDevice = null;
            stickArmed = false;
        }

        private bool IsValidTarget(HealthManager enemy, float maxDistance)
        {
            if (enemy == null || !enemy.isActiveAndEnabled ||
                !enemy.gameObject.activeInHierarchy || enemy.hp <= 0)
            {
                return false;
            }

            if (enemy.transform == transform ||
                enemy.transform.IsChildOf(transform))
            {
                return false;
            }

            if (HeroController.instance != null &&
                (enemy.transform == HeroController.instance.transform ||
                 enemy.transform.IsChildOf(HeroController.instance.transform)))
            {
                return false;
            }

            Vector2 delta =
                (Vector2)enemy.transform.position -
                (Vector2)transform.position;

            return delta.sqrMagnitude <= maxDistance * maxDistance;
        }

        private HealthManager FindNearestTarget()
        {
            HealthManager[] enemies =
                UnityEngine.Object.FindObjectsOfType<HealthManager>();

            HealthManager nearest = null;
            float nearestDistanceSquared = float.MaxValue;

            foreach (HealthManager enemy in enemies)
            {
                if (!IsValidTarget(enemy, AcquireDistance))
                    continue;

                float distanceSquared =
                    ((Vector2)enemy.transform.position -
                     (Vector2)transform.position).sqrMagnitude;

                if (distanceSquared < nearestDistanceSquared)
                {
                    nearestDistanceSquared = distanceSquared;
                    nearest = enemy;
                }
            }

            return nearest;
        }

        private void SelectTargetInDirection(Vector2 direction)
        {
            HealthManager[] enemies =
                UnityEngine.Object.FindObjectsOfType<HealthManager>();

            Vector2 origin = currentTarget != null &&
                             IsValidTarget(currentTarget, LoseDistance)
                ? (Vector2)currentTarget.transform.position
                : (Vector2)transform.position;

            HealthManager best = null;
            float bestDistanceSquared = float.MaxValue;
            float bestAlignment = -1f;

            foreach (HealthManager enemy in enemies)
            {
                if (enemy == currentTarget ||
                    !IsValidTarget(enemy, AcquireDistance))
                {
                    continue;
                }

                Vector2 delta =
                    (Vector2)enemy.transform.position - origin;

                float distanceSquared = delta.sqrMagnitude;

                if (distanceSquared < 0.01f)
                    continue;

                float alignment =
                    Vector2.Dot(delta.normalized, direction);

                // Only candidates in the indicated direction are eligible.
                if (alignment < DirectionDotThreshold)
                    continue;

                if (distanceSquared < bestDistanceSquared - 0.001f ||
                    (Mathf.Abs(distanceSquared - bestDistanceSquared) <= 0.001f &&
                     alignment > bestAlignment))
                {
                    best = enemy;
                    bestDistanceSquared = distanceSquared;
                    bestAlignment = alignment;
                }
            }

            // No candidate in that direction: preserve the current lock.
            if (best != null)
                currentTarget = best;
        }

        private void CreateMarker()
        {
            if (markerObject != null)
                return;

            markerObject = new GameObject("Grimmchild Target Marker");
            markerRenderer = markerObject.AddComponent<SpriteRenderer>();

            // Search for a map marker that is available as a Unity Sprite.
            // Some Hollow Knight UI sprites may exist only as tk2d assets.
            Sprite sprite = FindNativeMapMarkerSprite();

            if (sprite == null)
            {
                sprite = CreateFallbackReticle();
                Modding.Logger.Log(
                    "[GrimmchildCoopMod] Native map marker Sprite not found; using target reticle fallback.");
            }

            markerRenderer.sprite = sprite;
            markerRenderer.color = MarkerColor;
            markerRenderer.sortingOrder = 500;

            float nativeWidth = Mathf.Max(sprite.bounds.size.x, 0.001f);
            float scale = MarkerWorldWidth / nativeWidth;
            markerObject.transform.localScale = new Vector3(scale, scale, 1f);

            UnityEngine.Object.DontDestroyOnLoad(markerObject);
            markerObject.SetActive(false);
        }

        private Sprite FindNativeMapMarkerSprite()
        {
            const string targetSpriteName =
                "Map_pin_selector0002";

            Sprite[] sprites =
                Resources.FindObjectsOfTypeAll<Sprite>();

            foreach (Sprite sprite in sprites)
            {
                if (sprite == null)
                    continue;

                if (sprite.name == targetSpriteName)
                {
                    Modding.Logger.LogDebug(
                        "[GrimmchildCoopMod] Original map marker found: " +
                        sprite.name);

                    return sprite;
                }
            }

            Modding.Logger.LogDebug(
                "[GrimmchildCoopMod] Original map marker not loaded: " +
                targetSpriteName);

            return null;
        }

        private Sprite CreateFallbackReticle()
        {
            const int size = 96;
            const float center = 47.5f;
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float absX = Mathf.Abs(dx);
                    float absY = Mathf.Abs(dy);
                    float radius = Mathf.Sqrt(dx * dx + dy * dy);

                    bool ring = Mathf.Abs(radius - 17.5f) < 1.7f;
                    bool vertical = absX < 1.6f &&
                                    absY >= 18f && absY <= 42f;
                    bool horizontal = absY < 1.6f &&
                                      absX >= 18f && absX <= 42f;
                    bool tips = (absY >= 32f && absY <= 42f &&
                                 absX <= (42f - absY) * 0.32f) ||
                                (absX >= 32f && absX <= 42f &&
                                 absY <= (42f - absX) * 0.32f);

                    pixels[y * size + x] =
                        (ring || vertical || horizontal || tips)
                            ? Color.white : Color.clear;
                }
            }

            generatedTexture = new Texture2D(
                size, size, TextureFormat.RGBA32, false);
            generatedTexture.name = "Grimmchild Target Reticle Texture";
            generatedTexture.filterMode = FilterMode.Bilinear;
            generatedTexture.wrapMode = TextureWrapMode.Clamp;
            generatedTexture.SetPixels(pixels);
            generatedTexture.Apply();

            generatedSprite = Sprite.Create(
                generatedTexture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                64f);
            generatedSprite.name = "Grimmchild Target Reticle";

            return generatedSprite;
        }

        private void HideMarker()
        {
            if (markerObject != null && markerObject.activeSelf)
                markerObject.SetActive(false);
        }

        private void OnDisable()
        {
            currentTarget = null;
            searchTimer = 0f;
            ResetStickInput();
            HideMarker();
        }

        private void OnDestroy()
        {
            if (markerObject != null)
                UnityEngine.Object.Destroy(markerObject);

            if (generatedSprite != null)
                UnityEngine.Object.Destroy(generatedSprite);

            if (generatedTexture != null)
                UnityEngine.Object.Destroy(generatedTexture);
        }
    }
}
