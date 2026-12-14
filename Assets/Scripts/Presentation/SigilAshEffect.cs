using System;
using System.Collections;
using System.Collections.Generic;
using LastGamble.Game;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastGamble.Presentation
{
    internal sealed class SigilAshEffect : MonoBehaviour
    {
        internal enum Profile { Card, ReturnPile, Inventory, SharedProp, Stock, Wax, Seal, Monitor, Reaper }

        private const float Hidden = 1.02f;
        private static readonly int OriginId = Shader.PropertyToID("_AshOrigin");
        private static readonly int AxisId = Shader.PropertyToID("_AshAxis");
        private static readonly int CutId = Shader.PropertyToID("_AshCut");
        private static readonly string[] LitKeywords =
        {
            "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP", "_EMISSION", "_SPECULAR_SETUP",
            "_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A", "_SURFACE_TYPE_TRANSPARENT", "_ALPHATEST_ON",
            "_ALPHAPREMULTIPLY_ON", "_SPECULARHIGHLIGHTS_OFF", "_ENVIRONMENTREFLECTIONS_OFF", "_RECEIVE_SHADOWS_OFF"
        };

        private readonly struct Flake
        {
            internal readonly Vector3 point, drift;
            internal readonly float field, angle, spin, size, lifetime, shade, initialSine;

            internal Flake(Vector3 point, float field, float size, float travel, System.Random random)
            {
                this.point = point;
                this.field = field;
                this.size = size * Mathf.Lerp(.42f,1.50f,Next(random) * Next(random));
                drift = new Vector3(Mathf.Lerp(.37f,1.4f,Next(random)),
                    Mathf.Lerp(.24f,1.15f,Next(random)), Mathf.Lerp(-.58f,.58f,Next(random))) * travel;
                angle = Next(random) * (2f * Mathf.PI);
                initialSine = Mathf.Sin(angle);
                spin = Mathf.Lerp(-8f,8f,Next(random));
                lifetime = Mathf.Lerp(.21f,.39f,Next(random));
                shade = Mathf.Lerp(.008f,.14f,Mathf.Pow(Next(random),2.6f));
            }
        }

        private readonly struct Skin
        {
            internal readonly Renderer renderer;
            internal readonly Material[] original;
            internal readonly MaterialPropertyBlock block;

            internal Skin(Renderer renderer, Material[] original)
            {
                this.renderer = renderer;
                this.original = original;
                var previous = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(previous);
                // Clearing the override explicitly lets ordinary props return to SRP batching.
                block = previous.isEmpty ? null : previous;
            }

            internal void Restore()
            {
                if (renderer == null) return;
                renderer.sharedMaterials = original;
                renderer.SetPropertyBlock(block);
            }
        }

        private sealed class Surface
        {
            internal readonly List<Skin> skins = new List<Skin>();
            internal readonly Vector3 center, axis;
            internal readonly float delay;

            internal bool spectral;
            internal Transform moving;
            internal Vector3 start, displacement;
            internal Surface(Bounds bounds, float delay,bool ghost=false)
            {
                center = bounds.center;
                spectral=ghost;
                var direction = ghost ? new Vector3(.18f,-1f,.14f).normalized : new Vector3(1f,.34f,.49f).normalized;
                float span = Vector3.Dot(bounds.size,new Vector3(direction.x,Mathf.Abs(direction.y),direction.z));
                axis = direction / Mathf.Max(.035f,span);
                this.delay = delay;
            }
        }

        private readonly List<Surface> _surfaces = new List<Surface>(12);
        private readonly List<(Flake flake, Surface owner)> _flakes = new List<(Flake,Surface)>(1800);
        // Remember where each grain left the moving surface. Detached ash travels in world space.
        private readonly List<Vector3> _released = new List<Vector3>(1800);
        private readonly List<bool> _detached = new List<bool>(1800);
        private readonly List<Vector3> _vertices = new List<Vector3>(9000);
        private readonly List<Color> _colors = new List<Color>(9000);
        private readonly List<int> _indices = new List<int>(21600);
        private readonly Dictionary<Material,Material> _variants = new Dictionary<Material,Material>();
        private MaterialPropertyBlock _scratch;
        private Shader _surfaceShader;
        private Material _flakeMaterial;
        private SigilAshSurfaces _baked,_art;
        private GameObject _drawable;
        private Mesh _mesh;
        private int _run;
        private int _variation;
        private SigilAshSurfaces _ward;

        internal static bool Enabled => true;
        internal int Samples => _flakes.Count;

        internal static SigilAshEffect For(Component owner) =>
            owner.GetComponent<SigilAshEffect>() ?? owner.gameObject.AddComponent<SigilAshEffect>();

        internal IEnumerator Play(Transform target, Profile profile, bool assembling, float duration,
            Action<float> progress = null, bool hideAtEnd = false) =>
            Play(new[] { (target, profile) }, assembling, duration, progress, hideAtEnd);

        // Targets in a batch retain their individual surface coordinates and feed one particle mesh.
        internal IEnumerator Play(IReadOnlyList<(Transform target, Profile profile)> targets, bool assembling,
            float duration, Action<float> progress = null, bool hideAtEnd = false)
        {
            ResetEffect();
            int run = _run;
            if (!Prepare(targets)) yield break;
            if(LaunchOptions.CurrentStage && targets.Count>0 && targets[0].profile!=Profile.Card)
                FindFirstObjectByType<AudioDirector>()?.Dust(assembling);
            try
            {
                float elapsed = 0f;
                while (run == _run)
                {
                    float t = Mathf.Clamp01(elapsed / duration);
                    Sample(t,assembling);
                    progress?.Invoke(t);
                    if (t >= 1f && Time.timeScale > 0f)
                    {
                        if (hideAtEnd)
                            foreach (var target in targets)
                                if (target.target != null) target.target.gameObject.SetActive(false);
                        break;
                    }
                    yield return null;
                    while (run == _run && Time.timeScale <= 0f) yield return null;
                    if (run == _run) elapsed += Time.deltaTime;
                }
            }
            finally
            {
                if (run == _run) ResetEffect();
            }
        }

        private bool Prepare(IReadOnlyList<(Transform target, Profile profile)> targets)
        {
            _scratch ??= new MaterialPropertyBlock();
            _surfaceShader ??= Resources.Load<Shader>("SigilAshSurface");
            var particleShader = _flakeMaterial == null ? Resources.Load<Shader>("SigilAshFlakes") : null;
            if (_surfaceShader == null || !_surfaceShader.isSupported
                || (_flakeMaterial == null && (particleShader == null || !particleShader.isSupported))) return false;
            _baked ??= Resources.Load<SigilAshSurfaces>("SigilAshSurfaces");
            var random = new System.Random(1732 + _variation++);
            for (int i = 0; i < targets.Count; i++)
            {
                var (target, profile) = targets[i];
                if (target != null && target.gameObject.activeInHierarchy)
                    AddSurface(target,profile,targets.Count > 1 ? .024f * (i % 4) : 0f,random);
            }
            if (_surfaces.Count == 0) return false;
            if (_drawable == null)
            {
                _drawable = new GameObject("Ash Flakes");
                _drawable.transform.SetParent(transform,false);
                _drawable.layer = gameObject.layer;
                _mesh = new Mesh { name = "Shared ash flakes" };
                _mesh.MarkDynamic();
                _drawable.AddComponent<MeshFilter>().sharedMesh = _mesh;
                _flakeMaterial = new Material(particleShader);
                var renderer = _drawable.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = _flakeMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            _drawable.SetActive(true);
            return true;
        }

        private void AddSurface(Transform target, Profile profile, float delay, System.Random random)
        {
            Bounds bounds = default;
            bool first = true;
            if(profile==Profile.Reaper) { AddReaper(target,random); return; }
            var renderers = target.GetComponentsInChildren<MeshRenderer>();
            foreach (var renderer in renderers)
            {
                if (!renderer.enabled || renderer.forceRenderingOff) continue;
                if (first) { bounds = renderer.bounds; first = false; }
                else bounds.Encapsulate(renderer.bounds);
            }
            if (first) return;
            var surface = new Surface(bounds, delay);
            if (profile == Profile.Inventory || profile == Profile.SharedProp)
            {
                surface.moving=target;
                surface.start=target.position;
            }
            _surfaces.Add(surface);
            foreach (var renderer in renderers)
            {
                if (!renderer.enabled || renderer.forceRenderingOff) continue;
                var originals = renderer.sharedMaterials;
                var variants = new Material[originals.Length];
                for (int i = 0; i < variants.Length; i++) variants[i] = Variant(originals[i]);
                surface.skins.Add(new Skin(renderer,originals));
                renderer.sharedMaterials = variants;
            }

            if (profile == Profile.Wax)
            {
                // Wax is a small vertical body. Use the visible skin's envelope, never the flame.
                for(int i=0;i<112;i++)
                {
                    float theta=Next(random)*Mathf.PI*2;
                    var point=new Vector3(Mathf.Cos(theta),2*Next(random)-1,Mathf.Sin(theta));
                    AddFlake(bounds.center+Vector3.Scale(bounds.extents,point),surface,.0048f,.126f,random);
                }
                return;
            }
            if (profile == Profile.Stock)
            {
                var edge = target.Find("Edge").GetComponent<MeshFilter>();
                var box = edge.sharedMesh.bounds;
                for (int i=0;i<320;i++)
                {
                    Vector3 point = box.center + Vector3.Scale(box.size,
                        new Vector3(Next(random)-.5f,Next(random)-.5f,Next(random)-.5f));
                    if (i<165) point.y=box.min.y;
                    else if ((i&1)==0) point.x=(i&2)==0 ? box.min.x : box.max.x;
                    else point.z=(i&2)==0 ? box.min.z : box.max.z;
                    AddFlake(edge.transform.TransformPoint(point),surface,.0054f,.151f,random);
                }
                return;
            }
            if (profile == Profile.Card || profile == Profile.ReturnPile)
            {
                // CardView's quad is a physical face. Use only the upper quad, without sampling textures.
                float y = (CardView.Thickness * .5f + .0002f) * (target.up.y > 0f ? 1f : -1f);
                int count = profile == Profile.ReturnPile ? 44 : 114;
                for (int i = 0; i < count; i++)
                {
                    Vector3 point = target.TransformPoint(new Vector3(
                        (Next(random) - .5f) * CardView.Width,y,(Next(random) - .5f) * CardView.Height));
                    AddFlake(point,surface,.0054f,.151f,random);
                }
                return;
            }

            if(profile==Profile.Seal)
            {
                foreach(var skin in surface.skins)
                {
                    var mesh=skin.renderer.GetComponent<MeshFilter>().sharedMesh;
                    var points=mesh.vertices;
                    for(int i=0;i<Mathf.Min(80,points.Length);i++)
                        AddFlake(skin.renderer.transform.TransformPoint(points[random.Next(points.Length)]),surface,.0046f,.105f,random);
                }
                return;
            }
            if (_baked == null) return;
            foreach (var skin in surface.skins)
            {
                var filter = skin.renderer.GetComponent<MeshFilter>();
                if (filter == null) continue;
                if(!_baked.TryGet(filter.sharedMesh,out var samples,out float area))
                {
                    if(profile==Profile.Monitor)
                    {
                        _ward ??= Resources.Load<SigilAshSurfaces>("WardAsh183");
                        if(!_ward || !_ward.TryGet(filter.sharedMesh,out samples,out area))continue;
                    }
                    else
                    {
                    if(profile!=Profile.SharedProp)continue;
                    _art ??= Resources.Load<SigilAshSurfaces>("Acting1753/Dust");
                    if(!_art || !_art.TryGet(filter.sharedMesh,out samples,out area))continue;
                    }
                }
                Vector3 scale = filter.transform.lossyScale;
                float volume = Mathf.Abs(scale.x * scale.y * scale.z);
                float worldArea = area * Mathf.Pow(volume,2f / 3f);
                bool shared = profile == Profile.SharedProp || profile==Profile.Monitor;
                int count = Mathf.Clamp(Mathf.RoundToInt(worldArea * (shared ? 7800f : 10800f)),14,shared ? 460 : 185);
                float size = shared ? .0062f : .0049f;
                float travel = shared ? .204f : .115f;
                int offset = random.Next(samples.Length);
                for (int i = 0; i < count; i++)
                    AddFlake(filter.transform.TransformPoint(samples[(offset + 127 * i) % samples.Length]),
                        surface,size,travel,random);
            }
        }

        // Use the actual posed silhouette, including skinned robes. Bake only at the
        // beginning of each passage. Live renderers keep animating under the ash cut.
        private void AddReaper(Transform root,System.Random random)
        {
            var ghost=root.GetComponent<ReaperMotion>();
            var cloud=new List<Vector3>(8192);
            var parts=new List<Renderer>();
            var baked=new Mesh();
            var vertices=new List<Vector3>();
            try
            {
                foreach(var part in root.GetComponentsInChildren<Renderer>())
                {
                    if(!part.enabled || part.forceRenderingOff || (ghost && ghost.Eyes==part))continue;
                    if(part is SkinnedMeshRenderer skin && skin.sharedMesh)
                    {
                        skin.BakeMesh(baked);
                        baked.GetVertices(vertices);
                        int stride=Mathf.Max(1,vertices.Count/5500);
                        for(int j=0;j<vertices.Count;j+=stride)
                            cloud.Add(part.transform.TransformPoint(vertices[j]));
                    }
                    else if(!(part is MeshRenderer)) continue;
                    parts.Add(part);
                }
            }
            finally { Destroy(baked); }
            if(parts.Count==0)return;
            var bounds=cloud.Count>0 ? new Bounds(cloud[0],Vector3.zero) : parts[0].bounds;
            foreach(var p in cloud)bounds.Encapsulate(p);
            foreach(var part in parts)if(part is MeshRenderer)bounds.Encapsulate(part.bounds);
            var surface=new Surface(bounds,0,true);
            _surfaces.Add(surface);
            foreach(var part in parts)
            {
                var original=part.sharedMaterials;
                var layers=Array.ConvertAll(original,Variant);
                foreach(var m in layers)if(m)m.SetFloat("_SpectralEdge",1);
                surface.skins.Add(new Skin(part,original));
                part.sharedMaterials=layers;
            }
            for(int j=0;j<2900;j++)
            {
                Vector3 point=cloud.Count>0?cloud[random.Next(cloud.Count)]:bounds.center+
                    Vector3.Scale(bounds.extents,new Vector3(2*Next(random)-1,2*Next(random)-1,2*Next(random)-1));
                AddFlake(point,surface,j%6==0?.016f:.009f,.49f,random);
            }
        }

        private void AddFlake(Vector3 point, Surface surface, float size, float travel, System.Random random)
        {
            float threshold = Field(point - surface.center,surface.axis);
            _flakes.Add((new Flake(point,threshold,size,travel,random),surface));
            _released.Add(Vector3.zero);
            _detached.Add(false);
        }

        internal static float Field(Vector3 position, Vector3 axis) =>
            .5f + .74f * Vector3.Dot(position,axis)
            + .065f * Mathf.Sin(Vector3.Dot(position,new Vector3(94,37,117)))
            + .031f * Mathf.Sin(Vector3.Dot(position,new Vector3(231,-124,-188)))
            + .013f * Mathf.Sin(Vector3.Dot(position,new Vector3(-517,233,361)));

        private Material Variant(Material original)
        {
            if (original == null) return null;
            if (_variants.TryGetValue(original,out var found)) return found;
            found = new Material(original)
            {
                shader = _surfaceShader,
                name = original.name + " (Ash)",
                renderQueue = original.renderQueue
            };
            foreach (string keyword in LitKeywords)
                if (original.IsKeywordEnabled(keyword)) found.EnableKeyword(keyword);
            _variants.Add(original,found);
            return found;
        }

        private void Sample(float time, bool assembling)
        {
            // Leave part of the envelope for airborne residue before or after the surface wave.
            const float assemblyLead = .40f;
            const float dissolveWave = .62f;
            foreach (var surface in _surfaces)
            {
                float local = Mathf.Clamp01((time - surface.delay) / (1f - surface.delay));
                float wave = assembling ? 1f - Mathf.InverseLerp(surface.spectral?.21f:assemblyLead,.93f,local)
                    : Mathf.Clamp01(local / (surface.spectral?.74f:dissolveWave));
                surface.displacement=surface.moving ? surface.moving.position-surface.start : Vector3.zero;
                foreach (var skin in surface.skins)
                {
                    if (skin.renderer == null) continue;
                    skin.renderer.GetPropertyBlock(_scratch);
                    _scratch.SetVector(OriginId,surface.center+surface.displacement);
                    _scratch.SetVector(AxisId,surface.axis);
                    _scratch.SetFloat(CutId,Hidden * wave);
                    skin.renderer.SetPropertyBlock(_scratch);
                }
            }

            _vertices.Clear();
            _indices.Clear();
            _colors.Clear();
            var camera = Camera.main;
            Vector3 right = camera != null ? camera.transform.right : Vector3.right;
            Vector3 up = camera != null ? camera.transform.up : Vector3.up;
            Matrix4x4 inverse = transform.worldToLocalMatrix;
            for(int i=0;i<_flakes.Count;i++)
            {
                var (flake, owner) = _flakes[i];
                var delay=owner.delay;
                float local = (time - delay) / (1f - delay);
                float threshold = flake.field / Hidden;
                float crossing = assembling ? Mathf.Lerp(owner.spectral?.21f:assemblyLead,.93f,1f - threshold) : threshold * (owner.spectral?.74f:dissolveWave);
                float age = (assembling ? crossing - local : local - crossing) / flake.lifetime;
                if (age < 0f || age >= 1f) continue;
                if (!assembling && !_detached[i])
                {
                    _detached[i]=true;
                    _released[i]=owner.displacement;
                }
                float fade = (1f - Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.46f,1f,age))) * Mathf.Clamp01(local * 25f);
                if (assembling) fade *= Mathf.SmoothStep(0f,1f,Mathf.Clamp01(age * 9f));
                if (fade <= .005f) continue;
                float flight = Mathf.Pow(age,.84f);
                float turbulence = Mathf.Sin(flake.angle + 7f * age) - flake.initialSine;
                Vector3 world = flake.point + _released[i] + flake.drift * flight
                    + new Vector3(0f,.014f,.029f) * (turbulence * flight);
                if(owner.spectral)
                {
                    float spin=flake.angle+age*3.8f;
                    world=flake.point+flight*new Vector3(Mathf.Cos(spin)*flake.drift.x,
                        flake.drift.y+.067f*turbulence,Mathf.Sin(spin)*flake.drift.x*.66f);
                    fade*=Mathf.Clamp01((assembling?time:1-time)*10);
                }
                Vector3 center = inverse.MultiplyPoint3x4(world);
                float angle = flake.angle + flake.spin * age;
                float size = flake.size * Mathf.Lerp(1f,.52f,age);
                float c=Mathf.Cos(angle),s=Mathf.Sin(angle);
                Vector3 r = size * inverse.MultiplyVector(right * c + up * s);
                Vector3 u = size * inverse.MultiplyVector(up * c - right * s);
                AddChip(center,r,u,owner.spectral ? (i%4==0?.36f:.004f+flake.shade*.26f) : flake.shade,fade,owner.spectral);
            }
            _mesh.Clear();
            if (_vertices.Count == 0) return;
            _mesh.SetVertices(_vertices);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_indices,0);
        }

        private void AddChip(Vector3 center, Vector3 r, Vector3 u, float shade, float fade,bool spectral)
        {
            int vertex = _vertices.Count;
            _vertices.Add(center);
            _vertices.Add(center - .70f * r - .49f * u);
            _vertices.Add(center + .19f * r - .57f * u);
            _vertices.Add(center + .71f * r + .05f * u);
            _vertices.Add(center - .16f * r + .49f * u);
            _colors.Add(spectral ? new Color(shade*.91f,shade*.96f,shade,fade) : new Color(shade,shade * .89f,shade * .74f,fade * .96f));
            for (int i = 0; i < 4; i++)
            {
                _colors.Add(new Color(shade,shade * .88f,shade * .71f,fade * (i % 2 == 0 ? .11f : .35f)));
                _indices.Add(vertex);
                _indices.Add(vertex + 1 + i);
                _indices.Add(vertex + 1 + (i + 1) % 4);
            }
        }

        private static float Next(System.Random random) => (float)random.NextDouble();

        internal void ResetEffect()
        {
            _run++;
            foreach (var surface in _surfaces)
                foreach (var skin in surface.skins)
                    skin.Restore();
            _surfaces.Clear();
            _flakes.Clear();
            _released.Clear();
            _detached.Clear();
            if (_drawable != null) _drawable.SetActive(false);
        }

        private void OnDisable() => ResetEffect();

        private void OnDestroy()
        {
            foreach (var material in _variants.Values) Destroy(material);
            if (_flakeMaterial != null) Destroy(_flakeMaterial);
            if (_mesh != null) Destroy(_mesh);
        }
    }
}