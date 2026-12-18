# Задание №4. Машина (картинг)

## Что нужно сделать (обязательно)

### 1. Шасси

- Корпус с `Rigidbody` и **четырьмя точками колёс** (передние левое/правое, задние левое/правое) на уровне земли.

- Корпус опирается на коллайдер **без трения**; колёса — точки приложения сил.

- Низкий центр масс: картинг не переворачивается в поворотах.

- Статические нормальные силы на колёсах считаются из массы и доли веса на передней оси $N_f = mg\cdot s_f,\ N_r = mg\cdot(1-s_f)$ (по половине на колесо); доля $s_f$ — параметр в инспекторе.

### 2. Руль

- Передние колёса визуально поворачиваются на `_maxSteerAngle`.

- Ввод — через Input System: действие `Move` (`Vector2`: WASD и стик), `x` — руль, `y` — газ/тормоз.

### 3. Шины

- Скорость каждой точки колеса раскладывается на $v_{long}$ и $v_{lat}$.

- Боковая сила шины $F_y = -C_\alpha v_{lat}$ (разная жёсткость у передней и задней оси).

- Силы ограничены **фрикционным кругом** $\sqrt{F_x^2+F_y^2}\le\mu N$.

- Есть сопротивление качению и тормоз (`S`): картинг останавливается и не едет назад.

### 4. Двигатель с кривой момента

- Отдельный класс двигателя, момент берётся из `AnimationCurve` $M(rpm)$: по оси X — обороты, по оси Y — момент в Н·м.

- Обороты считаются по уравнению вращения с инерцией маховика $J\dot\omega = M_{drive} - M_{friction} - M_{load}$, газ сглажен.

- Двигатель связан с колёсами: обороты не могут быть ниже оборотов колёс, умноженных на передаточное число.

- Ограничитель оборотов: у `maxRpm` момент падает к нулю. Скорость картинга ограничена этим, а не отдельной проверкой.

- Двигатель вызывается **один раз за физический шаг**.

### 5. Ручник

- Новое действие Input System (`Button`, например `Space` и `buttonSouth` на геймпаде).

- Пока оно зажато, у **задних** колёс $C_\alpha = 0$ (желательно ещё увеличить сопротивление качению).

- Картинг должен входить в занос.

### 6. Телеметрия

На экране (UI Text или `OnGUI`) — **минимум 6 параметров**:

1. скорость (м/с и км/ч);

2. RPM;

3. текущий момент двигателя;

4. $F_x$ — суммарная продольная сила задней оси;

5. $F_y$ — суммарная боковая сила передней оси;

6. slip ratio или $v_{lat}$ каждого колеса (или хотя бы их знаки).

### Ориентиры, по которым проверяют работоспособность

Эти значения получены на эталонной сцене с массой 220 кг и параметрами из практик 9–12; ваши числа могут отличаться — настройте поведение так, чтобы по смыслу выполнялось то же:

- за 12 секунд полного газа скорость больше 12 м/с, но не растёт бесконечно (в эталоне — меньше 25 м/с, обороты не выходят за `Max Rpm`, а ближе к концу высокие, больше 4000);

- резкий руль на скорости поворачивает корпус заметно, больше чем на 15° за 1.5 с;

- полное торможение после разгона останавливает картинг (скорость меньше 1 м/с за 4 с);

- в повороте с ручником боковая скорость задних колёс заметно больше, чем без ручника (в эталоне — минимум на 1.5 м/с);

# Картинг: шасси, вес по осям, руль

## Подготовка сцены

1. В пустой сцене создайте землю: `Cube` с масштабом `(400, 1, 400)` и позицией `(0, -0.5, 0)`, чтобы верхняя грань лежала на `y = 0`.

2. Создайте пустой объект `Kart` в точке `(0, 0, 0)` и добавьте на него:

  - `Rigidbody`: `Mass = 220`, `Linear Damping = 0`, `Angular Damping = 0.5`, `Interpolate = Interpolate`;

  - `Box Collider`: `Center = (0, 0.17, 0)`, `Size = (1.1, 0.3, 1.8)`;

  - скрипт `KartController` (создайте его в папке `Scripts`, пока пустой класс).

3. **Корпус опирается на коллайдер без трения.** Создайте `Physic Material` (в Unity 6 — `Physics Material`) `Frictionless`:
`Dynamic Friction = 0`, `Static Friction = 0`, `Friction Combine = Minimum` — и назначьте его `Box Collider` картинга.
Сцепление с землёй будут давать **наши** силы шин, а не трение коллайдера. Если оставить трение по умолчанию,
корпус будет тормозить и «цепляться» сам, и вы не поймёте, где работает ваша модель, а где — движок.

4. Визуальный корпус: дочерний `Cube` `Chassis` с позицией `(0, 0.17, 0)` и масштабом `(1.1, 0.3, 1.8)`, **без коллайдера**
(удалите `Box Collider` у куба). Любую готовую модель картинга можно использовать вместо кубов.

5. Внутри `Kart` создайте 4 пустых объекта-точки колёс **на уровне земли** (локальный `y = 0`):

  |Объект|Локальная позиция|
|-|-|
|`FrontLeftWheelPoint`|`(-0.55, 0, 0.7)`|
|`FrontRightWheelPoint`|`(0.55, 0, 0.7)`|
|`RearLeftWheelPoint`|`(-0.55, 0, -0.7)`|
|`RearRightWheelPoint`|`(0.55, 0, -0.7)`|

  Колёса в нашей модели — **не физические объекты**, а точки, в которых мы прикладываем силы. Поэтому они должны лежать там,
где шина касается земли.

6. Визуальные колёса — дочерние объекты каждой точки: `Cylinder` с локальной позицией `(0, 0.3, 0)`, масштабом `(0.6, 0.1, 0.6)` и
поворотом `(0, 0, 90)`; **коллайдер у цилиндров удалите**. Радиус колеса 0.3 м, поэтому центр цилиндра на высоте 0.3 м, и колесо сидит на земле.
Так как цилиндр дочерний к точке, он поворачивается вместе с ней — этим мы и повернём руль.

7. **New Input System.** Убедитесь, что в `Project Settings → Player → Active Input Handling` выбрано `Input System Package (New)` или `Both`.
Создайте `KartControls.inputactions` (`Create → Input Actions`):

  - Action Map: **Kart**.

  - Action **Move**: `Action Type = Value`, `Control Type = Vector2`. Binding — `Add Up\Down\Left\Right Composite` (2D Vector Composite):
`Up = W`, `Down = S`, `Left = A`, `Right = D`. Вторым binding добавьте `<Gamepad>/leftStick`.

  - Action **Handbrake**: `Action Type = Button`, binding `Space`, второй binding `<Gamepad>/buttonSouth`.
Он понадобится на практике 12; создайте его сразу, чтобы не возвращаться.

  Нажмите `Save Asset`. Во вкладке `Project` у файла появятся вложенные ассеты `Kart/Move` и `Kart/Handbrake` — это `InputActionReference`, их мы подключим в инспекторе.

8. Сохраните сцену.

## Этап 1. Вес по осям

### Физика

Полный вес картинга:

$W = m g, \qquad g = 9.81\ \text{м/с}^2,$

где $m$ — масса `Rigidbody`. Делим его между осями параметром $s_f$ (`frontAxleShare`, доля веса на передней оси):

$W_f = s_f W, \qquad W_r = (1 - s_f)\,W.$

Нормальная сила на каждое колесо — половина веса оси:

$N_{FL} = N_{FR} = \frac{W_f}{2}, \qquad N_{RL} = N_{RR} = \frac{W_r}{2}.$

Нормальная сила $N$ — это то, что «прижимает» шину к земле. Чем больше $N$, тем больше силы сцепления $\mu N$ шина может передать (практика 10).
У картинга двигатель и водитель сзади, поэтому на заднюю ось приходится больше веса: берём $s_f = 0.45$.
Для $m = 220$ кг получаем $W \approx 2158$ Н, на каждое переднее колесо около 486 Н, на каждое заднее около 594 Н.

**Центр масс.** Коллайдер лежит низко, но `Rigidbody` по умолчанию берёт центр масс из геометрии. Мы задаём его вручную в `Awake`
(`y = 0.15`, ниже середины корпуса): чем ниже центр масс, тем сложнее картингу перевернуться в повороте.

### Код

Начните с полей и метода расчёта. Константы `FrontLeft…RearRight` — индексы колёс в массиве нормальных сил; они понадобятся на всех следующих практиках.

```C#
using UnityEngine;

namespace SimulationCourse
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class KartController : MonoBehaviour
    {
        public const int FrontLeft = 0;
        public const int FrontRight = 1;
        public const int RearLeft = 2;
        public const int RearRight = 3;

        [Header("Physics")]
        [SerializeField] private float _gravity = 9.81f;

        [Header("Wheel attachment points")]
        [SerializeField] private Transform _frontLeftWheel;
        [SerializeField] private Transform _frontRightWheel;
        [SerializeField] private Transform _rearLeftWheel;
        [SerializeField] private Transform _rearRightWheel;

        [Tooltip("Низкий центр масс не даёт картингу переворачиваться в поворотах.")]
        [SerializeField] private Vector3 _centerOfMass = new Vector3(0f, 0.15f, 0f);

        [Header("Weight distribution")]
        [Range(0f, 1f)]
        [SerializeField] private float _frontAxleShare = 0.45f;

        private Rigidbody _rb;
        private readonly float[] _normalForce = new float[4];

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.centerOfMass = _centerOfMass;
            ComputeStaticWheelLoads();
        }

        private void ComputeStaticWheelLoads()
        {
            float totalWeight = _rb.mass * _gravity;
            float frontWeight = totalWeight * _frontAxleShare;
            float rearWeight = totalWeight * (1f - _frontAxleShare);

            _normalForce[FrontLeft] = frontWeight * 0.5f;
            _normalForce[FrontRight] = frontWeight * 0.5f;
            _normalForce[RearLeft] = rearWeight * 0.5f;
            _normalForce[RearRight] = rearWeight * 0.5f;
        }
    }
}
```


`[RequireComponent]` гарантирует, что `Rigidbody` на объекте есть, а `GetComponent` в `Awake` его находит. Нормальные силы считаются один раз:
пока подвески нет, вес картинга по колёсам не меняется. (Перераспределение веса при разгоне и в поворотах в нашу модель не входит.)

Назначьте в инспекторе `KartController` четыре точки колёс.

> ✅ **Проверь:** запустите сцену — картинг стоит на земле и не проваливается и не подпрыгивает. Добавьте в конец `Awake`
`Debug.Log($"N: {_normalForce[0]:0} {_normalForce[2]:0}");` — в консоли должно быть около `486 594`. Потом удалите эту строку.

## Этап 2. Ввод и поворот передних колёс

### Физика (точнее, кинематика)

Одно действие `Move` — это `Vector2`:

- `move.x` — руль, от −1 до 1;

- `move.y` — газ/тормоз, от −1 до 1: вперёд — газ, назад — тормоз (на практике 10).

Руль поворачивает передние колёса вокруг вертикальной оси на угол

$\delta = \delta_{max} \cdot \text{steer}, \qquad \delta_{max} = 30^\circ.$

Угол поворота колёс влияет не только на картинку: в практике 10 направление силы шины будет определяться направлением `wheel.forward`, то есть
повёрнутые передние колёса будут тянуть картинг в сторону.

### Код

Добавьте в `KartController` поля. Начальный поворот колёс запоминаем, чтобы не сбить настройку модели: поворот руля — это
**добавка** к исходной ориентации.

```C#
using UnityEngine.InputSystem;   // в начало файла

        [Header("Steering")]
        [SerializeField] private float _maxSteerAngle = 30f;

        [Header("Input (New Input System)")]
        [SerializeField] private InputActionReference _moveActionRef;

        private Quaternion _frontLeftInitialLocalRot;
        private Quaternion _frontRightInitialLocalRot;

        private float _throttleInput;   // -1..1
        private float _steerInput;      // -1..1
```


В `Awake` запомните начальные повороты (до вызова `ComputeStaticWheelLoads`):

```C#
            _frontLeftInitialLocalRot = _frontLeftWheel.localRotation;
            _frontRightInitialLocalRot = _frontRightWheel.localRotation;
```


Действие нужно включать вручную и выключать вместе с компонентом:

```C#
        private void OnEnable()
        {
            _moveActionRef.action.Enable();
        }

        private void OnDisable()
        {
            _moveActionRef.action.Disable();
        }
```


Чтение ввода и поворот колёс. Всё это — визуальная часть, поэтому она в `Update`, а не в `FixedUpdate`:

```C#
        private void Update()
        {
            ReadInput();
            RotateFrontWheels();
        }

        private void ReadInput()
        {
            Vector2 move = _moveActionRef.action.ReadValue<Vector2>();
            _steerInput = Mathf.Clamp(move.x, -1f, 1f);
            _throttleInput = Mathf.Clamp(move.y, -1f, 1f);
        }

        private void RotateFrontWheels()
        {
            Quaternion steer = Quaternion.Euler(0f, _maxSteerAngle * _steerInput, 0f);
            _frontLeftWheel.localRotation = _frontLeftInitialLocalRot * steer;
            _frontRightWheel.localRotation = _frontRightInitialLocalRot * steer;
        }
```


Перетащите в поле `Move Action Ref` ассет `KartControls → Kart/Move`.

# Шины: боковая сила, фрикционный круг, сопротивление качению, тормоз

## Цель

Научить картинг ехать и поворачивать. К концу практики вы реализуете:

1. Тягу задней оси от двигателя с постоянным моментом.

2. Сопротивление качению и тормоз (клавиша `S`).

3. Разложение скорости точки колеса на продольную $v_{long}$ и боковую $v_{lat}$ части.

4. Боковую силу шины $F_y = -C_\alpha v_{lat}$.

5. Ограничение силы **фрикционным кругом** $\sqrt{F_x^2 + F_y^2} \le \mu N$.

## Ожидаемый результат

Картинг разгоняется на `W`, тормозит на `S`, поворачивает на `A`/`D`. На малых скоростях рулится уверенно, на большой скорости
с резким рулём шины срываются в скольжение. Предела скорости пока нет — его даст двигатель на практике 11.

## Подготовка сцены

Откройте сцену практики 9. На `Kart` должны быть `Rigidbody` (220 кг), `Box Collider` с материалом `Frictionless`, четыре точки колёс и `KartController` с
весом по осям и рулём. Новых объектов не нужно.

## Этап 3. Тяга постоянным моментом, сопротивление качению, тормоз

### Физика

На этом этапе двигатель — просто число: постоянный момент $M = 40$ Н·м при полном газе. Он проходит через трансмиссию с передаточным числом $i = 12$
и КПД $\eta = 0.9$ и делится поровну между двумя задними (ведущими) колёсами радиуса $r = 0.3$ м:

$T_{wheel} = \frac{M \cdot \text{throttle} \cdot i \cdot \eta}{2}, \qquad F_x = \frac{T_{wheel}}{r}.$

Для полного газа: $T_{wheel} = 216$ Н·м, $F_x = 720$ Н на колесо, то есть около 1440 Н на оба. Для массы 220 кг это ускорение $\approx 6.5$ м/с².

**Сопротивление качению.** Шина деформируется, и на ходу теряется энергия. Берём линейную модель:

$F_{roll} = -k_{roll}\, v_{long}, \qquad k_{roll} = 2\ \text{Н·с/м на колесо}.$

**Тормоз.** Тормозит клавиша `S` (`throttle < 0`). Сила тормоза направлена против продольной скорости колеса:

$F_{brake} = -\text{clamp}(v_{long}, -1, 1) \cdot B \cdot \text{brake}, \qquad B = 500\ \text{Н на колесо}, \quad \text{brake} = \max(0, -\text{throttle}).$

Почему `clamp(v, −1, 1)`, а не `sign(v)`: у самой остановки скорость колеблется около нуля, и `sign` заставлял бы силу тормоза менять знак каждый шаг — картинг дрожал бы
и «ехал» назад. Через `clamp` сила плавно спадает до нуля на скоростях меньше 1 м/с. Заднего хода в нашей модели нет: `S` только тормозит.

Двигатель, привод и тормоз прикладываются в **точках колёс**, вдоль направления колеса (`wheel.forward`).

### Код

Добавьте поля. Момент `_engineTorque` — временная переменная этого этапа: на практике 11 её заменит класс `KartEngine`.

```C#
        [Header("Engine & drivetrain")]
        [SerializeField] private float _engineTorque = 40f;             // Н·м, пока постоянный
        [SerializeField] private float _gearRatio = 12f;
        [SerializeField] private float _drivetrainEfficiency = 0.9f;
        [SerializeField] private float _wheelRadius = 0.3f;

        [Header("Tyres")]
        [SerializeField] private float _rollingResistance = 2f;          // Н·с/м на колесо
        [SerializeField] private float _brakeForce = 500f;               // Н на колесо
```


Физика — только в `FixedUpdate`: шаг фиксирован, и результат не зависит от частоты кадров. Метод `ApplyWheelForces` будет вызываться для **каждого** колеса.
Мы вычисляем момент и тормоз один раз, а в метод передаём готовые числа.

```C#
        private void FixedUpdate()
        {
            // Момент на одно ведущее колесо (два задних).
            float wheelTorque = _engineTorque * Mathf.Max(0f, _throttleInput) * _gearRatio * _drivetrainEfficiency * 0.5f;
            float brake = Mathf.Max(0f, -_throttleInput);

            ApplyWheelForces(_frontLeftWheel, 0f, brake);
            ApplyWheelForces(_frontRightWheel, 0f, brake);
            ApplyWheelForces(_rearLeftWheel, wheelTorque, brake);
            ApplyWheelForces(_rearRightWheel, wheelTorque, brake);
        }

        private void ApplyWheelForces(Transform wheel, float driveTorque, float brake)
        {
            Vector3 position = wheel.position;
            Vector3 velocity = _rb.GetPointVelocity(position);   // скорость именно этой точки, а не центра масс
            float vLong = Vector3.Dot(velocity, wheel.forward);

            float fx = driveTorque / _wheelRadius;                       // тяга двигателя
            fx += -_rollingResistance * vLong;                           // сопротивление качению
            fx += -Mathf.Clamp(vLong, -1f, 1f) * _brakeForce * brake;    // тормоз

            _rb.AddForceAtPosition(wheel.forward * fx, position, ForceMode.Force);
        }
```


`GetPointVelocity` учитывает вращение корпуса: у точки на борту при развороте есть своя скорость, не равная скорости центра масс. Она понадобится на следующем этапе.

> ✅ **Проверь:** `W` — картинг уверенно разгоняется (через 3 секунды скорость заметно больше 15 м/с); отпустили — медленно замедляется; `S` — тормозит до остановки и **не** едет назад.
Руль почти ничего не даёт: корпус стоит на коллайдере без трения, боковой силы нет, и картинг скользит, как по льду. Это ожидаемо — боковую силу вы добавите на следующем этапе.
Скорость растёт без предела, пока её не уравновесит сопротивление качению: ограничитель оборотов появится на практике 11.

## Этап 4. Шины: боковая сила и фрикционный круг

### Физика

**Скорость точки колеса.** Шина «видит» своё движение в собственных осях: вперёд вдоль колеса и вбок.
Если $\vec v$ — скорость точки колеса, $\hat f$ — направление `wheel.forward`, $\hat r$ — `wheel.right`:

$v_{long} = \vec v \cdot \hat f, \qquad v_{lat} = \vec v \cdot \hat r.$

$v_{lat}$ — это скорость бокового скольжения шины. У колеса, катящегося без проскальзывания, она равна нулю.

**Боковая сила** возникает, когда шина скользит вбок, и тормозит это скольжение. Простейшая линейная модель:

$F_y = -C_\alpha\, v_{lat}.$

$C_\alpha$ (боковая жёсткость, Н·с/м) говорит, насколько «цепкая» шина. У передних колёс $C_\alpha = 400$, у задних $500$: заднюю ось делаем чуть цепче передней,
иначе на повороте корма будет сносить, и картинг трудно удержать.
Когда колесо повернуто на угол $\delta$, вектор скорости вперёд уже не совпадает с `wheel.forward`; появляется $v_{lat} \ne 0$, шина создаёт $F_y$ и **тянет** картинг в сторону поворота.
Это и есть рулевое управление.

**Фрикционный круг.** Шина не может передать больше силы, чем позволяет сцепление: суммарная сила в плоскости контакта ограничена

$\sqrt{F_x^2 + F_y^2} \le \mu N, \qquad \mu = 1.0.$

Тяга и боковая сила делят **один** запас сцепления: пока шина тянет изо всех сил, на поворот у неё остаётся меньше. Геометрически вектор $(F_x, F_y)$ не может выйти за круг радиуса $\mu N$.
Если расчётная сила длиннее — обрезаем её **по длине**, сохраняя направление; в Unity это `Vector2.ClampMagnitude`. Когда обрезание срабатывает, шина скользит — это и есть срыв.

Предельное боковое ускорение следует из круга: сумма $\mu N$ по четырём колёсам равна $\mu m g$, поэтому
$a_{lat} \le \mu g \approx 9.8\ \text{м/с}^2$, а минимальный радиус поворота на скорости $v$ равен

$R_{min} = \frac{v^2}{\mu g}.$

На скорости 10 м/с — около 10 м, на 20 м/с — около 41 м.

**Почему $C_\alpha$ нельзя брать слишком большим.** Мы интегрируем явно: сила считается по скорости, известной в начале шага, и действует на
протяжении шага $\Delta t = 0.02$ с. Если гасить боковую скорость всеми колёсами, то одна и та же поправка на каждом шаге —

$v_{lat}^{new} = v_{lat}\left(1 - \frac{\sum C_\alpha\, \Delta t}{m}\right).$

Для четырёх колёс с одинаковым $C_\alpha$: множитель $1 - 4C_\alpha \Delta t / m$. Пока
$4C_\alpha \Delta t/m < 1$, скорость затухает плавно. Если оно между 1 и 2, скорость каждый шаг «перелетает» через ноль и меняет знак, но амплитуда падает; при

$\frac{4 C_\alpha \Delta t}{m} > 2$

амплитуда **растёт**, и картинг дрожит и улетает. Для $m = 220$ кг и $\Delta t = 0.02$ с это $C_\alpha > 5500$ Н·с/м; реальный предел ниже, потому что
добавляется вращение корпуса. С нашими $C_\alpha = 400$ и $500$ значение равно $\approx 0.16$ — запас большой. Дрожь на малой скорости при больших $C_\alpha$ — типичный признак этого предела.

### Код

Добавьте структуру состояния шины (она нужна для телеметрии на практике 12) — над классом, внутри `namespace`:

```C#
    public struct WheelState
    {
        public float VLong;
        public float VLat;
        public float Fx;
        public float Fy;
    }
```


И поля в класс. Обратите внимание: на передних и задних колёсах разная $C_\alpha$, поэтому она не поле метода, а аргумент:

```C#
        [Header("Tyres")]
        [SerializeField] private float _frictionCoefficient = 1.0f;     // μ
        [SerializeField] private float _frontLateralStiffness = 400f;   // Cα, Н·с/м
        [SerializeField] private float _rearLateralStiffness = 500f;
        // _rollingResistance и _brakeForce уже есть с этапа 3

        private readonly WheelState[] _wheels = new WheelState[4];
        public WheelState[] Wheels => _wheels;
```


Теперь метод `ApplyWheelForces` получает индекс колеса (чтобы взять его нормальную силу), жёсткость и сопротивление качению — и считает фрикционный круг.
Этот метод в дальнейшем не меняется:

```C#
        private void ApplyWheelForces(int index, Transform wheel, float driveTorque, float brake,
            float lateralStiffness, float rollingResistance)
        {
            Vector3 position = wheel.position;
            Vector3 velocity = _rb.GetPointVelocity(position);

            float vLong = Vector3.Dot(velocity, wheel.forward);
            float vLat = Vector3.Dot(velocity, wheel.right);

            float fx = driveTorque / _wheelRadius;                       // тяга двигателя
            fx += -rollingResistance * vLong;                            // сопротивление качению
            fx += -Mathf.Clamp(vLong, -1f, 1f) * _brakeForce * brake;    // тормоз
            float fy = -lateralStiffness * vLat;                         // боковая сила шины

            // Фрикционный круг: √(Fx² + Fy²) ≤ μ·N
            Vector2 force = Vector2.ClampMagnitude(new Vector2(fx, fy), _frictionCoefficient * _normalForce[index]);

            _rb.AddForceAtPosition(wheel.forward * force.x + wheel.right * force.y, position, ForceMode.Force);
            _wheels[index] = new WheelState { VLong = vLong, VLat = vLat, Fx = force.x, Fy = force.y };
        }
```


И `FixedUpdate` вызывает его для всех четырёх колёс:

```C#
        private void FixedUpdate()
        {
            // Момент на одно ведущее колесо (два задних).
            float wheelTorque = _engineTorque * Mathf.Max(0f, _throttleInput) * _gearRatio * _drivetrainEfficiency * 0.5f;
            float brake = Mathf.Max(0f, -_throttleInput);

            ApplyWheelForces(FrontLeft, _frontLeftWheel, 0f, brake, _frontLateralStiffness, _rollingResistance);
            ApplyWheelForces(FrontRight, _frontRightWheel, 0f, brake, _frontLateralStiffness, _rollingResistance);
            ApplyWheelForces(RearLeft, _rearLeftWheel, wheelTorque, brake, _rearLateralStiffness, _rollingResistance);
            ApplyWheelForces(RearRight, _rearRightWheel, wheelTorque, brake, _rearLateralStiffness, _rollingResistance);
        }
```


# Двигатель с кривой момента

## Цель

Заменить «постоянный момент» реалистичным двигателем:

1. Вынести двигатель в отдельный класс `KartEngine`.

2. Ввести обороты `rpm` и связать их со скоростью колёс.

3. Взять момент из кривой $M(rpm)$ — `AnimationCurve`.

4. Добавить инерцию маховика и плавный отклик газа.

5. Добавить ограничитель оборотов (rev limiter), который заодно ограничивает скорость.

6. Подключить двигатель к задней оси `KartController`.

## Ожидаемый результат

- Двигатель выдаёт разный момент на разных оборотах, как реальный ДВС.

- Обороты растут и падают **не мгновенно**, а с инерцией.

- В «красной зоне» момент падает до нуля — картинг перестаёт ускоряться.

- Максимальная скорость ограничена: не выше ≈ 21 м/с (≈ 75 км/ч), без отдельной строки «если скорость больше — не давать газ».

## Подготовка сцены

7. Откройте сцену практики 10. На `Kart` есть `Rigidbody`, `KartController` с шинами и константный `_engineTorque`.

8. Создайте скрипт `KartEngine.cs` и повесьте его на **тот же объект** `Kart`.

9. Перетащите компонент `KartEngine` в поле `Engine` у `KartController` (поле появится на этапе 1).

## Этап 1. Двигатель отдельным классом (момент ещё постоянный)

### Зачем

Разделяем ответственность: `KartController` отвечает за шасси и колёса, `KartEngine` — за двигатель и обороты.
Двигатель можно заменить, не трогая физику шин.

```C#
using UnityEngine;

namespace SimulationCourse
{
    public sealed class KartEngine : MonoBehaviour
    {
        [SerializeField] private float _maxTorque = 40f;   // Н·м при полном газе

        public float CurrentTorque { get; private set; }

        /// <summary>Один шаг двигателя. Возвращает момент на коленвале, Н·м.</summary>
        public float Simulate(float throttleInput, float deltaTime)
        {
            CurrentTorque = _maxTorque * Mathf.Clamp01(throttleInput);
            return CurrentTorque;
        }
    }
}
```


### Что меняем в `KartController`

Удалите поле `_engineTorque` и добавьте ссылку на двигатель и свойство момента (оно понадобится телеметрии):

```C#
        [Header("Engine & drivetrain")]
        [SerializeField] private KartEngine _engine;
        // _gearRatio, _drivetrainEfficiency, _wheelRadius остаются как были

        public float EngineTorque { get; private set; }
        public KartEngine Engine => _engine;
```


В начале `FixedUpdate` двигатель вызывается **один раз за физический шаг**, а не в `ApplyWheelForces`:

```C#
        private void FixedUpdate()
        {
            EngineTorque = _engine.Simulate(Mathf.Max(0f, _throttleInput), Time.fixedDeltaTime);

            // Момент на одно ведущее колесо (два задних).
            float wheelTorque = EngineTorque * _gearRatio * _drivetrainEfficiency * 0.5f;
            float brake = Mathf.Max(0f, -_throttleInput);
            // … дальше вызовы ApplyWheelForces без изменений
        }
```


`Simulate` меняет состояние двигателя (обороты, сглаженный газ). Вызвать его ещё раз — значит прожить ещё один шаг интегрирования за тот же момент времени.
Если вызывать `Simulate` внутри `ApplyWheelForces`, то он сработает дважды (по разу на каждое ведущее колесо): обороты будут расти вдвое быстрее, и результат будет зависеть от числа колёс.

> ✅ **Проверь:** картинг едет так же, как на практике 10, но момент теперь приходит из `KartEngine`.

## Этап 2. Обороты и кривая момента $M(rpm)$

### Физика

В реальном двигателе момент зависит от оборотов: на низких «не тянет», в середине максимум, на высоких спад. Эту зависимость задают кривой:

$M = M_{max}(rpm) \cdot \text{throttle}.$

**Откуда взять обороты.** У нашего картинга нет сцепления: двигатель жёстко соединён с колёсами через передачу $i$. Поэтому двигатель **не может крутиться медленнее колёс**:

$rpm_{wheel} = \frac{|v|}{2\pi r}\cdot 60, \qquad rpm \ge rpm_{wheel}\cdot i.$

Для $r = 0.3$ м, $i = 12$ на скорости 10 м/с: $rpm_{wheel} \approx 318$, и двигатель обязан крутиться хотя бы на $\approx 3800$ rpm. А на холостом ходу — не медленнее $rpm_{idle}$.
На этом этапе обороты просто равны нижней границе:

$rpm = \max(rpm_{idle},\ rpm_{wheel}\cdot i).$

### Код

Добавьте в `KartEngine` (поля `_maxTorque` и старый `Simulate` замените):

```C#
        [Header("RPM settings")]
        [SerializeField] private float _idleRpm = 1000f;
        [SerializeField] private float _maxRpm = 8000f;

        [Header("Torque curve")]
        [Tooltip("X = rpm, Y = максимальный момент при полном газе (Н·м).")]
        [SerializeField] private AnimationCurve _torqueCurve = new AnimationCurve(
            new Keyframe(1000f, 25f),
            new Keyframe(3000f, 38f),
            new Keyframe(5000f, 40f),
            new Keyframe(6500f, 35f),
            new Keyframe(8000f, 15f));

        public float CurrentRpm { get; private set; }
        public float CurrentTorque { get; private set; }
        public float MaxRpm => _maxRpm;

        private void Awake()
        {
            CurrentRpm = _idleRpm;
        }

        public float Simulate(float throttleInput, float forwardSpeed, float gearRatio, float wheelRadius, float deltaTime)
        {
            float wheelRpm = Mathf.Abs(forwardSpeed) / Mathf.Max(wheelRadius, 0.0001f) * 60f / (2f * Mathf.PI);
            CurrentRpm = Mathf.Clamp(Mathf.Max(_idleRpm, wheelRpm * gearRatio), _idleRpm, _maxRpm);

            CurrentTorque = _torqueCurve.Evaluate(CurrentRpm) * Mathf.Clamp01(throttleInput);
            return CurrentTorque;
        }
```


Точки кривой даны в таблице — это итоговая кривая, она нужна и в следующих этапах:

|rpm|1000|3000|5000|6500|8000|
|-|-|-|-|-|-|
|$M_{max}$, Н·м|25|38|40|35|15|

Кривая задана значением по умолчанию в коде, поэтому она появится у только что добавленного компонента. Если вы добавили `KartEngine` на объект **до** того, как вписали значения, в инспекторе будет пустая кривая —
нажмите `⋮ → Reset` у компонента или нарисуйте кривую в инспекторе по таблице.

В `KartController` теперь нужна скорость вдоль корпуса. Добавьте свойство и передавайте его в `Simulate`:

```C#
        public float ForwardSpeed { get; private set; }

        // в начале FixedUpdate:
            ForwardSpeed = Vector3.Dot(_rb.linearVelocity, transform.forward);
            EngineTorque = _engine.Simulate(Mathf.Max(0f, _throttleInput), ForwardSpeed, _gearRatio, _wheelRadius, Time.fixedDeltaTime);
```


`linearVelocity` — скорость `Rigidbody` в Unity 6 (старое имя `velocity` устарело).

> ✅ **Проверь:** разгоняйтесь и смотрите на обороты — они растут вместе со скоростью, а момент (`CurrentTorque`) меняется по кривой: тянет сильнее около 5000 rpm.
Чтобы видеть числа, добавьте во `KartEngine` **временный** метод
`private void OnGUI() => GUI.Label(new Rect(10, 10, 300, 20), $"RPM {CurrentRpm:0}   M {CurrentTorque:0}");` — на практике 12 его заменит телеметрия.

## Этап 3. Инерция маховика и плавный газ

### Физика

Коленвал с маховиком — вращающаяся масса с моментом инерции $J$. Его уравнение вращения:

$J \dot\omega = M_{drive} - M_{friction} - M_{load}.$

Угловая скорость связана с оборотами как $rpm = \omega \cdot 60/2\pi$, поэтому

$\frac{d\,rpm}{dt} = M_{net}\cdot\frac{60}{2\pi J}, \qquad M_{net} = M_{drive} - M_{friction} - M_{load}.$

- **Большой $J$** — тяжёлый маховик, двигатель раскручивается медленно.

- **Малый $J$** — резкий двигатель, обороты прыгают.

Слагаемые момента:

- $M_{drive}$ — момент из кривой с учётом газа и ограничителя;

- $M_{friction} = k_f \cdot rpm$ — внутренние потери, $k_f = 0.003$ Н·м на 1 rpm (на 5000 rpm — 15 Н·м);

- $M_{load} = k_l \cdot |v|$ — условная нагрузка от машины, $k_l = 1$ Н·м на 1 м/с. Сцепления мы не моделируем, поэтому нагрузку учитываем таким простым членом.

Потери подобраны так, чтобы в рабочем диапазоне быть **меньше** момента двигателя; иначе двигатель просто не раскрутится.

**Плавный газ.** Педаль не даёт момент мгновенно:

$throttle_{smooth} \to throttle$

c постоянной скоростью $k_t = 5$ 1/с, то есть от нуля до полного газа за 0.2 с. В коде это `Mathf.MoveTowards`.

Интегрируем явным методом Эйлера: $rpm \leftarrow rpm + \frac{d\,rpm}{dt}\Delta t$. Нижнюю границу по-прежнему задают колёса — двигатель не может быть медленнее них:
после шага интегрирования берём $\max(rpm, rpm_{wheel}\cdot i)$ и ограничиваем диапазоном $[rpm_{idle}, rpm_{max}]$.

### Код

Добавьте в `KartEngine` поля:

```C#
        [Header("Inertia & response")]
        [Tooltip("Момент инерции маховика J, кг·м².")]
        [SerializeField] private float _flywheelInertia = 0.2f;
        [Tooltip("Скорость отклика газа, 1/с.")]
        [SerializeField] private float _throttleResponse = 5f;

        [Header("Losses & load")]
        [Tooltip("Внутренние потери, Н·м на 1 rpm.")]
        [SerializeField] private float _engineFrictionCoeff = 0.003f;
        [Tooltip("Нагрузка от машины, Н·м на 1 м/с.")]
        [SerializeField] private float _loadTorqueCoeff = 1f;

        private float _invInertiaFactor;

        public float SmoothedThrottle { get; private set; }
```


`Awake` считает множитель $60/(2\pi J)$ один раз:

```C#
        private void Awake()
        {
            CurrentRpm = _idleRpm;
            _invInertiaFactor = 60f / (2f * Mathf.PI * Mathf.Max(_flywheelInertia, 0.0001f));
        }
```


И новый `Simulate` (пока без ограничителя оборотов):

```C#
        public float Simulate(float throttleInput, float forwardSpeed, float gearRatio, float wheelRadius, float deltaTime)
        {
            float targetThrottle = Mathf.Clamp01(throttleInput);
            SmoothedThrottle = Mathf.MoveTowards(SmoothedThrottle, targetThrottle, _throttleResponse * deltaTime);

            float driveTorque = _torqueCurve.Evaluate(CurrentRpm) * SmoothedThrottle;
            float frictionTorque = _engineFrictionCoeff * CurrentRpm;
            float loadTorque = _loadTorqueCoeff * Mathf.Abs(forwardSpeed);

            float netTorque = driveTorque - frictionTorque - loadTorque;
            CurrentRpm += netTorque * _invInertiaFactor * deltaTime;

            // Сцепления нет: двигатель не может крутиться медленнее колёс.
            float wheelRpm = Mathf.Abs(forwardSpeed) / Mathf.Max(wheelRadius, 0.0001f) * 60f / (2f * Mathf.PI);
            CurrentRpm = Mathf.Clamp(Mathf.Max(CurrentRpm, wheelRpm * gearRatio), _idleRpm, _maxRpm);

            CurrentTorque = driveTorque;
            return CurrentTorque;
        }
```


Подпись метода уже финальная, `KartController` менять не нужно.

> ✅ **Проверь:** нажмите газ с места — обороты поднимаются не сразу, а с задержкой (около 0.2 с на газ плюс разгон маховика). Отпустите газ — обороты опускаются не мгновенно.
Увеличьте `Flywheel Inertia` до 1 — разгон заметно ленивее; уменьшите до 0.05 — обороты рвутся вверх.
Ограничителя оборотов пока нет — его добавим на следующем этапе.

## Этап 4. Ограничитель оборотов

### Физика

В «красной зоне» подача топлива отсекается: момент должен падать до нуля. Введём коэффициент $f_{lim}$:

$f_{lim}(rpm) = \begin{cases} 1, & rpm \le rpm_{lim} \\ \dfrac{rpm_{max} - rpm}{rpm_{max} - rpm_{lim}}, & rpm_{lim} < rpm < rpm_{max} \\ 0, & rpm \ge rpm_{max} \end{cases}$

и эффективный момент

$M = M_{max}(rpm)\cdot \text{throttle}_{smooth}\cdot f_{lim}(rpm).$

Здесь $rpm_{lim} = 7500$, $rpm_{max} = 8000$.

**Почему он ограничивает и скорость.** Обороты не могут быть ниже $rpm_{wheel}\cdot i$ (этап 2), а при $rpm \to rpm_{max}$ момент равен нулю. Значит, картинг не ускоряется, когда колёса раскручивают
двигатель до красной зоны. Предельная скорость —

$v_{max} = \frac{rpm\cdot 2\pi r}{60\, i}, \qquad v(7500) \approx 19.6\ \text{м/с}, \quad v(8000) \approx 20.9\ \text{м/с}.$

Отдельной проверки «если скорость больше — не давать газ» нет. Скорость ограничивает сама физика двигателя.

### Код

Добавьте поле, свойства и метод:

```C#
        [SerializeField] private float _revLimiterRpm = 7500f;   // в блок «RPM settings»

        public float RevLimiterFactor { get; private set; } = 1f;

        private void UpdateRevLimiterFactor()
        {
            if (CurrentRpm <= _revLimiterRpm)
            {
                RevLimiterFactor = 1f;
                return;
            }

            if (CurrentRpm >= _maxRpm)
            {
                RevLimiterFactor = 0f;
                return;
            }

            float t = (CurrentRpm - _revLimiterRpm) / (_maxRpm - _revLimiterRpm);
            RevLimiterFactor = 1f - t;
        }
```


И две правки в `Simulate`: вызвать `UpdateRevLimiterFactor();` сразу после сглаживания газа и учесть коэффициент в моменте:

```C#
            float driveTorque = _torqueCurve.Evaluate(CurrentRpm) * SmoothedThrottle * RevLimiterFactor;
```


### Итоговый `KartEngine`

Так выглядит двигатель целиком. Сверьте со своим кодом: поля, свойства и методы должны совпасть.

```C#
using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Двигатель картинга: кривая момента M(rpm), инерция маховика, плавный газ и ограничитель оборотов.
    /// </summary>
    public sealed class KartEngine : MonoBehaviour
    {
        [Header("RPM settings")]
        [SerializeField] private float _idleRpm = 1000f;
        [SerializeField] private float _maxRpm = 8000f;
        [SerializeField] private float _revLimiterRpm = 7500f;

        [Header("Torque curve")]
        [Tooltip("X = rpm, Y = максимальный момент при полном газе (Н·м).")]
        [SerializeField] private AnimationCurve _torqueCurve = new AnimationCurve(
            new Keyframe(1000f, 25f),
            new Keyframe(3000f, 38f),
            new Keyframe(5000f, 40f),
            new Keyframe(6500f, 35f),
            new Keyframe(8000f, 15f));

        [Header("Inertia & response")]
        [Tooltip("Момент инерции маховика J, кг·м².")]
        [SerializeField] private float _flywheelInertia = 0.2f;
        [Tooltip("Скорость отклика газа, 1/с.")]
        [SerializeField] private float _throttleResponse = 5f;

        [Header("Losses & load")]
        [Tooltip("Внутренние потери, Н·м на 1 rpm.")]
        [SerializeField] private float _engineFrictionCoeff = 0.003f;
        [Tooltip("Нагрузка от машины, Н·м на 1 м/с.")]
        [SerializeField] private float _loadTorqueCoeff = 1f;

        private float _invInertiaFactor;

        public float CurrentRpm { get; private set; }
        public float CurrentTorque { get; private set; }
        public float SmoothedThrottle { get; private set; }
        public float RevLimiterFactor { get; private set; } = 1f;
        public float MaxRpm => _maxRpm;

        private void Awake()
        {
            CurrentRpm = _idleRpm;
            _invInertiaFactor = 60f / (2f * Mathf.PI * Mathf.Max(_flywheelInertia, 0.0001f));
        }

        /// <summary>Один шаг двигателя. Вызывать ровно один раз за FixedUpdate. Возвращает момент на коленвале, Н·м.</summary>
        public float Simulate(float throttleInput, float forwardSpeed, float gearRatio, float wheelRadius, float deltaTime)
        {
            float targetThrottle = Mathf.Clamp01(throttleInput);
            SmoothedThrottle = Mathf.MoveTowards(SmoothedThrottle, targetThrottle, _throttleResponse * deltaTime);

            UpdateRevLimiterFactor();

            float driveTorque = _torqueCurve.Evaluate(CurrentRpm) * SmoothedThrottle * RevLimiterFactor;
            float frictionTorque = _engineFrictionCoeff * CurrentRpm;
            float loadTorque = _loadTorqueCoeff * Mathf.Abs(forwardSpeed);

            float netTorque = driveTorque - frictionTorque - loadTorque;
            CurrentRpm += netTorque * _invInertiaFactor * deltaTime;

            // Сцепления нет: двигатель не может крутиться медленнее колёс.
            float wheelRpm = Mathf.Abs(forwardSpeed) / Mathf.Max(wheelRadius, 0.0001f) * 60f / (2f * Mathf.PI);
            CurrentRpm = Mathf.Clamp(Mathf.Max(CurrentRpm, wheelRpm * gearRatio), _idleRpm, _maxRpm);

            CurrentTorque = driveTorque;
            return CurrentTorque;
        }

        private void UpdateRevLimiterFactor()
        {
            if (CurrentRpm <= _revLimiterRpm)
            {
                RevLimiterFactor = 1f;
                return;
            }

            if (CurrentRpm >= _maxRpm)
            {
                RevLimiterFactor = 0f;
                return;
            }

            float t = (CurrentRpm - _revLimiterRpm) / (_maxRpm - _revLimiterRpm);
            RevLimiterFactor = 1f - t;
        }
    }
}
```


# Ручник, телеметрия, сборка картинга

## Цель

Довести картинг до цельной модели:

1. Ручник на отдельной клавише: задние колёса теряют боковое сцепление, и картинг входит в занос.

2. Телеметрия: скорость, обороты, момент, суммарные силы осей, боковая скорость колёс.

3. Разбор итогового `KartController` целиком — как части складываются в одну модель.

4. (Необязательно) круговая трасса из контрольных точек.

## Ожидаемый результат

Картинг разгоняется по кривой момента, рулится, тормозит, по `Space` уходит в занос; в углу экрана — панель телеметрии из шести параметров. Эта же сцена — основа для приёма задания №4.

## Подготовка сцены

Откройте сцену практики 11. На `Kart` должны быть `Rigidbody`, `Box Collider` без трения, `KartController`, `KartEngine`, четыре точки колёс. В `KartControls.inputactions` уже есть действие
`Handbrake` (`Button`, `Space`, `<Gamepad>/buttonSouth`) — оно создавалось на практике 9. Если нет — добавьте его сейчас.

## Этап 5. Ручник

### Физика

Ручной тормоз блокирует задние колёса. В нашей модели этому соответствуют два изменения, пока клавиша зажата:

5. **Боковая жёсткость задних шин $C_\alpha = 0$.** Задняя ось перестаёт сопротивляться боковому скольжению ($F_y = -C_\alpha v_{lat} = 0$) — корма «плывёт», а передние шины по-прежнему держат.

6. **Сопротивление качению задних колёс вырастает**: $k_{roll} = 40$ Н·с/м вместо 2. Продольная сила $F_x = -k_{roll} v_{long}$ упирается во фрикционный круг — колесо работает как заблокированное.

Передняя ось сцепляется, задняя скользит — картинг разворачивается кормой наружу. Это занос.

### Код

Поля, состояние и свойство:

```C#
        [SerializeField] private InputActionReference _handbrakeActionRef;   // в блок «Input»

        [Header("Handbrake")]
        [SerializeField] private float _handbrakeRollingResistance = 40f;

        private bool _handbrake;
        public bool HandbrakeActive => _handbrake;
```


Действие включаем и выключаем вместе с `Move`:

```C#
        private void OnEnable()
        {
            _moveActionRef.action.Enable();
            _handbrakeActionRef.action.Enable();
        }

        private void OnDisable()
        {
            _moveActionRef.action.Disable();
            _handbrakeActionRef.action.Disable();
        }
```


В `ReadInput` добавьте строку:

```C#
            _handbrake = _handbrakeActionRef.action.IsPressed();
```


А в `FixedUpdate` задние колёса получают другие параметры, пока ручник зажат:

```C#
            float rearStiffness = _handbrake ? 0f : _rearLateralStiffness;
            float rearRolling = _handbrake ? _handbrakeRollingResistance : _rollingResistance;
            ApplyWheelForces(RearLeft, _rearLeftWheel, wheelTorque, brake, rearStiffness, rearRolling);
            ApplyWheelForces(RearRight, _rearRightWheel, wheelTorque, brake, rearStiffness, rearRolling);
```


Назначьте в инспекторе ссылку `Handbrake Action Ref` → `KartControls → Kart/Handbrake`.

> ✅ **Проверь:** разгонитесь, поверните и зажмите `Space`: корма сносится заметно сильнее, чем без ручника (боковая скорость задних колёс $v_{lat}$ растёт). Отпустили — картинг снова стабилизируется.

## Этап 6. Телеметрия

Чтобы понимать, что делает модель, выводим её внутреннее состояние. Достаточно `OnGUI`: он рисует текст в углу экрана без Canvas.

Шесть параметров:

|Параметр|Откуда|
|-|-|
|1. Скорость, м/с и км/ч|`KartController.ForwardSpeed`|
|2. RPM|`KartEngine.CurrentRpm`|
|3. Момент двигателя|`KartController.EngineTorque`|
|4. $F_x$ задней оси|сумма `Wheels[RearLeft].Fx + Wheels[RearRight].Fx`|
|5. $F_y$ передней оси|сумма `Wheels[FrontLeft].Fy + Wheels[FrontRight].Fy`|
|6. $v_{lat}$ каждого колеса|`Wheels[i].VLat`|

Дополнительно показываем состояние ручника и (если подключена трасса) счёт контрольных точек. Обращайте внимание, что телеметрия **читает** состояние, но ничего не меняет в модели.

[Дальше: Задание №2 — дрон сквозь рамки](https://buildin.ai/1216901e-1cfb-4e29-95b9-1dd8fe6e2bc5)

```C#
using UnityEngine;

namespace SimulationCourse
{
    /// <summary>Телеметрия картинга: скорость, rpm, момент, Fx задней оси, Fy передней оси, v_lat колёс.</summary>
    public sealed class KartTelemetry : MonoBehaviour
    {
        [SerializeField] private KartController _kart;
        [SerializeField] private GateCourse _course;

        private void OnGUI()
        {
            WheelState[] w = _kart.Wheels;
            float rearFx = w[KartController.RearLeft].Fx + w[KartController.RearRight].Fx;
            float frontFy = w[KartController.FrontLeft].Fy + w[KartController.FrontRight].Fy;
            float speed = _kart.ForwardSpeed;
            KartEngine engine = _kart.Engine;

            string course = _course != null
                ? $"\nКонтрольные точки: {_course.Passed}/{_course.Total}   Время: {_course.Elapsed:0.0} с" +
                  (_course.Finished ? "   <b>КРУГ ПРОЙДЕН</b>" : "")
                : "";

            HudDrawer.Draw(
                $"Скорость: {speed:0.0} м/с ({speed * 3.6f:0} км/ч)\n" +
                $"RPM: {engine.CurrentRpm:0} / {engine.MaxRpm:0}   Момент: {_kart.EngineTorque:0} Н·м\n" +
                $"Fx задней оси: {rearFx:0} Н   Fy передней оси: {frontFy:0} Н\n" +
                $"v_lat колёс (FL FR RL RR): {w[0].VLat:0.0}  {w[1].VLat:0.0}  {w[2].VLat:0.0}  {w[3].VLat:0.0} м/с\n" +
                $"Ручник: {(_kart.HandbrakeActive ? "<b>ВКЛ</b>" : "выкл")}" + course);
        }
    }
}
```


> ✅ **Проверь:** при газе растут `RPM`, момент и $F_x$ задней оси; на повороте `Fy` передней оси и $v_{lat}$ меняют знак; ручник показывает «ВКЛ» и боковые скорости задних колёс растут.

## Итоговый `KartController`

Ниже — картинг целиком. Сверьте его со своим: имена должны совпасть, потому что сцена, телеметрия и проверки на приёме опираются на эти поля и свойства.

```C#
using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    /// <summary>Состояние шины за последний физический шаг (для телеметрии).</summary>
    public struct WheelState
    {
        public float VLong;
        public float VLat;
        public float Fx;
        public float Fy;
    }

    /// <summary>
    /// Шасси картинга: вес по осям, руль, силы шин с фрикционным кругом, ручник.
    /// Колёса — четыре точки; опорную реакцию держит коллайдер корпуса без трения.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class KartController : MonoBehaviour
    {
        public const int FrontLeft = 0;
        public const int FrontRight = 1;
        public const int RearLeft = 2;
        public const int RearRight = 3;

        [Header("Physics")]
        [SerializeField] private float _gravity = 9.81f;

        [Header("Wheel attachment points")]
        [SerializeField] private Transform _frontLeftWheel;
        [SerializeField] private Transform _frontRightWheel;
        [SerializeField] private Transform _rearLeftWheel;
        [SerializeField] private Transform _rearRightWheel;

        [Tooltip("Низкий центр масс не даёт картингу переворачиваться в поворотах.")]
        [SerializeField] private Vector3 _centerOfMass = new Vector3(0f, 0.15f, 0f);

        [Header("Weight distribution")]
        [Range(0f, 1f)]
        [SerializeField] private float _frontAxleShare = 0.45f;

        [Header("Steering")]
        [SerializeField] private float _maxSteerAngle = 30f;

        [Header("Input (New Input System)")]
        [SerializeField] private InputActionReference _moveActionRef;
        [SerializeField] private InputActionReference _handbrakeActionRef;

        [Header("Engine & drivetrain")]
        [SerializeField] private KartEngine _engine;
        [SerializeField] private float _gearRatio = 12f;
        [SerializeField] private float _drivetrainEfficiency = 0.9f;
        [SerializeField] private float _wheelRadius = 0.3f;

        [Header("Tyres")]
        [SerializeField] private float _frictionCoefficient = 1.0f;     // μ
        [SerializeField] private float _frontLateralStiffness = 400f;   // Cα, Н·с/м
        [SerializeField] private float _rearLateralStiffness = 500f;
        [SerializeField] private float _rollingResistance = 2f;          // Н·с/м на колесо
        [SerializeField] private float _brakeForce = 500f;               // Н на колесо

        [Header("Handbrake")]
        [SerializeField] private float _handbrakeRollingResistance = 40f;

        private Rigidbody _rb;
        private Quaternion _frontLeftInitialLocalRot;
        private Quaternion _frontRightInitialLocalRot;
        private readonly float[] _normalForce = new float[4];
        private readonly WheelState[] _wheels = new WheelState[4];

        private float _throttleInput;   // -1..1
        private float _steerInput;      // -1..1
        private bool _handbrake;

        public WheelState[] Wheels => _wheels;
        public float ForwardSpeed { get; private set; }
        public float EngineTorque { get; private set; }
        public bool HandbrakeActive => _handbrake;
        public KartEngine Engine => _engine;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.centerOfMass = _centerOfMass;
            _frontLeftInitialLocalRot = _frontLeftWheel.localRotation;
            _frontRightInitialLocalRot = _frontRightWheel.localRotation;
            ComputeStaticWheelLoads();
        }

        private void OnEnable()
        {
            _moveActionRef.action.Enable();
            _handbrakeActionRef.action.Enable();
        }

        private void OnDisable()
        {
            _moveActionRef.action.Disable();
            _handbrakeActionRef.action.Disable();
        }

        private void Update()
        {
            ReadInput();
            RotateFrontWheels();
        }

        private void FixedUpdate()
        {
            ForwardSpeed = Vector3.Dot(_rb.linearVelocity, transform.forward);
            EngineTorque = _engine.Simulate(Mathf.Max(0f, _throttleInput), ForwardSpeed, _gearRatio, _wheelRadius, Time.fixedDeltaTime);

            // Момент на одно ведущее колесо (два задних).
            float wheelTorque = EngineTorque * _gearRatio * _drivetrainEfficiency * 0.5f;
            float brake = Mathf.Max(0f, -_throttleInput);

            ApplyWheelForces(FrontLeft, _frontLeftWheel, 0f, brake, _frontLateralStiffness, _rollingResistance);
            ApplyWheelForces(FrontRight, _frontRightWheel, 0f, brake, _frontLateralStiffness, _rollingResistance);

            float rearStiffness = _handbrake ? 0f : _rearLateralStiffness;
            float rearRolling = _handbrake ? _handbrakeRollingResistance : _rollingResistance;
            ApplyWheelForces(RearLeft, _rearLeftWheel, wheelTorque, brake, rearStiffness, rearRolling);
            ApplyWheelForces(RearRight, _rearRightWheel, wheelTorque, brake, rearStiffness, rearRolling);
        }

        private void ComputeStaticWheelLoads()
        {
            float totalWeight = _rb.mass * _gravity;
            float frontWeight = totalWeight * _frontAxleShare;
            float rearWeight = totalWeight * (1f - _frontAxleShare);

            _normalForce[FrontLeft] = frontWeight * 0.5f;
            _normalForce[FrontRight] = frontWeight * 0.5f;
            _normalForce[RearLeft] = rearWeight * 0.5f;
            _normalForce[RearRight] = rearWeight * 0.5f;
        }

        private void ReadInput()
        {
            Vector2 move = _moveActionRef.action.ReadValue<Vector2>();
            _steerInput = Mathf.Clamp(move.x, -1f, 1f);
            _throttleInput = Mathf.Clamp(move.y, -1f, 1f);
            _handbrake = _handbrakeActionRef.action.IsPressed();
        }

        private void RotateFrontWheels()
        {
            Quaternion steer = Quaternion.Euler(0f, _maxSteerAngle * _steerInput, 0f);
            _frontLeftWheel.localRotation = _frontLeftInitialLocalRot * steer;
            _frontRightWheel.localRotation = _frontRightInitialLocalRot * steer;
        }

        private void ApplyWheelForces(int index, Transform wheel, float driveTorque, float brake,
            float lateralStiffness, float rollingResistance)
        {
            Vector3 position = wheel.position;
            Vector3 velocity = _rb.GetPointVelocity(position);

            float vLong = Vector3.Dot(velocity, wheel.forward);
            float vLat = Vector3.Dot(velocity, wheel.right);

            float fx = driveTorque / _wheelRadius;                       // тяга двигателя
            fx += -rollingResistance * vLong;                            // сопротивление качению
            fx += -Mathf.Clamp(vLong, -1f, 1f) * _brakeForce * brake;    // тормоз
            float fy = -lateralStiffness * vLat;                         // боковая сила шины

            // Фрикционный круг: √(Fx² + Fy²) ≤ μ·N
            Vector2 force = Vector2.ClampMagnitude(new Vector2(fx, fy), _frictionCoefficient * _normalForce[index]);

            _rb.AddForceAtPosition(wheel.forward * force.x + wheel.right * force.y, position, ForceMode.Force);
            _wheels[index] = new WheelState { VLong = vLong, VLat = vLat, Fx = force.x, Fy = force.y };
        }
    }
}
```


### Разбор по блокам

|Блок|Что делает|
|-|-|
|`Awake`|Берёт `Rigidbody`, задаёт низкий центр масс, запоминает поворот передних колёс, считает статические нормальные силы|
|`OnEnable` / `OnDisable`|Включает и выключает действия `Move` и `Handbrake`|Практика 9, 12|
|`Update` → `ReadInput`, `RotateFrontWheels`|Ввод и визуальный поворот передних колёс — в `Update`, потому что это кадровая, а не физическая часть|
|`FixedUpdate`|Один раз за физический шаг: скорость вдоль корпуса → **один** вызов `_engine.Simulate` → момент на ведущее колесо → газ/тормоз → параметры задних колёс (ручник) → четыре вызова `ApplyWheelForces`|
|`ComputeStaticWheelLoads`|Вес по осям: $N = mg\cdot s/2$ на каждое колесо|
|`ApplyWheelForces`|Скорость точки колеса → $v_{long}, v_{lat}$ → тяга, сопротивление качению, тормоз, боковая сила → фрикционный круг → сила в точке колеса|
|`WheelState`, `Wheels`|Копия сил и скоростей последнего шага для телеметрии|

Три решения стоит запомнить, они определяют поведение всей модели:

1. **Колёса — точки, опора — коллайдер без трения.** Коллайдер корпуса держит картинг на земле, а всё сцепление создаёт шина по формулам.

2. **Один вызов `Simulate` на шаг.** Двигатель — одно устройство, а не по одному на колесо.

3. **Обороты привязаны к скорости колёс.** Это даёт потолок скорости и «ощущение» передачи без коробки передач и сцепления.


