using UnityEngine;

namespace MugshotMayhem
{
    public class CameraFollow : MonoBehaviour
    {
        public static CameraFollow Instance { get; private set; }

        public Transform target;
        public Vector3 offset = new Vector3(0, 2.5f, -8.5f);
        public float smoothSpeed = 8f;

        [Header("Zoom Settings")]
        public float defaultFOV = 50.0f;
        public float impactFOV = 42.0f;
        public float zoomSpeed = 10f;

        [Header("Parallax Layers")]
        public Transform farBackground;
        public Transform midBackground;

        private Camera cam;
        private float currentFOV;
        private float targetFOV;
        private float shakeIntensity = 0f;
        private float shakeDuration = 0f;
        private Vector3 lastCamPos;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                cam = GetComponent<Camera>();
                if (cam == null) cam = Camera.main;
                currentFOV = defaultFOV;
                targetFOV = defaultFOV;
                if (cam != null) cam.fieldOfView = defaultFOV;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            lastCamPos = transform.position;
            if (target == null && PlayerController.Instance != null)
            {
                target = PlayerController.Instance.transform;
            }
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                if (PlayerController.Instance != null) target = PlayerController.Instance.transform;
                return;
            }

            // Follow target in X, keep bounded Z and Y
            Vector3 desiredPos = new Vector3(target.position.x, 0, 0) + offset;
            desiredPos.x = Mathf.Clamp(desiredPos.x, -14.0f, 14.0f);

            Vector3 smoothed = Vector3.Lerp(transform.position, desiredPos, smoothSpeed * Time.deltaTime);

            // Screen shake
            if (shakeDuration > 0f)
            {
                shakeDuration -= Time.deltaTime;
                Vector3 shakeOffset = Random.insideUnitSphere * shakeIntensity;
                shakeOffset.z = 0;
                smoothed += shakeOffset;
            }

            Vector3 delta = smoothed - lastCamPos;
            transform.position = smoothed;
            lastCamPos = smoothed;

            // Parallax
            if (farBackground != null) farBackground.position += new Vector3(delta.x * 0.85f, 0, 0);
            if (midBackground != null) midBackground.position += new Vector3(delta.x * 0.45f, 0, 0);

            // Dynamic Zoom
            targetFOV = Mathf.MoveTowards(targetFOV, defaultFOV, zoomSpeed * Time.deltaTime);
            if (cam != null)
            {
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFOV, zoomSpeed * Time.deltaTime);
            }
        }

        public void TriggerShake(float intensity, float duration)
        {
            shakeIntensity = intensity;
            shakeDuration = duration;
        }

        public void TriggerHitZoom()
        {
            targetFOV = impactFOV;
        }
    }
}
