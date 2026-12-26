using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.Rendering;

namespace GrenadeGlow
{
    /// <summary>What the glow looks like. A new one is made only when a setting changes.</summary>
    internal sealed class GlowLook
    {
        public Color Color;
        public float Brightness;
        public float HaloRadius;
        public bool Light;
        public bool ThroughWalls;
        public bool Rgb;
        public float OthersRange;
    }

    /// <summary>
    /// The glow on one thrown grenade: its model drawn again in glowing colour, a soft halo that
    /// always faces the camera, and a small light. The first two can show through walls.
    ///
    /// Every glow shares one mesh and two materials, and only the halo is touched each frame.
    ///
    /// An injected IL2CPP component: nothing may escape the methods Unity calls.
    /// </summary>
    public sealed class GlowEffect : MonoBehaviour
    {
        public GlowEffect(IntPtr pointer) : base(pointer) { }

        // A grenade is a few pixels wide at 30 m, so the halo stops shrinking at this share of
        // the distance to the camera.
        private const float MinRadiusPerMetre = 0.01f;

        // Up close the halo is held to this share of the distance, so it never fills the screen.
        private const float MaxRadiusPerMetre = 0.15f;

        // A grenade leaves the hand right in front of the eyes, where the glow would flash in the player's
        // face: nothing shows for the first moment (seconds), then it fades in as the grenade flies off.
        private const float HiddenTime = 0.15f;
        private const float FadeTime = 0.35f;

        // Metres inside the edge of the range over which someone else's grenade fades in and out.
        private const float RangeFade = 3f;

        // Moves the halo in front of the model and mostly clear of the ground it rests on.
        private const float TowardsCamera = 0.08f;

        // The glowing copy is this much larger than the part it covers, so it lies just in front of it.
        private const float ShellScale = 1.02f;

        // The models name their meshes by level of detail: weapon_grenade_rgo_LOD1.
        private static readonly Regex LowerDetail = new Regex("_LOD[1-9]", RegexOptions.IgnoreCase);

        // Seconds for RGB mode to go once through every colour: a few times on a normal fuse.
        private const float RgbCycle = 1f;

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int ZTestId = Shader.PropertyToID("_ZTest");

        private readonly List<GameObject> _shells = new List<GameObject>();
        private static Material _shellMaterial;
        private static Material _haloMaterial;
        private static Mesh _haloMesh;
        private static GlowLook _materialLook;
        private static Color _rgb;
        private static int _rgbFrame = -1;

        private Func<GlowLook> _look;
        private Func<Camera> _camera;
        private GlowLook _shown;
        private Camera _lastCamera;
        private Transform _cameraTransform;
        private Transform _centre;
        private GameObject _haloObject;
        private Vector3 _scale;
        private float _radius;
        private float _thrownAt;
        private float _strength;
        private bool _mine;
        private bool _visible;
        private Transform _halo;
        private Light _light;
        private bool _failed;

        /// <summary>Returns null when the shader is missing, which leaves the grenade as vanilla.</summary>
        internal static GlowEffect Attach(GameObject grenade, Func<GlowLook> look, Func<Camera> camera, bool mine)
        {
            if (!SharedReady())
            {
                return null;
            }

            List<MeshRenderer> sources = ModelRenderers(grenade);
            GameObject root = new GameObject("GrenadeGlow");
            root.transform.SetParent(grenade.transform, false);
            root.transform.position = Centre(grenade, sources);

            GlowEffect glow = root.AddComponent<GlowEffect>();
            glow._look = look;
            glow._camera = camera;
            glow._mine = mine;
            glow.Build(sources, grenade.layer);
            glow.Refresh();
            return glow;
        }

        private void OnDestroy()
        {
            // The shells hang on the model's own parts, so they outlive this object on a smoke
            // grenade, which stays in the world after it goes off.
            foreach (GameObject shell in _shells)
            {
                if (shell != null)
                {
                    Destroy(shell);
                }
            }
        }

        /// <summary>Makes what all glows share on the first throw. False when the shader is missing.</summary>
        private static bool SharedReady()
        {
            if (_haloMesh != null)
            {
                return true;
            }

            Shader shader = Shader.Find("Hidden/Internal-Colored");
            if (shader == null)
            {
                return false;
            }

            _shellMaterial = Additive(shader);
            _haloMaterial = Additive(shader);
            _haloMaterial.SetFloat("_Cull", (int)CullMode.Off);
            _haloMesh = HaloMesh();
            _materialLook = null;
            return true;
        }

        [HideFromIl2Cpp]
        private void Build(List<MeshRenderer> sources, int layer)
        {
            foreach (MeshRenderer source in sources)
            {
                Mesh mesh = source.GetComponent<MeshFilter>().sharedMesh;
                Material[] materials = new Material[mesh.subMeshCount];
                for (int i = 0; i < materials.Length; i++)
                {
                    materials[i] = _shellMaterial;
                }

                GameObject shell = Drawable("GrenadeGlowShell", source.transform, source.gameObject.layer, mesh);
                shell.GetComponent<MeshRenderer>().sharedMaterials = materials;
                Vector3 middle = mesh.bounds.center;
                const float Back = 1f - ShellScale;
                shell.transform.localScale = new Vector3(ShellScale, ShellScale, ShellScale);
                shell.transform.localPosition = new Vector3(middle.x * Back, middle.y * Back, middle.z * Back);
                shell.SetActive(false);
                _shells.Add(shell);
            }

            _centre = transform;
            _scale = _centre.lossyScale;

            _haloObject = Drawable("Halo", _centre, layer, _haloMesh);
            _haloObject.GetComponent<MeshRenderer>().sharedMaterial = _haloMaterial;
            _haloObject.SetActive(false);
            _halo = _haloObject.transform;
            _halo.localScale = new Vector3();

            _light = gameObject.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.shadows = LightShadows.None;
            _light.range = 2.5f;
            _light.enabled = false;

            _thrownAt = Time.time;
        }

        private void LateUpdate()
        {
            if (_failed)
            {
                return;
            }

            try
            {
                Refresh();
            }
            catch (Exception e)
            {
                _failed = true;
                GrenadeGlowPlugin.Logger.LogError("The glow on a grenade stopped updating: " + e);
            }
        }

        [HideFromIl2Cpp]
        private void Refresh()
        {
            Camera camera = _camera();
            if (camera == null)
            {
                return;
            }

            if (!ReferenceEquals(camera, _lastCamera))
            {
                _lastCamera = camera;
                _cameraTransform = camera.transform;
            }

            _cameraTransform.GetPositionAndRotation(out Vector3 eye, out Quaternion facing);
            Vector3 centre = _centre.position;
            float x = eye.x - centre.x;
            float y = eye.y - centre.y;
            float z = eye.z - centre.z;
            float distance = (float)Math.Sqrt(x * x + y * y + z * z);

            GlowLook look = _look();
            float strength = Strength(look, distance);
            if (strength <= 0f)
            {
                SetVisible(false, look);
                return;
            }

            if (look != _shown)
            {
                Show(look);
            }

            SetVisible(true, look);
            if (strength != _strength)
            {
                _strength = strength;
                _light.intensity = look.Brightness * strength;
            }

            if (look.Rgb)
            {
                CycleColour(look);
            }

            if (look.HaloRadius <= 0f)
            {
                return;
            }

            // At most half way, so the halo never ends up behind the camera.
            float step = distance > 2f * TowardsCamera ? TowardsCamera / distance : 0.5f;
            centre.x += x * step;
            centre.y += y * step;
            centre.z += z * step;
            _halo.SetPositionAndRotation(centre, facing);

            float radius = Math.Max(look.HaloRadius, distance * MinRadiusPerMetre);
            radius = Math.Min(radius, distance * MaxRadiusPerMetre) * strength;
            if (radius != _radius)
            {
                // The halo's size is in metres whatever the grenade model is scaled by.
                _radius = radius;
                _halo.localScale = new Vector3 { x = radius / _scale.x, y = radius / _scale.y, z = radius / _scale.z };
            }
        }

        /// <summary>
        /// 0 (hidden) to 1 (full glow). It rises just after the throw, and for someone else's grenade it
        /// falls to nothing at the edge of the range. The player's own glow at any distance.
        /// </summary>
        [HideFromIl2Cpp]
        private float Strength(GlowLook look, float distance)
        {
            float strength = Math.Min(1f, (Time.time - _thrownAt - HiddenTime) / FadeTime);
            return _mine ? strength : Math.Min(strength, (look.OthersRange - distance) / RangeFade);
        }

        [HideFromIl2Cpp]
        private void SetVisible(bool visible, GlowLook look)
        {
            if (visible == _visible)
            {
                return;
            }

            _visible = visible;
            foreach (GameObject shell in _shells)
            {
                // A part of the model can be destroyed before the grenade is.
                if (shell != null)
                {
                    shell.SetActive(visible);
                }
            }
            _haloObject.SetActive(visible && look.HaloRadius > 0f);
            _light.enabled = visible && look.Light;
        }

        /// <summary>Applies the settings. Runs on the throw and when a setting changes, not every frame.</summary>
        [HideFromIl2Cpp]
        private void Show(GlowLook look)
        {
            _shown = look;
            if (look != _materialLook)
            {
                _materialLook = look;
                float depthTest = (float)(look.ThroughWalls ? CompareFunction.Always : CompareFunction.LessEqual);
                PaintMaterials(look.Color, look.Brightness);
                _shellMaterial.SetFloat(ZTestId, depthTest);
                _haloMaterial.SetFloat(ZTestId, depthTest);
            }

            _haloObject.SetActive(_visible && look.HaloRadius > 0f);
            _light.enabled = _visible && look.Light;
            _light.color = look.Color;
            _light.intensity = look.Brightness * _strength;
        }

        /// <summary>RGB mode. The materials are shared, so the first glow of a frame colours them for all.</summary>
        [HideFromIl2Cpp]
        private void CycleColour(GlowLook look)
        {
            int frame = Time.frameCount;
            if (frame != _rgbFrame)
            {
                _rgbFrame = frame;
                _rgb = Rainbow(Time.time % RgbCycle / RgbCycle);
                PaintMaterials(_rgb, look.Brightness);
            }

            if (look.Light)
            {
                _light.color = _rgb;
            }
        }

        private static void PaintMaterials(Color colour, float brightness)
        {
            Color glow = new Color { r = colour.r * brightness, g = colour.g * brightness, b = colour.b * brightness, a = 1f };
            _shellMaterial.SetColor(ColorId, glow);
            _haloMaterial.SetColor(ColorId, glow);
        }

        /// <summary>The full-strength colour at this point of the colour wheel, 0 to 1 from red back to red.</summary>
        private static Color Rainbow(float hue) => new Color
        {
            r = Channel(hue * 6f),
            g = Channel(hue * 6f + 4f),
            b = Channel(hue * 6f + 2f),
            a = 1f
        };

        private static float Channel(float sixth)
        {
            float level = System.Math.Abs(sixth % 6f - 3f) - 1f;
            return level < 0f ? 0f : level > 1f ? 1f : level;
        }

        /// <summary>The parts of the model that are drawn, at the closest level of detail only.</summary>
        private static List<MeshRenderer> ModelRenderers(GameObject grenade)
        {
            List<MeshRenderer> found = new List<MeshRenderer>();
            foreach (MeshRenderer renderer in grenade.GetComponentsInChildren<MeshRenderer>())
            {
                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                if (renderer.enabled && filter != null && filter.sharedMesh != null
                    && !LowerDetail.IsMatch(filter.sharedMesh.name)
                    && renderer.shadowCastingMode != ShadowCastingMode.ShadowsOnly)
                {
                    found.Add(renderer);
                }
            }
            return found;
        }

        private static Vector3 Centre(GameObject grenade, List<MeshRenderer> renderers)
        {
            if (renderers.Count == 0)
            {
                return grenade.transform.position;
            }

            Bounds bounds = renderers[0].bounds;
            foreach (MeshRenderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }
            return bounds.center;
        }

        private static GameObject Drawable(string name, Transform parent, int layer, Mesh mesh)
        {
            GameObject go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            // Otherwise the engine skips it as soon as a wall hides the grenade.
            renderer.allowOcclusionWhenDynamic = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        private static Material Additive(Shader shader)
        {
            Material material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            material.SetFloat("_SrcBlend", (int)BlendMode.One);
            material.SetFloat("_DstBlend", (int)BlendMode.One);
            material.SetFloat("_ZWrite", 0);
            material.SetFloat("_Cull", (int)CullMode.Back);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return material;
        }

        /// <summary>A flat disc, radius 1, brightest in the middle and fading to nothing at the rim.</summary>
        private static Mesh HaloMesh()
        {
            const int Rings = 12;
            const int Segments = 32;

            List<Vector3> vertices = new List<Vector3>();
            List<Color> colors = new List<Color>();
            List<int> triangles = new List<int>();
            for (int ring = 0; ring <= Rings; ring++)
            {
                float r = (float)ring / Rings;
                float fade = (1f - r) * (1f - r) * (1f - r) * 0.6f;
                for (int s = 0; s < Segments; s++)
                {
                    float angle = s * Mathf.PI * 2f / Segments;
                    vertices.Add(new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, 0f));
                    colors.Add(new Color(fade, fade, fade, 1f));

                    if (ring < Rings)
                    {
                        int a = ring * Segments + s;
                        int b = ring * Segments + (s + 1) % Segments;
                        triangles.AddRange(new[] { a, a + Segments, b, b, a + Segments, b + Segments });
                    }
                }
            }

            Mesh mesh = new Mesh { name = "GrenadeGlowHalo", hideFlags = HideFlags.HideAndDontSave };
            mesh.vertices = vertices.ToArray();
            mesh.colors = colors.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
