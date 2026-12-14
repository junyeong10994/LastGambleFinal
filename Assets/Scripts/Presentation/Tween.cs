using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LastGamble.Presentation
{
    public static class Tween
    {
        public static IEnumerator Move(Transform target, Vector3 toPosition, Quaternion toRotation, float duration, float arc = 0f)
        {
            Vector3 fromPosition = target.position;
            Quaternion fromRotation = target.rotation;
            float elapsed = 0f;
            while (elapsed < duration && target != null)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.Clamp01(elapsed / duration);
                float e = k * k * (3f - 2f * k);
                target.position = Vector3.Lerp(fromPosition, toPosition, e) + Vector3.up * (arc * 4f * e * (1f - e));
                target.rotation = Quaternion.Slerp(fromRotation, toRotation, e);
                yield return null;
            }

            if (target != null)
            {
                target.position = toPosition;
                target.rotation = toRotation;
            }
        }

        public static IEnumerator All(MonoBehaviour host, IEnumerable<IEnumerator> routines)
        {
            int running = 0;
            foreach (IEnumerator routine in routines)
            {
                running++;
                host.StartCoroutine(Track(routine, () => running--));
            }

            while (running > 0)
            {
                yield return null;
            }
        }

        public static IEnumerator All(MonoBehaviour host, params IEnumerator[] routines)
        {
            return All(host, (IEnumerable<IEnumerator>)routines);
        }

        private static IEnumerator Track(IEnumerator routine, Action done)
        {
            try
            {
                yield return routine;
            }
            finally
            {
                done();
            }
        }
    }
}
