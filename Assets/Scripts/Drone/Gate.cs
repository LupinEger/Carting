using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Ворота: триггер в проёме рамки. Засчитывается, только если техника летит/едет
    /// по направлению ворот (forward) и ворота идут в курсе по порядку.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Gate : MonoBehaviour
    {
        [Tooltip("Renderer четырёх перекладин рамки — их красит трасса.")]
        [SerializeField] private Renderer[] _frame;

        private GateCourse _course;

        public int Index { get; private set; }

        /// <summary>Задевал ли дрон перекладины этой рамки. Такой пролёт не считается «чистым».</summary>
        public bool Touched { get; private set; }

        public void Bind(GateCourse course, int index)
        {
            _course = course;
            Index = index;
            GetComponent<BoxCollider>().isTrigger = true;
        }

        /// <summary>Дрон врезался в перекладину этой рамки (сообщает DroneContact).</summary>
        public void ReportTouch()
        {
            Touched = true;
            if (_course != null)
                _course.RefreshColors();
        }

        /// <summary>Новая попытка: рамка снова считается незадетой.</summary>
        public void ResetState()
        {
            Touched = false;
        }

        public void SetColor(Color color)
        {
            foreach (Renderer part in _frame) part.material.color = color;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_course == null || other.attachedRigidbody == null) return;
            _course.OnGateEntered(this, other.attachedRigidbody);
        }
    }
}
