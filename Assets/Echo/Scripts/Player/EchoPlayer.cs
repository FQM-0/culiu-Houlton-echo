using UnityEngine;

namespace Echo
{
    public sealed class EchoPlayer : MonoBehaviour
    {
        public Camera View { get; private set; }
        public CharacterController Body { get; private set; }
        public bool FlashlightOn { get; private set; }
        private EchoPostFx postFx;
        private float pitch;
        private float velocity;
        private float stride;

        public void Initialize()
        {
            Body = gameObject.AddComponent<CharacterController>();
            Body.height = 1.8f;
            Body.radius = .29f;
            Body.center = Vector3.up * .9f;
            Body.stepOffset = .24f;
            Body.skinWidth = .035f;
            var eye = new GameObject("Eye", typeof(Camera), typeof(AudioListener));
            eye.transform.SetParent(transform, false);
            eye.transform.localPosition = Vector3.up * 1.62f;
            View = eye.GetComponent<Camera>();
            View.nearClipPlane = .045f;
            View.farClipPlane = 42;
            View.clearFlags = CameraClearFlags.SolidColor;
            View.backgroundColor = new Color(.022f, .032f, .033f);
            View.tag = "MainCamera";
            postFx = gameObject.AddComponent<EchoPostFx>();
            postFx.Initialize(View);
            FlashlightOn = false;
            Shader.SetGlobalFloat("_EchoTorch", 0);
        }

        public void SetPostProcessing(bool active)
        {
            effectsThrottled = false;
            sampleTime = 0;
            samples = missed = stableWindows = 0;
            postFx?.SetBudgetMode(false);
            postFx?.SetEnabled(active);
        }

        // Sample sustained missed deadlines, ignoring load spikes. Require a much
        // longer recovery window before bringing back the expensive full-screen pass.
        private float refresh;
        private float sampleTime;
        private int samples, missed, stableWindows;
        private bool effectsThrottled;

        internal void AdaptEffects(float dt, EchoSettings settings)
        {
            if (settings.lowQuality || dt <= 0 || dt > .2f) return;
            sampleTime += dt;
            samples++;
            if (samples == 1) refresh = (float)Screen.currentResolution.refreshRateRatio.value;
            float budget = 1f / Mathf.Min(settings.fpsCap, refresh > 0 ? refresh : settings.fpsCap);
            if (dt > budget * 1.24f) missed++;
            if (sampleTime < 2) return;
            if (!effectsThrottled && missed > samples * .38f)
            {
                postFx.SetBudgetMode(true);
                effectsThrottled = true;
                stableWindows = 0;
            }
            else if (effectsThrottled)
            {
                stableWindows = missed < samples * .04f ? stableWindows + 1 : 0;
                if (stableWindows >= 6)
                {
                    postFx.SetBudgetMode(false);
                    effectsThrottled = false;
                }
            }
            samples = missed = 0;
            sampleTime = 0;
        }

        public void Warp(Vector3 position, float yaw)
        {
            Body.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            Body.enabled = true;
            pitch = 0;
            velocity = 0;
            View.transform.localRotation = Quaternion.identity;
        }

        internal void FaceTarget(Vector3 spot, Vector3 target)
        {
            var delta = target - (spot + Vector3.up * 1.62f);
            Warp(spot, Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg);
            pitch = -Mathf.Asin(delta.normalized.y) * Mathf.Rad2Deg;
            View.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
        }

        internal void TranslateAcrossSeam(Vector3 offset)
        {
            Body.enabled = false;
            transform.position += offset;
            Body.enabled = true;
        }

        public void Tick(Vector2 move, Vector2 look, EchoSettings settings, float delta)
        {
            // Bound a stall to one short step. Mouse input is already a frame delta.
            delta = Mathf.Min(delta, .0667f);
            transform.Rotate(0, look.x * settings.sensitivity, 0);
            pitch = Mathf.Clamp(pitch - look.y * settings.sensitivity, -83, 83);
            View.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            velocity = Body.isGrounded && velocity <= 0 ? -2f : Mathf.Max(-20, velocity - 20 * delta);
            Vector3 motion = transform.TransformDirection(new Vector3(move.x, 0, move.y)) * 2.65f;
            Body.Move((motion + Vector3.up * velocity) * delta);
            stride += move.sqrMagnitude > .01f ? delta * 11 : 0;
            float bob = settings.bob && !settings.reduced && Body.isGrounded && move.sqrMagnitude > .01f
                ? Mathf.Sin(stride) * .024f : 0;
            Vector3 eye = View.transform.localPosition;
            eye.y = Mathf.Lerp(eye.y, 1.62f + bob, 1 - Mathf.Exp(-15 * delta));
            View.transform.localPosition = eye;
        }

        public void ToggleFlashlight()
        {
            FlashlightOn = !FlashlightOn;
            Shader.SetGlobalFloat("_EchoTorch", FlashlightOn ? 1 : 0);
        }

        private void OnDisable()
        {
            FlashlightOn = false;
            Shader.SetGlobalFloat("_EchoTorch", 0);
        }

        public Interactable FindFocus(float range)
        {
            if (!Physics.Raycast(View.transform.position, View.transform.forward, out var hit, range,
                    ~(1 << 2), QueryTriggerInteraction.Ignore)) return null;
            return hit.collider.GetComponentInParent<Interactable>();
        }
    }
}
