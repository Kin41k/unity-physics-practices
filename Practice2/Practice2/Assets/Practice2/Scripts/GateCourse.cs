using UnityEngine;

namespace SimulationCourse.Practice2
{
    // Судья трассы: проверяет чистый пролёт рамок по порядку и ведёт счёт с таймером.
    [DefaultExecutionOrder(20)]
    public sealed class GateCourse : MonoBehaviour
    {
        public Rigidbody Vehicle;
        public SphereCollider Hull;
        public Gate[] Gates;
        public int Passed { get; private set; }
        public int Faults { get; private set; }
        public int Contacts { get; private set; }
        public float Elapsed { get; private set; }
        public bool Demonstration { get; private set; }
        public bool Finished => Gates.Length > 0 && Passed == Gates.Length;
        public Gate NextGate => Passed < Gates.Length ? Gates[Passed] : null;
        public Vector3 FinishPosition => Gates[Gates.Length - 1].transform.position + Gates[Gates.Length - 1].transform.forward * 7f;
        public string Notice { get; private set; }
        // armed — заход начат спереди; dirty — задет край; running — идёт таймер;
        // mustRetreat — после ошибки нужен полный возврат перед рамкой.
        private bool armed, dirty, running, mustRetreat;
        private Vector3 previous;
        private float startTime;

        // Подготавливаем новый заезд при загрузке сцены.
        private void Awake() => ResetRun(Vehicle.position);
        // Проверяем путь дрона на каждом физическом шаге, используя время физики.
        private void FixedUpdate() => Observe(Vehicle.position, Time.fixedTime);

        // Обнуляем статистику и состояние захода, сохраняем стартовую точку наблюдения.
        public void ResetRun(Vector3 position)
        {
            Passed = Faults = Contacts = 0;
            Elapsed = 0;
            previous = position;
            armed = dirty = running = mustRetreat = Demonstration = false;
            Notice = "Лети через подсвеченную рамку";
            RefreshColors();
        }

        // Запоминаем участие демо в заезде, даже если позже пилот вернёт ручное управление.
        public void MarkDemonstration() => Demonstration = true;

        // Считаем касание и запрещаем зачёт текущей рамки до нового чистого захода.
        public void NotifyContact(Gate gate)
        {
            Contacts++;
            if (gate != NextGate) return;
            // Не снимаем отметку о касании, пока весь дрон не вернётся перед рамкой.
            dirty = true;
            Notice = "Касание — вернись за рамку";
            if (gate) gate.SetState(3);
        }

        // Проверяем отрезок движения через следующую рамку: направление, зазор и полный выход.
        public void Observe(Vector3 position, float now)
        {
            Gate gate = NextGate;
            if (!gate) return;
            if (running) Elapsed = Mathf.Max(0, now - startTime);
            // В локальных координатах рамки вход лежит со стороны -Z, а выход — со стороны +Z.
            Vector3 a = gate.transform.InverseTransformPoint(previous);
            Vector3 b = gate.transform.InverseTransformPoint(position);
            previous = position;
            float r = Hull.radius * Hull.transform.lossyScale.x;
            float edge = gate.HalfDepth + r + 0.015f;
            // Сужаем допустимую область для центра на радиус дрона, чтобы прошёл весь коллайдер.
            Vector2 inset = gate.Opening * 0.5f - Vector2.one * r;
            if (b.z <= -edge)
            {
                if (dirty || mustRetreat || (armed && a.z > -edge))
                {
                    if (dirty && !mustRetreat) Faults++;
                    Notice = "Лети через подсвеченную рамку";
                    gate.SetState(1);
                }
                armed = true;
                dirty = mustRetreat = false;
                return;
            }
            if (!armed || mustRetreat) return;

            // Проверяем весь участок пути внутри рамки: быстрый пролёт тоже не должен задевать края.
            if (ClipToSlab(a, b, edge, out Vector3 s, out Vector3 e)
                && (!InOpening(s, inset) || !InOpening(e, inset)))
                dirty = true;

            // Зачёт возможен только при движении вперёд после полного выхода за дальний край.
            if (b.z < edge || b.z <= a.z) return;
            if (dirty)
            {
                Faults++;
                armed = false;
                mustRetreat = true;
                Notice = "Пролёт не засчитан — вернись за рамку";
                gate.SetState(3);
                return;
            }

            // Таймер идёт от зачёта первой рамки до зачёта последней.
            if (!running) { running = true; startTime = now; }
            Passed++;
            armed = dirty = false;
            Notice = Finished ? "Финиш — все рамки пройдены" : "Чистый пролёт";
            RefreshColors();
        }

        // Проверяем, что центр дрона внутри проёма с уже учтённым запасом на его радиус.
        private static bool InOpening(Vector3 p, Vector2 half) =>
            Mathf.Abs(p.x) < half.x && Mathf.Abs(p.y) < half.y;

        // Обрезаем отрезок движения плоскостями Z = ±edge, оставляя участок в зоне рамки.
        private static bool ClipToSlab(Vector3 a, Vector3 b, float edge, out Vector3 s, out Vector3 e)
        {
            s = a; e = b;
            float dz = b.z - a.z;
            if (Mathf.Abs(dz) < 0.000001f) return Mathf.Abs(a.z) <= edge;
            float t1 = (-edge - a.z) / dz, t2 = (edge - a.z) / dz;
            float lo = Mathf.Max(0, Mathf.Min(t1, t2)), hi = Mathf.Min(1, Mathf.Max(t1, t2));
            if (lo > hi) return false;
            s = Vector3.LerpUnclamped(a, b, lo);
            e = Vector3.LerpUnclamped(a, b, hi);
            return true;
        }

        // Выделяем пройденные рамки и следующую цель; остальные оставляем в состоянии ожидания.
        private void RefreshColors()
        {
            for (int i = 0; i < Gates.Length; i++) Gates[i].SetState(i < Passed ? 2 : i == Passed ? 1 : 0);
        }

        // В редакторе рисуем стрелки разрешённого направления, когда выбран маршрут.
        private void OnDrawGizmosSelected()
        {
            if (Gates == null) return;
            Gizmos.color = Color.yellow;
            foreach (Gate gate in Gates)
                if (gate) Gizmos.DrawRay(gate.transform.position, gate.transform.forward * 2f);
        }
    }
}
