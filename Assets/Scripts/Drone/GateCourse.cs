using UnityEngine;

namespace SimulationCourse
{
    /// <summary>Трасса из ворот: порядок прохождения, счётчик и время от первых до последних ворот.</summary>
    public sealed class GateCourse : MonoBehaviour
    {
        private static readonly Color PendingColor = new Color(0.9f, 0.9f, 0.9f);    // серая — ждёт
        private static readonly Color NextColor = new Color(1f, 0.8f, 0.1f);        // жёлтая — следующая
        private static readonly Color PassedColor = new Color(0.2f, 0.8f, 0.3f);    // зелёная — пройдена
        private static readonly Color TouchedColor = new Color(0.95f, 0.25f, 0.2f); // красная — задели перекладину

        [SerializeField] private Rigidbody _vehicle;
        [SerializeField] private Gate[] _gates;

        private bool _running;

        public int Passed { get; private set; }
        public int Total => _gates.Length;
        public bool Finished => Passed >= _gates.Length;
        public float Elapsed { get; private set; }

        /// <summary>Сколько рамок пройдено без касания перекладин.</summary>
        public int CleanPassed
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _gates.Length; i++)
                    if (i < Passed && !_gates[i].Touched)
                        count++;
                return count;
            }
        }

        /// <summary>Сколько рамок было задето. Ноль — ни одного касания перекладин.</summary>
        public int TouchedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _gates.Length; i++)
                    if (_gates[i].Touched)
                        count++;
                return count;
            }
        }

        /// <summary>Все рамки пройдены по порядку и ни одну не задели.</summary>
        public bool CleanFinished => Finished && TouchedCount == 0;

        private void Awake()
        {
            for (int i = 0; i < _gates.Length; i++) _gates[i].Bind(this, i);
            RefreshColors();
        }

        private void Update()
        {
            if (_running && !Finished) Elapsed += Time.deltaTime;
        }

        public void OnGateEntered(Gate gate, Rigidbody body)
        {
            if (body != _vehicle || Finished || gate.Index != Passed) return;
            if (Vector3.Dot(body.linearVelocity, gate.transform.forward) <= 0f) return;

            _running = true;
            Passed++;
            RefreshColors();
        }

        /// <summary>Новая попытка: счёт, время и отметки о касаниях обнуляются.</summary>
        public void ResetCourse()
        {
            _running = false;
            Passed = 0;
            Elapsed = 0f;
            for (int i = 0; i < _gates.Length; i++) _gates[i].ResetState();
            RefreshColors();
        }

        /// <summary>
        /// Красит рамки по состоянию трассы. Публичная, потому что вызывается ещё и из
        /// Gate.ReportTouch: задетую рамку нужно перекрасить сразу, не дожидаясь пролёта.
        /// </summary>
        public void RefreshColors()
        {
            for (int i = 0; i < _gates.Length; i++)
            {
                _gates[i].SetColor(_gates[i].Touched ? TouchedColor
                    : i < Passed ? PassedColor
                    : i == Passed ? NextColor
                    : PendingColor);
            }
        }
    }
}
