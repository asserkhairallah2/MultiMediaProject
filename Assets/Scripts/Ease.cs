using System;
using System.Collections;
using UnityEngine;

namespace OrchardCatcher
{
    /// <summary>
    /// Lightweight coroutine easing helper. Runs on unscaled time by default so UI
    /// transitions and pause animations continue working when Time.timeScale is 0.
    /// </summary>
    public static class Ease
    {
        public static float Linear(float t) => Mathf.Clamp01(t);

        public static float OutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        public static float OutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float tm1 = t - 1f;
            return 1f + c3 * tm1 * tm1 * tm1 + c1 * tm1 * tm1;
        }

        public static IEnumerator Tween(
            float duration,
            Action<float> apply,
            Func<float, float> easeFunc = null,
            bool unscaled = true,
            Action onComplete = null)
        {
            if (apply == null)
                yield break;

            Func<float, float> fn = easeFunc ?? OutCubic;
            if (duration <= 0.0001f)
            {
                apply(1f);
                onComplete?.Invoke();
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                float dt = unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                elapsed += dt;
                float normalized = Mathf.Clamp01(elapsed / duration);
                apply(fn(normalized));
                yield return null;
            }

            apply(1f);
            onComplete?.Invoke();
        }
    }
}
