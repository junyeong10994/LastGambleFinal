using LastGamble.Game;
using UnityEngine;

namespace LastGamble.Presentation
{
    internal sealed class SigilMeshyPropPose
    {
        private readonly RevolverView _view;
        private readonly Transform _model;
        private readonly Quaternion _onTable;
        private readonly Quaternion _inHand;
        private readonly Vector3 _tableOffset;

        internal Transform Grip { get; }
        internal Transform Flash { get; }
        internal Transform Model => _model;

        internal static SigilMeshyPropPose TryAttach(RevolverView view,Transform legacy)
        {
            var prefab = LaunchOptions.CurrentStage ? Resources.Load<GameObject>("Acting1753/SilverArt") : null;
            if(!prefab) prefab=Resources.Load<GameObject>("SigilProps1731/MeshyDecorativeBound");
            if (prefab == null) return null;
            var model = Object.Instantiate(prefab,legacy,false).transform;
            var grip = Find(model,"MeshyGrip");
            var flash = Find(model,"MeshyFlash");
            var front = Find(model,"MeshyFront");
            var back = Find(model,"MeshyBack");
            var up = Find(model,"MeshyUp");
            if (grip == null || flash == null || front == null || back == null || up == null)
            {
                model.gameObject.SetActive(false);
                Object.Destroy(model.gameObject);
                return null;
            }
            Quaternion meshBasis = Quaternion.LookRotation(model.InverseTransformPoint(front.position)
                - model.InverseTransformPoint(back.position),model.InverseTransformPoint(up.position)
                - model.InverseTransformPoint(back.position));
            return new SigilMeshyPropPose(view, legacy, model, grip, flash, meshBasis);
        }

        private SigilMeshyPropPose(RevolverView view,Transform legacy,Transform model,
            Transform grip,Transform flash,Quaternion meshBasis)
        {
            _view = view;
            _model = model;
            Grip = grip;
            Flash = flash;
            Grip.rotation = _model.rotation * meshBasis;
            Quaternion restParent = view.RestRotation * legacy.localRotation;
            Quaternion tableProfile = Quaternion.LookRotation(new Vector3(-1f,0f,-.13f),Vector3.forward);
            _onTable = Quaternion.Inverse(restParent) * tableProfile * Quaternion.Inverse(meshBasis);
            _inHand = Quaternion.Inverse(legacy.localRotation) * Quaternion.Inverse(meshBasis);
            float bottom = BottomAtRest(view,legacy,_onTable,model);
            float felt = view.RestPosition.y - .0245f;
            Vector3 shift = Quaternion.Inverse(restParent) * (Vector3.up * (felt-bottom));
            Vector3 scale = legacy.localScale;
            _tableOffset = new Vector3(shift.x / scale.x,shift.y / scale.y,shift.z / scale.z);
            Apply(0f);
        }

        private static float BottomAtRest(RevolverView view,Transform legacy,Quaternion rest,Transform model)
        {
            var stage = Matrix4x4.TRS(view.RestPosition,view.RestRotation,Vector3.one)
                * Matrix4x4.TRS(legacy.localPosition,legacy.localRotation,legacy.localScale)
                * Matrix4x4.Rotate(rest);
            float bottom = float.PositiveInfinity;
            foreach (var skin in model.GetComponentsInChildren<MeshRenderer>())
            {
                Matrix4x4 transform = stage * model.worldToLocalMatrix * skin.localToWorldMatrix;
                Bounds bounds = skin.localBounds;
                Vector3 extent = bounds.extents;
                // Minimum Y of the rotated renderer bounds, in restored world space.
                float low = transform.MultiplyPoint3x4(bounds.center).y - Mathf.Abs(transform.m10)*extent.x
                    - Mathf.Abs(transform.m11)*extent.y - Mathf.Abs(transform.m12)*extent.z;
                bottom = Mathf.Min(bottom,low);
            }
            return float.IsInfinity(bottom) ? view.RestPosition.y : bottom;
        }

        internal void Apply(float held)
        {
            _model.SetLocalPositionAndRotation(Vector3.Lerp(_tableOffset,Vector3.zero,held),
                Quaternion.Slerp(_onTable,_inHand,held));
            _view.AlignSigilFlash(Flash);
        }

        private static Transform Find(Transform root,string name) =>
            System.Array.Find(root.GetComponentsInChildren<Transform>(true),node => node.name == name);
    }
}
