using UnityEngine;

namespace GrimmchildCoopMod
{
    public class GrimmchildGeoPickupEffects : MonoBehaviour
    {
        private const float SoundVolume = 1.0f;

        private AudioClip sound1;
        private AudioClip sound2;
        private float nextAudioLookupTime;

        private ParticleSystem particles;
        private Material particleMaterial;
        private Texture2D particleTexture;

        public void Play(Vector3 position)
        {
            PlaySound(position);
            PlayVisual(position);
        }

        private void PlaySound(Vector3 position)
        {
            // Look up vanilla assets only occasionally if not loaded yet.
            if ((sound1 == null || sound2 == null) &&
                Time.unscaledTime >= nextAudioLookupTime)
            {
                nextAudioLookupTime = Time.unscaledTime + 5f;

                foreach (AudioClip clip in
                         Resources.FindObjectsOfTypeAll<AudioClip>())
                {
                    if (clip == null)
                        continue;

                    if (clip.name == "geo_small_collect_1")
                        sound1 = clip;
                    else if (clip.name == "geo_small_collect_2")
                        sound2 = clip;

                    if (sound1 != null && sound2 != null)
                        break;
                }
            }

            AudioClip selected = Random.Range(0, 2) == 0
                ? sound1
                : sound2;

            if (selected == null)
                selected = sound1 != null ? sound1 : sound2;

            if (selected != null)
                AudioSource.PlayClipAtPoint(selected, position, SoundVolume);
        }

        private void PlayVisual(Vector3 position)
        {
            if (particles == null)
                CreateEmitter();

            if (particles == null)
                return;

            // World-space simulation keeps earlier sparks in place.
            particles.transform.position = position;

            if (!particles.isPlaying)
                particles.Play();

            particles.Emit(8);
        }

        private void CreateEmitter()
        {
            GameObject emitter = new GameObject("Grimmchild Geo Pickup FX");
            emitter.transform.SetParent(transform, false);
            emitter.transform.position = transform.position;

            particles = emitter.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 256;
            main.startLifetime =
                new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
            main.startSpeed =
                new ParticleSystem.MinMaxCurve(0.65f, 1.55f);
            main.startSize =
                new ParticleSystem.MinMaxCurve(0.06f, 0.13f);
            main.startColor = new Color(1f, 0.96f, 0.80f, 1f);

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.1f;

            ParticleSystem.ColorOverLifetimeModule fade =
                particles.colorOverLifetime;
            fade.enabled = true;

            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.8f, 0.45f),
                    new GradientAlphaKey(0f, 1f)
                });
            fade.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystemRenderer renderer =
                emitter.GetComponent<ParticleSystemRenderer>();

            if (renderer != null)
            {
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.sortingOrder = 100;

                Shader shader = Shader.Find("Sprites/Default");
                if (shader != null)
                {
                    particleTexture = CreateSparkTexture();
                    particleMaterial = new Material(shader);
                    particleMaterial.mainTexture = particleTexture;
                    renderer.sharedMaterial = particleMaterial;
                }
            }

            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private static Texture2D CreateSparkTexture()
        {
            const int size = 16;
            Texture2D texture = new Texture2D(
                size, size, TextureFormat.ARGB32, false);

            texture.name = "Grimmchild Geo Spark";
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(
                        (x + 0.5f - size * 0.5f) / (size * 0.5f));
                    float dy = Mathf.Abs(
                        (y + 0.5f - size * 0.5f) / (size * 0.5f));
                    float alpha = Mathf.Clamp01((1f - dx - dy) * 2.5f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply();
            return texture;
        }

        private void OnDisable()
        {
            if (particles != null)
            {
                particles.Stop(
                    true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void OnDestroy()
        {
            if (particleMaterial != null)
                Destroy(particleMaterial);

            if (particleTexture != null)
                Destroy(particleTexture);
        }
    }
}
