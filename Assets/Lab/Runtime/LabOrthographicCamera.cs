using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AirportDominion.Lab
{
    /// <summary>
    /// Fixed-angle oblique orthographic camera for the Airport Dominion Unity Lab.
    /// Uses the Unity Input System (WASD / Arrows pan, middle-mouse ground drag, scroll and +/- zoom,
    /// and 1/2/3 fixed evaluation viewpoints), clamped to the playable 4 x 4 km map.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class LabOrthographicCamera : MonoBehaviour
    {
        [Header("Orientation")]
        [SerializeField] private float pitchDegrees = 36f;
        [SerializeField] private float yawDegrees = 42f;
        [SerializeField] private float minRigDistance = 260f;
        [SerializeField] private float maxRigDistance = 1280f;

        [Header("Movement & Zoom")]
        [SerializeField] private float panSpeedFactor = 1.45f;
        [SerializeField] private float fastPanMultiplier = 2.1f;
        [SerializeField] private float zoomStepFactor = 0.14f;
        [SerializeField] private float keyZoomSpeed = 0.9f;
        [SerializeField] private float minOrthographicSize = 22f;
        [SerializeField] private float maxOrthographicSize = 680f;
        [SerializeField] private float smoothTime = 0.08f;
        [SerializeField] private float focusBoundaryMargin = 150f;

        [Header("Fixed Evaluation Viewpoints (Keys 1, 2, 3)")]
        [SerializeField] private LabCameraBookmark[] bookmarks = Array.Empty<LabCameraBookmark>();
        [SerializeField] private int activeBookmarkIndex;

        private Camera _camera;
        private Vector3 _currentFocus;
        private Vector3 _targetFocus;
        private float _currentOrthoSize;
        private float _targetOrthoSize;

        private bool _isDragging;
        private Vector3 _dragAnchorWorld;

        public Func<bool> ExternalPointerOverUI { get; set; }
        public int ActiveBookmarkIndex => activeBookmarkIndex;
        public Vector3 FocusPoint => _currentFocus;
        public float OrthographicSize => _currentOrthoSize;
        public LabCameraBookmark[] Bookmarks => bookmarks;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            EnsureBookmarks();
            ConfigureCameraProjection();
            ApplyBookmark(Mathf.Clamp(activeBookmarkIndex, 0, bookmarks.Length - 1), instant: true);
        }

        private void OnValidate()
        {
            pitchDegrees = Mathf.Clamp(pitchDegrees, 15f, 80f);
            minOrthographicSize = Mathf.Max(5f, minOrthographicSize);
            maxOrthographicSize = Mathf.Max(minOrthographicSize + 10f, maxOrthographicSize);
            if (_camera == null)
            {
                _camera = GetComponent<Camera>();
            }
        }

        public void ConfigureDefaults(LabCameraBookmark[] initialBookmarks, int initialIndex = 0)
        {
            bookmarks = initialBookmarks != null && initialBookmarks.Length > 0
                ? initialBookmarks
                : LabCameraBookmark.CreateDefaultBookmarks();
            activeBookmarkIndex = Mathf.Clamp(initialIndex, 0, bookmarks.Length - 1);

            if (_camera == null)
            {
                _camera = GetComponent<Camera>();
            }

            ConfigureCameraProjection();
            ApplyBookmark(activeBookmarkIndex, instant: true);
        }

        public void ApplyBookmark(int index, bool instant)
        {
            EnsureBookmarks();
            if (index < 0 || index >= bookmarks.Length)
            {
                return;
            }

            activeBookmarkIndex = index;
            LabCameraBookmark bm = bookmarks[index];
            _targetFocus = ClampFocus(bm.focusPoint);
            _targetOrthoSize = Mathf.Clamp(bm.orthographicSize, minOrthographicSize, maxOrthographicSize);

            if (instant)
            {
                _currentFocus = _targetFocus;
                _currentOrthoSize = _targetOrthoSize;
                SyncTransformAndProjection();
            }
        }

        public void SetExternalView(Vector3 focus, float orthoSize, bool instant = true)
        {
            _targetFocus = ClampFocus(focus);
            _targetOrthoSize = Mathf.Clamp(orthoSize, minOrthographicSize, maxOrthographicSize);

            if (instant)
            {
                _currentFocus = _targetFocus;
                _currentOrthoSize = _targetOrthoSize;
                SyncTransformAndProjection();
            }
        }

        private void Update()
        {
            HandleBookmarkHotkeys();
            HandleKeyboardPan();
            HandleZoom();
            HandleMouseDrag();

            float dt = Time.unscaledDeltaTime;
            float t = smoothTime <= 0.0001f ? 1f : 1f - Mathf.Exp(-dt / smoothTime);
            _currentFocus = Vector3.Lerp(_currentFocus, _targetFocus, t);
            _currentOrthoSize = Mathf.Lerp(_currentOrthoSize, _targetOrthoSize, t);

            SyncTransformAndProjection();
        }

        private void HandleBookmarkHotkeys()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return;
            }

            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame)
            {
                ApplyBookmark(0, instant: false);
            }
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame)
            {
                ApplyBookmark(1, instant: false);
            }
            else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame)
            {
                ApplyBookmark(2, instant: false);
            }
        }

        private void HandleKeyboardPan()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return;
            }

            float horizontal = 0f;
            float vertical = 0f;

            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) horizontal -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) horizontal += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) vertical -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) vertical += 1f;

            if (Mathf.Approximately(horizontal, 0f) && Mathf.Approximately(vertical, 0f))
            {
                return;
            }

            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
            Vector3 moveDir = (right * horizontal + forward * vertical).normalized;

            float speed = _targetOrthoSize * panSpeedFactor;
            if (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed)
            {
                speed *= fastPanMultiplier;
            }

            _targetFocus = ClampFocus(_targetFocus + moveDir * (speed * Time.unscaledDeltaTime));
        }

        private void HandleZoom()
        {
            bool pointerBlocked = IsPointerOverUI();
            float zoomDelta = 0f;

            Mouse mouse = Mouse.current;
            if (mouse != null && !pointerBlocked)
            {
                float scrollY = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.01f)
                {
                    float notches = Mathf.Sign(scrollY) * Mathf.Min(Mathf.Abs(scrollY) / 120f, 3f);
                    zoomDelta -= notches * zoomStepFactor;
                }
            }

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.equalsKey.isPressed || kb.numpadPlusKey.isPressed)
                {
                    zoomDelta -= keyZoomSpeed * Time.unscaledDeltaTime;
                }
                if (kb.minusKey.isPressed || kb.numpadMinusKey.isPressed)
                {
                    zoomDelta += keyZoomSpeed * Time.unscaledDeltaTime;
                }
            }

            if (Mathf.Abs(zoomDelta) > 0.0001f)
            {
                _targetOrthoSize = Mathf.Clamp(
                    _targetOrthoSize * Mathf.Exp(zoomDelta),
                    minOrthographicSize,
                    maxOrthographicSize
                );
            }
        }

        private void HandleMouseDrag()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            if (mouse.middleButton.wasPressedThisFrame)
            {
                if (!IsPointerOverUI() && TryRayGroundPlane(mouse.position.ReadValue(), out Vector3 hit))
                {
                    _isDragging = true;
                    _dragAnchorWorld = hit;
                }
            }

            if (_isDragging && mouse.middleButton.isPressed)
            {
                if (TryRayGroundPlane(mouse.position.ReadValue(), out Vector3 currentHit))
                {
                    Vector3 delta = _dragAnchorWorld - currentHit;
                    delta.y = 0f;
                    _targetFocus = ClampFocus(_targetFocus + delta);
                    _currentFocus = _targetFocus;
                    SyncTransformAndProjection();
                }
            }

            if (mouse.middleButton.wasReleasedThisFrame || !mouse.middleButton.isPressed)
            {
                _isDragging = false;
            }
        }

        private bool TryRayGroundPlane(Vector2 screenPos, out Vector3 worldPoint)
        {
            Ray ray = _camera.ScreenPointToRay(screenPos);
            var groundPlane = new Plane(Vector3.up, new Vector3(0f, LabGridConfig.AirportElevation, 0f));
            if (groundPlane.Raycast(ray, out float enter))
            {
                worldPoint = ray.GetPoint(enter);
                return true;
            }

            worldPoint = Vector3.zero;
            return false;
        }

        private bool IsPointerOverUI()
        {
            if (ExternalPointerOverUI != null && ExternalPointerOverUI())
            {
                return true;
            }

            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        private Vector3 ClampFocus(Vector3 focus)
        {
            float limit = Mathf.Max(100f, LabGridConfig.HalfMapSizeMeters - focusBoundaryMargin);
            focus.x = Mathf.Clamp(focus.x, -limit, limit);
            focus.z = Mathf.Clamp(focus.z, -limit, limit);
            focus.y = LabGridConfig.AirportElevation;
            return focus;
        }

        private void ConfigureCameraProjection()
        {
            if (_camera == null)
            {
                return;
            }

            _camera.orthographic = true;
            _camera.nearClipPlane = -1600f;
            _camera.farClipPlane = 5500f;
            _camera.allowHDR = true;
        }

        private void SyncTransformAndProjection()
        {
            Quaternion rot = Quaternion.Euler(pitchDegrees, yawDegrees, 0f);
            // Scale camera pull-back with zoom so URP's camera-relative shadow cascades
            // land tightly on the airport, trees, and terrain instead of wasting range in empty air.
            float dynamicRigDistance = Mathf.Clamp(_currentOrthoSize * 1.85f + 240f, minRigDistance, maxRigDistance);

            transform.rotation = rot;
            transform.position = _currentFocus - (rot * Vector3.forward) * dynamicRigDistance;

            if (_camera != null)
            {
                _camera.orthographic = true;
                _camera.orthographicSize = _currentOrthoSize;
            }
        }

        private void EnsureBookmarks()
        {
            if (bookmarks == null || bookmarks.Length == 0)
            {
                bookmarks = LabCameraBookmark.CreateDefaultBookmarks();
            }
        }
    }
}
