using UnityEngine;

namespace ProjectileLab33.Simulation
{
    /// <summary>
    /// Управление камерой: вращение (ПКМ), зум (колёсико мыши), панорама (СКМ), сброс вида.
    /// </summary>
    public class CameraRigController : MonoBehaviour
    {
        [Header("Начальный вид")]
        [SerializeField] private Vector3 defaultPosition = new Vector3(18f, 10f, -32f);
        [SerializeField] private Vector3 defaultEulerAngles = new Vector3(10f, 0f, 0f);

        [Header("Чувствительность")]
        [SerializeField] private float rotateSpeed = 180f;
        [SerializeField] private float panSpeed = 0.04f;
        [SerializeField] private float zoomSpeed = 8f;
        [SerializeField] private float minDistanceZ = -90f;
        [SerializeField] private float maxDistanceZ = -4f;

        private void Start()
        {
            ResetView();
        }

        private void Update()
        {
            if (Input.GetMouseButton(1))
            {
                float mx = Input.GetAxis("Mouse X");
                float my = Input.GetAxis("Mouse Y");

                Vector3 pivot = GetPivotPoint();
                transform.RotateAround(pivot, Vector3.up, mx * rotateSpeed * Time.unscaledDeltaTime);
                transform.RotateAround(pivot, transform.right, -my * rotateSpeed * Time.unscaledDeltaTime);
            }

            if (Input.GetMouseButton(2))
            {
                float mx = Input.GetAxis("Mouse X");
                float my = Input.GetAxis("Mouse Y");

                Vector3 move = (-transform.right * mx - transform.up * my) * (panSpeed * Mathf.Abs(transform.position.z) * 0.1f);
                transform.position += move;
            }

            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 1e-4f)
            {
                Vector3 nextPos = transform.position + transform.forward * (scroll * zoomSpeed);
                nextPos.z = Mathf.Clamp(nextPos.z, minDistanceZ, maxDistanceZ);
                nextPos.y = Mathf.Max(0.5f, nextPos.y);
                transform.position = nextPos;
            }
        }

        public void ResetView()
        {
            transform.position = defaultPosition;
            transform.eulerAngles = defaultEulerAngles;
        }

        private Vector3 GetPivotPoint()
        {
            float dist = Mathf.Max(5f, Mathf.Abs(transform.position.z));
            return transform.position + transform.forward * dist;
        }
    }
}
