using LastEmber.World;
using UnityEngine;

namespace LastEmber.Cameras
{
    /// <summary>
    /// Smoothly follows a target and keeps the view inside the map bounds.
    /// Put it on an orthographic camera.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform _target;
        [SerializeField] private Vector2 _offset = new Vector2(0f, 1f);

        [Header("Smoothing")]
        [SerializeField, Min(0f)] private float _smoothTime = 0.12f;

        [Header("Bounds (optional)")]
        [SerializeField] private MapBoundary _mapBoundary;

        private Camera _camera;
        private Vector3 _velocity;

        private void Awake()
        {
            _camera = GetComponent<Camera>();

            if (_target == null)
            {
                Debug.LogError("CameraFollow: assign the Target in the Inspector.", this);
                enabled = false;
            }
        }

        private void Start()
        {
            // Start already centered on the target, without sliding in from the scene position.
            transform.position = GetDesiredPosition();
        }

        private void LateUpdate()
        {
            transform.position = Vector3.SmoothDamp(
                transform.position,
                GetDesiredPosition(),
                ref _velocity,
                _smoothTime);
        }

        private Vector3 GetDesiredPosition()
        {
            Vector3 desired = _target.position + (Vector3)_offset;
            desired.z = transform.position.z;

            return _mapBoundary != null ? ClampToBounds(desired, _mapBoundary.WorldBounds) : desired;
        }

        private Vector3 ClampToBounds(Vector3 position, Bounds bounds)
        {
            float halfHeight = _camera.orthographicSize;
            float halfWidth = halfHeight * _camera.aspect;

            position.x = ClampAxis(position.x, bounds.min.x + halfWidth, bounds.max.x - halfWidth, bounds.center.x);
            position.y = ClampAxis(position.y, bounds.min.y + halfHeight, bounds.max.y - halfHeight, bounds.center.y);
            return position;
        }

        // If the map is smaller than the view on this axis, keep the camera centered on the map.
        private static float ClampAxis(float value, float min, float max, float center)
        {
            return min > max ? center : Mathf.Clamp(value, min, max);
        }
    }
}
