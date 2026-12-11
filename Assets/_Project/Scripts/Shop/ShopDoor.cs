using UnityEngine;

namespace TiendaMedieval
{
    /// <summary>Puerta de la tienda. Abrirla inicia el día.</summary>
    public class ShopDoor : MonoBehaviour
    {
        public Transform hinge;
        [Tooltip("Ángulo abierta. Positivo = abre hacia afuera.")]
        public float openAngle = 100f;
        public float speed = 180f;

        bool isOpen;
        float angle;

        public bool IsOpen => isOpen;

        public void SetOpen(bool open) => isOpen = open;

        void Update()
        {
            if (hinge == null) return;
            angle = Mathf.MoveTowards(angle, isOpen ? openAngle : 0f, speed * Time.deltaTime);
            hinge.localRotation = Quaternion.Euler(0f, angle, 0f);
        }
    }
}
