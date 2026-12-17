using UnityEngine;
using UnityEngine.InputSystem;

namespace EpicToonFX
{
    public class ETFXMouseOrbit : MonoBehaviour
    {
        public Transform target;
        public float distance = 5f;
        public float xSpeed = 120f;
        public float ySpeed = 120f;
        public float yMinLimit = -20f;
        public float yMaxLimit = 80f;
        public float distanceMin = 0.5f;
        public float distanceMax = 15f;
        public float smoothTime = 2f;

        private float rotationYAxis;
        private float rotationXAxis;
        private float velocityX;
        private float velocityY;

        private void Start()
        {
            Vector3 angles = transform.eulerAngles;
            rotationYAxis = angles.y;
            rotationXAxis = angles.x;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue() * 0.1f;
                velocityX += xSpeed * delta.x * distance * 0.02f;
                velocityY += ySpeed * delta.y * 0.02f;
            }
            rotationYAxis += velocityX;
            rotationXAxis = ClampAngle(rotationXAxis - velocityY, yMinLimit, yMaxLimit);

            Quaternion rotation = Quaternion.Euler(rotationXAxis, rotationYAxis, 0f);
            float scrollY = mouse != null ? mouse.scroll.ReadValue().y * 0.001f : 0f;
            distance = Mathf.Clamp(distance - scrollY * 5f, distanceMin, distanceMax);
            Vector3 position = rotation * new Vector3(0f, 0f, -distance) + target.position;
            transform.rotation = rotation;
            transform.position = position;

            velocityX = Mathf.Lerp(velocityX, 0f, Time.deltaTime * smoothTime);
            velocityY = Mathf.Lerp(velocityY, 0f, Time.deltaTime * smoothTime);
        }

        public static float ClampAngle(float angle, float min, float max)
        {
            if (angle < -360f) angle += 360f;
            if (angle > 360f) angle -= 360f;
            return Mathf.Clamp(angle, min, max);
        }
    }
}
