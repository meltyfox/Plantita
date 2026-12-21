using UnityEngine;

namespace Plantita.Game.Greenhouse
{
    /// <summary>
    /// Keeps the greenhouse in view on screens narrower than the one the camera was framed for, such as a phone held
    /// upright: pulls the camera back along its view line, then nudges it so the beds sit in the band the portrait HUD leaves open.
    /// Screens at least as wide as the framing keep the authored placement. The camera can also glide to centre another
    /// point, such as one of the rooms beside the glasshouse, keeping the same angle and distance, and glide home again.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class GreenhouseCameraFit : MonoBehaviour
    {
        private const float PortraitPhoneAspect = 9f / 16f;

        [Tooltip("The point the camera looks at; it dollies towards and away from this.")]
        [SerializeField] private Transform focus;

        [Tooltip("Screen width / height the scene's camera placement was framed for.")]
        [SerializeField, Min(0.1f)] private float framedForAspect = 16f / 9f;

        [Tooltip("1 keeps the full framed width on narrow screens. Lower crops the grass at the sides so the beds are bigger.")]
        [SerializeField, Range(0.5f, 1f)] private float narrowScreenPullBack = 0.8f;

        [Tooltip("Where the focus sits on a portrait phone, as a fraction of screen height from the bottom: the gap the portrait HUD leaves between the status bar and the drawer buttons.")]
        [SerializeField, Range(0.2f, 0.8f)] private float portraitFocusHeight = 0.4f;

        [Tooltip("Seconds a pan to another point takes, roughly.")]
        [SerializeField, Min(0.01f)] private float panTime = 0.35f;

        private Camera viewCamera;
        private Vector3 framedOffset;
        private float appliedAspect = -1;
        private Vector3 focusPoint;
        private Vector3 targetFocus;
        private Vector3 panVelocity;

        /// <summary>Where the camera was framed to look: the middle of the glasshouse.</summary>
        public Vector3 HomeFocus => focus.position;

        /// <summary>The point the camera is centred on now, part way through a pan or at rest.</summary>
        public Vector3 FocusPoint => focusPoint;

        /// <summary>The point the camera is gliding to, or resting on.</summary>
        public Vector3 TargetFocus => targetFocus;

        public bool IsPanning => (focusPoint - targetFocus).sqrMagnitude > 1e-6f;

        /// <summary>Glides the camera to centre a point, keeping its angle and distance.</summary>
        public void PanTo(Vector3 point) => targetFocus = point;

        /// <summary>Jumps straight to a point with no glide, for tests and loading.</summary>
        public void SnapTo(Vector3 point)
        {
            targetFocus = focusPoint = point;
            panVelocity = Vector3.zero;
            Apply(viewCamera.aspect);
        }

        private void Awake()
        {
            viewCamera = GetComponent<Camera>();
            framedOffset = transform.position - focus.position;
            focusPoint = targetFocus = focus.position;
        }

        private void LateUpdate()
        {
            var panning = IsPanning;
            if (panning)
            {
                focusPoint = Vector3.SmoothDamp(focusPoint, targetFocus, ref panVelocity, panTime, Mathf.Infinity, Time.unscaledDeltaTime);
                if ((focusPoint - targetFocus).sqrMagnitude < 1e-4f)
                {
                    focusPoint = targetFocus;
                    panVelocity = Vector3.zero;
                }
            }
            if (panning || !Mathf.Approximately(viewCamera.aspect, appliedAspect))
                Apply(viewCamera.aspect);
        }

        /// <summary>How far to pull back at an aspect, as a multiple of the framed distance, before any cropping.</summary>
        public static float DistanceScaleFor(float aspect, float framedForAspect) =>
            // Visible width at the focus is distance x tan(vertical FOV / 2) x aspect, so the FOV cancels out and
            // keeping the framed width needs distance to grow by the aspect ratio between the two screens.
            aspect >= framedForAspect ? 1 : framedForAspect / aspect;

        private void Apply(float aspect)
        {
            appliedAspect = aspect;
            var fullScale = DistanceScaleFor(aspect, framedForAspect);
            var scale = 1 + (fullScale - 1) * narrowScreenPullBack;
            transform.position = focusPoint + framedOffset * scale;

            // Blend from centred at the framed aspect to portraitFocusHeight at a portrait phone's aspect.
            var narrowness = Mathf.InverseLerp(framedForAspect, PortraitPhoneAspect, aspect);
            var focusHeight = Mathf.Lerp(0.5f, portraitFocusHeight, narrowness);

            // Raising the camera along its own up axis by a fraction of the visible height moves the focus down the screen by that fraction.
            var distance = Vector3.Dot(focusPoint - transform.position, transform.forward);
            var visibleHeight = 2 * distance * Mathf.Tan(viewCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            transform.position += transform.up * ((0.5f - focusHeight) * visibleHeight);
        }
    }
}
