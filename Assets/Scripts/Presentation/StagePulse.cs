using UnityEngine;

namespace LastGamble.Presentation
{
    // Reuse the stage flash renderer and the existing single point light.
    [DefaultExecutionOrder(220)]
    internal sealed class StagePulse : MonoBehaviour
    {
        private Transform _anchor,_socket,_flash;
        private MeshFilter _filter;
        private MeshRenderer _renderer;
        private Mesh _stock;
        private Material _ink,_stockMaterial;
        private Light _lamp;
        private Camera _camera;
        private Vector3 _position,_scale,_lampPosition;
        private Quaternion _rotation;
        private Color _tint;
        private float _range,_start,_strength;
        internal bool Active {get;private set;}

        internal void Begin(Transform sprite,Light lamp,Transform socket)
        {
            End();
            _camera=Camera.main;
            if(!_camera || !socket)return;
            var shader=Resources.Load<Shader>("StagePulse");
            if(!shader || !shader.isSupported)return;
            if(!_ink)_ink=new Material(shader);
            _anchor=lamp.transform;_socket=socket;_flash=sprite;_lamp=lamp;
            _lampPosition=_anchor.localPosition;
            _position=sprite.localPosition;_rotation=sprite.localRotation;_scale=sprite.localScale;
            _filter=sprite.GetComponent<MeshFilter>();_renderer=sprite.GetComponent<MeshRenderer>();
            _stock=_filter.sharedMesh;_stockMaterial=_renderer.sharedMaterial;
            _tint=lamp.color;_range=lamp.range;
            _filter.sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            _renderer.sharedMaterial=_ink;
            lamp.color=new Color(1f,.68f,.34f);lamp.range=2.12f;
            var actor=GetComponent<SigilPropInteraction>();
            _strength=actor && actor.PlayerHolding ? 4.7f : 3.8f;
            _start=Time.time;Active=true;
            LateUpdate();
        }
        void LateUpdate()
        {
            if(!Active)return;
            float age=Time.time-_start;
            if(age>=.14f || !_socket || !_camera){End();return;}
            _anchor.position=_socket.position;
            _flash.rotation=_camera.transform.rotation;
            _flash.position=_socket.position+(_camera.transform.position-_socket.position).normalized*.012f;
            float life=Mathf.Clamp01(age/.092f);
            _flash.gameObject.SetActive(life<1);
            _ink.SetFloat("_Life",life);
            _flash.localScale=Vector3.one*(.237f*(1-.47f*life));
            _lamp.intensity=_strength*(1-Mathf.SmoothStep(0,1,age/.14f));
        }
        internal void End()
        {
            if(!Active)return;
            Active=false;
            if(_lamp){_lamp.intensity=0;_lamp.range=_range;_lamp.color=_tint;_anchor.localPosition=_lampPosition;}
            if(!_flash)return;
            _flash.gameObject.SetActive(false);
            _filter.sharedMesh=_stock;_renderer.sharedMaterial=_stockMaterial;
            _flash.SetLocalPositionAndRotation(_position,_rotation);_flash.localScale=_scale;
        }
        void OnDisable()=>End();
        void OnDestroy(){if(_ink)Destroy(_ink);}
    }
}