using UnityEngine;
using UnityEngine.Rendering;

namespace LastGamble.Presentation
{
    internal sealed class SigilShadowVeil : MonoBehaviour
    {
        private const int Wisps = 7;
        private readonly Vector3[] _vertices = new Vector3[Wisps * 4];
        private readonly Color32[] _colors = new Color32[Wisps * 4];
        private Mesh _mesh;
        private MeshRenderer _renderer;
        private Material _material;
        private bool _polished;

        internal bool Visible => _renderer != null && _renderer.enabled;

        internal static SigilShadowVeil Create(Transform parent, bool polished = false)
        {
            var effect = new GameObject("SigilShadowVeil");
            effect.transform.SetParent(parent, false);
            var veil = effect.AddComponent<SigilShadowVeil>();
            veil._polished = polished;
            var shader = polished ? Resources.Load<Shader>("SigilShadowVeil173") : null;
            if (shader == null || !shader.isSupported) shader = Resources.Load<Shader>("SigilShadowVeil");
            if (shader != null && shader.isSupported)
                veil.Build(shader);
            return veil;
        }

        private void Build(Shader shader)
        {
            _mesh = new Mesh { name = "Card-sized shadow wisps" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            var uv = new Vector2[_vertices.Length];
            var indices = new int[Wisps * 6];
            for (int i = 0; i < Wisps; i++)
            {
                int v = i * 4, index = i * 6;
                uv[v] = new Vector2(0,0);
                uv[v+1] = new Vector2(1,0);
                uv[v+2] = new Vector2(1,1);
                uv[v+3] = new Vector2(0,1);
                indices[index] = v;
                indices[index+1] = v+1;
                indices[index+2] = v+2;
                indices[index+3] = v;
                indices[index+4] = v+2;
                indices[index+5] = v+3;
            }
            _mesh.uv = uv;
            _mesh.triangles = indices;
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = gameObject.AddComponent<MeshRenderer>();
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _material = new Material(shader) { name = "Sigil Shadow Veil (runtime)" };
            _renderer.sharedMaterial = _material;
            Hide();
        }

        internal void Sample(Vector3 origin, float progress, bool dispersing, float span = 1f)
        {
            if (_renderer == null) return;
            Camera camera = Camera.main;
            if (camera == null) return;
            if (_polished) transform.SetPositionAndRotation(origin,Quaternion.identity);
            else transform.position = origin;
            var right = camera.transform.right;
            var up = camera.transform.up;
            float shape = Mathf.Sin(progress * Mathf.PI);
            float radius = dispersing ? Mathf.Lerp(.025f,.13f,progress)
                : progress < .66f ? Mathf.Lerp(.116f,.030f,progress/.66f) : Mathf.Lerp(.030f,.099f,(progress-.66f)/.34f);
            for (int i = 0; i < Wisps; i++)
            {
                float spin = i * 2.39996f + progress * (dispersing ? 1.1f : 2.15f);
                float width = .047f + .008f * (i%4);
                var center = new Vector3(Mathf.Cos(spin)*radius,.017f + .036f*shape + (i%3)*.013f,
                    Mathf.Sin(spin)*radius*.67f);
                if (_polished)
                {
                    center.x *= span;
                    center.y *= .78f;
                    center.z *= .78f;
                }
                var horizontal = right * width * span;
                var vertical = up * width * (_polished ? .56f : .68f);
                int vertex = i * 4;
                _vertices[vertex] = center-horizontal-vertical;
                _vertices[vertex+1] = center+horizontal-vertical;
                _vertices[vertex+2] = center+horizontal+vertical;
                _vertices[vertex+3] = center-horizontal+vertical;
                var color = _polished
                    ? new Color32((byte)(17+i*3),(byte)(16+i*3),(byte)(17+i*3),(byte)(shape*(201-i*9)))
                    : new Color32((byte)(26+i*3),(byte)(25+i*3),(byte)(24+i*3),(byte)(shape*(177-i*7)));
                for (int k = 0; k < 4; k++) _colors[vertex+k] = color;
            }
            _mesh.vertices = _vertices;
            _mesh.colors32 = _colors;
            _mesh.bounds = new Bounds(Vector3.up * .05f,Vector3.one * (.55f*span));
            _renderer.enabled = true;
        }

        internal void Hide()
        {
            if (_renderer != null) _renderer.enabled = false;
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_material != null) Destroy(_material);
        }
    }
}

