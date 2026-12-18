# Задание №2. Дрон сквозь рамки

## Что нужно сделать (обязательно)

Соберите в Unity сцену, в которой дрон пролетает коридор из рамок.

1. **Дрон на одном `Rigidbody`.** Тяга действует вдоль корпуса; ручное управление тремя осями (тангаж, крен, рыскание) и газом; стабилизатор возвращает корпус к горизонту. Основа — компоненты из занятий 4 и 5 (`DroneLift`, `DroneManualAttitude`, `DroneAutoLevel`).

2. **Коридор минимум из 5 рамок разной высоты.** Рамки стоят одна за другой вдоль полёта, центры проёмов на разной высоте; расстояние между ними подберите так, чтобы между рамками можно было выровняться.

3. **Пролёт сквозь все рамки по порядку, не задевая их.** Касание перекладины рамки — не засчитывается как «чистый» пролёт.

4. Сцена запускается без ошибок в Console.


## Дополнительно (по желанию)

- Счётчик пройденных рамок и таймер на экране (HUD).

- Режим **без стабилизации** (переключатель) — чтобы сравнить поведение.

- Подсветка следующей рамки.

Для счёта рамок можно использовать готовый **необязательный помощник** — скрипты `Gate` и `GateCourse` (ниже). Он только считает пролёты и время; дрон, управление и стабилизатор по-прежнему ваши.


## Помощник счёта рамок (необязательно)

### Как собрать рамку

Размеры взяты из эталонной сцены. Рамка — пустой объект (`Frame1`, `Frame2`, …) с четырьмя перекладинами-кубами и триггером в проёме. Ось `+Z` рамки — направление пролёта: засчитывается только полёт вперёд, по `+Z`.

Проём `5 × 4 м` (ширина × высота), толщина перекладины `0,25 м`:

|Объект|Локальная позиция|Масштаб (`Scale`)|
|-|-|-|
|`Left`|`(−2,625, 0, 0)`|`(0,25, 4,5, 0,25)`|
|`Right`|`(+2,625, 0, 0)`|`(0,25, 4,5, 0,25)`|
|`Top`|`(0, +2,125, 0)`|`(5, 0,25, 0,25)`|
|`Bottom`|`(0, −2,125, 0)`|`(5, 0,25, 0,25)`|

Коллайдеры у кубов-перекладин оставьте: именно о них дрон может удариться.

Затем на корневой объект рамки:

1. Добавьте `BoxCollider` с **Is Trigger** (его включит и сам `Gate`) и размером `(5, 4, 0,5)`: триггер заполняет проём.

2. Добавьте компонент `Gate` (код ниже). В массив `Frame` перетащите `Renderer` четырёх перекладин — `Gate` будет красить их: жёлтый — следующая рамка, зелёный — пройдена, серый — ожидает.

Расставьте рамки вдоль оси `+Z` с разной высотой центра (например, `y = 2,5` и `3,5`; шаг `15 м`). Дрон стартует перед первой рамкой, носом по `+Z`.

Если вы повернули рамку, помните: учитывается её локальная ось `+Z`.

```C#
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
        [SerializeField] private Renderer[] _frame;

        private GateCourse _course;

        public int Index { get; private set; }

        public void Bind(GateCourse course, int index)
        {
            _course = course;
            Index = index;
            GetComponent<BoxCollider>().isTrigger = true;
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
```


`Gate` ничего не считает сам: при входе дрона в триггер он сообщает об этом трассе `GateCourse`.

```C#
using UnityEngine;

namespace SimulationCourse
{
    /// <summary>Трасса из ворот: порядок прохождения, счётчик и время от первых до последних ворот.</summary>
    public sealed class GateCourse : MonoBehaviour
    {
        private static readonly Color PendingColor = new Color(0.9f, 0.9f, 0.9f);
        private static readonly Color NextColor = new Color(1f, 0.8f, 0.1f);
        private static readonly Color PassedColor = new Color(0.2f, 0.8f, 0.3f);

        [SerializeField] private Rigidbody _vehicle;
        [SerializeField] private Gate[] _gates;

        private bool _running;

        public int Passed { get; private set; }
        public int Total => _gates.Length;
        public bool Finished => Passed >= _gates.Length;
        public float Elapsed { get; private set; }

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

        private void RefreshColors()
        {
            for (int i = 0; i < _gates.Length; i++)
            {
                _gates[i].SetColor(i < Passed ? PassedColor : i == Passed ? NextColor : PendingColor);
            }
        }
    }
}
```


Условия засчитывания (метод `OnGateEntered`): вошёл именно ваш `Rigidbody`; это **следующая по порядку** рамка (`gate.Index == Passed`); скорость направлена **вдоль** `+Z` рамки. Время (`Elapsed`) начинает идти с первой пройденной рамки и останавливается после последней. Публичные свойства `Passed`, `Total`, `Finished`, `Elapsed` можно вывести в свой HUD.

### Как подключить в Inspector

3. Пустой объект `GateCourse` с компонентом `GateCourse`.

4. Поле **Vehicle** — `Rigidbody` вашего дрона (корень `Drone`).

5. Массив **Gates** — рамки **в порядке пролёта** (элемент 0 — первая рамка).

6. В каждом `Gate` — массив **Frame** с `Renderer` перекладин.

Триггер срабатывает от `Rigidbody` дрона, поэтому коллайдер дрона должен быть на нём или в его дочерних объектах.



# Код из задания 4

## Помощник счёта рамок (необязательно)

### Как собрать рамку

Размеры взяты из эталонной сцены. Рамка — пустой объект (`Frame1`, `Frame2`, …) с четырьмя перекладинами-кубами и триггером в проёме. Ось `+Z` рамки — направление пролёта: засчитывается только полёт вперёд, по `+Z`.

Проём `5 × 4 м` (ширина × высота), толщина перекладины `0,25 м`:

|Объект|Локальная позиция|Масштаб (`Scale`)|
|-|-|-|
|`Left`|`(−2,625, 0, 0)`|`(0,25, 4,5, 0,25)`|
|`Right`|`(+2,625, 0, 0)`|`(0,25, 4,5, 0,25)`|
|`Top`|`(0, +2,125, 0)`|`(5, 0,25, 0,25)`|
|`Bottom`|`(0, −2,125, 0)`|`(5, 0,25, 0,25)`|

Коллайдеры у кубов-перекладин оставьте: именно о них дрон может удариться.

Затем на корневой объект рамки:

1. Добавьте `BoxCollider` с **Is Trigger** (его включит и сам `Gate`) и размером `(5, 4, 0,5)`: триггер заполняет проём.

2. Добавьте компонент `Gate` (код ниже). В массив `Frame` перетащите `Renderer` четырёх перекладин — `Gate` будет красить их: жёлтый — следующая рамка, зелёный — пройдена, серый — ожидает.

Расставьте рамки вдоль оси `+Z` с разной высотой центра (например, `y = 2,5` и `3,5`; шаг `15 м`). Дрон стартует перед первой рамкой, носом по `+Z`.

Если вы повернули рамку, помните: учитывается её локальная ось `+Z`.

```C#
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
        [SerializeField] private Renderer[] _frame;

        private GateCourse _course;

        public int Index { get; private set; }

        public void Bind(GateCourse course, int index)
        {
            _course = course;
            Index = index;
            GetComponent<BoxCollider>().isTrigger = true;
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
```


`Gate` ничего не считает сам: при входе дрона в триггер он сообщает об этом трассе `GateCourse`.

```C#
using UnityEngine;

namespace SimulationCourse
{
    /// <summary>Трасса из ворот: порядок прохождения, счётчик и время от первых до последних ворот.</summary>
    public sealed class GateCourse : MonoBehaviour
    {
        private static readonly Color PendingColor = new Color(0.9f, 0.9f, 0.9f);
        private static readonly Color NextColor = new Color(1f, 0.8f, 0.1f);
        private static readonly Color PassedColor = new Color(0.2f, 0.8f, 0.3f);

        [SerializeField] private Rigidbody _vehicle;
        [SerializeField] private Gate[] _gates;

        private bool _running;

        public int Passed { get; private set; }
        public int Total => _gates.Length;
        public bool Finished => Passed >= _gates.Length;
        public float Elapsed { get; private set; }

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

        private void RefreshColors()
        {
            for (int i = 0; i < _gates.Length; i++)
            {
                _gates[i].SetColor(i < Passed ? PassedColor : i == Passed ? NextColor : PendingColor);
            }
        }
    }
}
```


Условия засчитывания (метод `OnGateEntered`): вошёл именно ваш `Rigidbody`; это **следующая по порядку** рамка (`gate.Index == Passed`); скорость направлена **вдоль** `+Z` рамки. Время (`Elapsed`) начинает идти с первой пройденной рамки и останавливается после последней. Публичные свойства `Passed`, `Total`, `Finished`, `Elapsed` можно вывести в свой HUD.

### Как подключить в Inspector

3. Пустой объект `GateCourse` с компонентом `GateCourse`.

4. Поле **Vehicle** — `Rigidbody` вашего дрона (корень `Drone`).

5. Массив **Gates** — рамки **в порядке пролёта** (элемент 0 — первая рамка).

6. В каждом `Gate` — массив **Frame** с `Renderer` перекладин.

Триггер срабатывает от `Rigidbody` дрона, поэтому коллайдер дрона должен быть на нём или в его дочерних объектах.



# Код из задания 5

## Цель

Добавить к ручному дрону из прошлого занятия отдельный компонент-стабилизатор: после наклона корпус сам возвращается к горизонту, а поворот `Q/E` вокруг вертикали остаётся ручным.

## Ожидаемый результат

- Сцена `DroneAutoLevel` — копия `DroneManual` с добавленным `DroneAutoLevel`.

- После короткого нажатия `W` (или `A`) дрон плавно выравнивается и не качается бесконечно.

- `Q/E` по-прежнему управляют рысканием.

- Вы можете объяснить, зачем в стабилизаторе нужны **и** ошибка ориентации, **и** угловая скорость.

## Подготовка сцены

1. В сцене `DroneManual` коротко нажмите `W` и отпустите. Запомните поведение: дрон остаётся наклонённым и уходит.

2. Скопируйте сцену: `DroneManual` → `DroneAutoLevel`. Исходную сцену не меняйте — она контрольная.

3. В копии добавьте к корню `Drone` компонент `DroneAutoLevel` (создадим ниже). `DroneLift` и `DroneManualAttitude` оставьте.

4. Масса, `Angular Damping` и стартовая высота в двух сценах **одинаковые**: иначе сравнение нечестное.

## Идея: две части контроллера

Если просто тянуть корпус к горизонту, он проскочит ноль и будет качаться: это пружина без амортизатора. Нужны две части:

$\vec\alpha = k_p\,\theta\,\hat n \;-\; k_d\,\vec\omega_{\text{наклона}}$

- $\theta\,\hat n$ — угол и ось поворота, который вернёт корпус к горизонту («ошибка»);

- $k_p$ (в коде `returnGain`) — возвращает к горизонту;

- $\vec\omega_{\text{наклона}}$ — угловая скорость наклона корпуса;

- $k_d$ (в коде `dampingGain`) — тормозит эту скорость.

Результат $\vec\alpha$ — угловое ускорение, которое мы приложим как момент (`ForceMode.Acceleration`).

В линейном приближении для одного угла получается колебание $\ddot\theta = -k_p\theta - k_d\dot\theta$: коэффициент $k_d$ задаёт затухание. Поэтому ошибка угла около нуля **не** означает, что вращение закончилось: как у маятника в нижней точке, скорость там максимальна.

## Этап 1. Ошибка ориентации

Нам важен только наклон: локальная ось `up` дрона должна совпасть с мировой вертикалью. Углы Эйлера (`eulerAngles`) для этого не нужны — вместо этого строим поворот между двумя направлениями:

```C#
Quaternion error = Quaternion.FromToRotation(transform.up, Vector3.up);
```


`error` — кратчайший поворот от текущей оси `up` корпуса к мировой вертикали. Если корпус горизонтален, это почти `identity`. Ось этого поворота перпендикулярна и `transform.up`, и `Vector3.up`, поэтому коррекция **не трогает рыскание** — вращение вокруг самого `up`.

Дрон, у которого `up` смотрит вниз, спасти этим способом нельзя: ось поворота неопределена. Поэтому в начале `FixedUpdate` добавим проверку:

```C#
if (Vector3.Dot(transform.up, Vector3.up) <= 0f) return;
```


Это граница учебной модели: при наклоне больше 90° стабилизатор молчит.

✅ Проверь: временно выведите `Debug.Log(Vector3.Angle(transform.up, Vector3.up))` — на горизонтальном дроне значение около 0, при `W` растёт.

## Этап 2. Угол и ось

Из кватерниона достаём угол и ось:

```C#
error = Quaternion.Normalize(error);
error.ToAngleAxis(out float angleDegrees, out Vector3 axis);
if (angleDegrees > 180f) angleDegrees -= 360f;

float angleRadians = angleDegrees * Mathf.Deg2Rad;
```


- `ToAngleAxis` отдаёт **градусы**, а формула контроллера — в радианах, поэтому умножаем на `Mathf.Deg2Rad`.

- `Normalize` — страховка от накопленной ошибки длины кватерниона.

- Строка с `180f` — защита: если угол вышел в диапазон `(180°, 360°)`, берём эквивалентный отрицательный. Для кратчайшего поворота `FromToRotation` она обычно не срабатывает.

`axis` — ось в **мировых** координатах: `FromToRotation` строится из мировых направлений.

## Этап 3. Угловая скорость наклона

Тормозить нужно только вращение, которое меняет наклон. Вращение вокруг самой оси `up` — это рыскание, его оставляем пилоту, иначе стабилизатор будет блокировать `Q/E`:

```C#
Vector3 tiltVelocity = Vector3.ProjectOnPlane(
    _body.angularVelocity, transform.up);
```


`ProjectOnPlane` вычитает из `angularVelocity` компонент вдоль `transform.up`. `angularVelocity` у `Rigidbody` задана в мировых осях, как и `axis`, поэтому их можно складывать.

## Этап 4. Сложить и применить

```C#
Vector3 correction = axis * (angleRadians * returnGain)
    - tiltVelocity * dampingGain;

_body.AddTorque(correction, ForceMode.Acceleration);
```


- Первое слагаемое — «пружина»: момент вдоль оси ошибки, пропорциональный углу.

- Второе — «амортизатор»: против угловой скорости наклона.

- `AddTorque` — момент в **мировых** осях (в отличие от `AddRelativeTorque` в ручном управлении); `ForceMode.Acceleration` — как и в остальных компонентах, не зависит от массы.

Поля и `Awake` — стандартные:

```C#
[SerializeField, Min(0f)] private float returnGain = 8f;
[SerializeField, Min(0f)] private float dampingGain = 3f;

private Rigidbody _body;

private void Awake()
{
    _body = GetComponent<Rigidbody>();
}
```


Собранный файл — в разделе «Итоговый код». Добавьте компонент `DroneAutoLevel` к `Drone` в сцене `DroneAutoLevel`.

## Этап 5. Сравните сцены

Выполните **одинаковый** манёвр в двух сценах:

5. В `DroneManual` коротко удерживайте `W`, затем отпустите.

6. То же в `DroneAutoLevel`.

7. Сравните время возврата и число колебаний.

8. Повторите с `A`, затем с `Q/E`.

✅ Проверь: во второй сцене дрон возвращается к горизонту (после короткого `A` и 4 секунд покоя наклон меньше примерно 3°), качания быстро затухают, `Q/E` продолжают вращать вокруг вертикали. Если стабилизатор почти блокирует `Q/E` — проверьте строку с `ProjectOnPlane` и не слишком ли велик `Angular Damping`.

Заметьте: пока удерживается `W`, дрон не лежит горизонтально — пилотный момент (`pitchAcceleration`) уравновешивается моментом стабилизатора. Оценка по модели: при $k_p = 8$ и $4$ рад/с² наклон держится около $4/8 = 0{,}5$ рад, то есть порядка 30°; уточните это на сцене. Отпустили клавишу — стабилизатор возвращает корпус к горизонту.

## Этап 6. Настройка коэффициентов

|Наблюдение|Изменение|
|-|-|
|Возврат слишком медленный|Увеличить `returnGain`|
|Долгие колебания|Увеличить `dampingGain`|
|Резкий рывок к горизонту|Уменьшить `returnGain`|

Меняйте **по одному** параметру и повторяйте один и тот же манёвр. Числа 8 и 3 — разумный старт для этой сцены (масса 1, `Angular Damping = 1`), а не универсальные значения: при другой массе или другом шаге физики придётся подбирать заново. Запишите свои значения, чтобы повторить опыт.

Заметьте: `Angular Damping` самого `Rigidbody` тоже тормозит вращение и работает вместе с `dampingGain`.

## Граница учебной модели

Контроллер не восстанавливает дрон после переворота более чем на 90° и не считает тягу каждого винта отдельно: четыре винта пока декоративные, силы действуют суммарно. Распределение тяги между роторами — отдельная задача, она не входит в обязательный результат.

## Итоговый код

```C#
using UnityEngine;

namespace SimulationCourse
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class DroneAutoLevel : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float returnGain = 8f;
        [SerializeField, Min(0f)] private float dampingGain = 3f;

        private Rigidbody _body;

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
        }

        private void FixedUpdate()
        {
            if (Vector3.Dot(transform.up, Vector3.up) <= 0f) return;

            Quaternion error = Quaternion.FromToRotation(transform.up, Vector3.up);
            error = Quaternion.Normalize(error);
            error.ToAngleAxis(out float angleDegrees, out Vector3 axis);
            if (angleDegrees > 180f) angleDegrees -= 360f;

            float angleRadians = angleDegrees * Mathf.Deg2Rad;
            Vector3 tiltVelocity = Vector3.ProjectOnPlane(
                _body.angularVelocity, transform.up);
            Vector3 correction = axis * (angleRadians * returnGain)
                - tiltVelocity * dampingGain;

            _body.AddTorque(correction, ForceMode.Acceleration);
        }
    }
}
```
