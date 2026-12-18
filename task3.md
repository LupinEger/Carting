# Задание №3: самолёт «Кукурузник»

## Что нужно сделать (обязательно)

Соберите в Unity цельный самолёт из модулей. Принцип модели: аэродинамические силы считаются **по скорости точки поверхности**; управление **аэродинамическое** (руль меняет угол атаки поверхности, а не прикладывает момент); подъёмная сила перпендикулярна потоку.

### 1. Тело самолёта

`Rigidbody`: масса 300–600 кг (в практике — 500), `Linear Damping` и `Angular Damping` в пределах 0.02–0.2, `Interpolation` = Interpolate, `Collision Detection` = Continuous Dynamic. Центр масс и тензор инерции задайте в коде (`Awake`) явно. Фюзеляж и колёса с коллайдерами, колёса и земля — с материалом с малым трением (самолёт должен разгоняться по земле).

### 2. Модули

Отдельные компоненты, а не один «скрипт на всё»:

- **`PlaneController`** — читает Input System и раздаёт сигналы остальным;

- **`AeroSurface`** — аэродинамическая поверхность (крыло, стабилизатор, киль); минимум четыре экземпляра: левое крыло, правое крыло, горизонтальный стабилизатор, киль;

- **`PlaneEngine`** — тяга;

- **`PlaneHud`** — телеметрия.

Каждая поверхность: площадь, наклон кривой $C_L$, угол нулевой подъёмной силы, сопротивление; силы прикладываются в точке поверхности (`AddForceAtPosition`) в `FixedUpdate`.

Формулы:

$L=\tfrac12\rho V^2 S\,C_L(\alpha),\qquad D=\tfrac12\rho V^2 S\,C_D(\alpha),\qquad \rho = 1{,}225$

Подъёмная сила направлена перпендикулярно потоку, сопротивление — против потока.

### 3. Реалистичный срыв

При большом угле атаки (после ~15° от угла нулевой подъёмной силы) $C_L$ должен **падать**, а сопротивление — расти. При слишком малой скорости самолёт обязан свалиться, а при штурвале от себя и добавлении газа — выйти из срыва.

### 4. Управление: Action Map «Plane»

`.inputactions` с картой **Plane**, действия Pitch, Roll, Yaw, Throttle (тип Value / Axis; клавиши ваши, в практике W/S, A/D, Q/E, Ctrl/Shift; плюс геймпад по желанию):

- Pitch → горизонтальный стабилизатор (руль высоты);

- Roll → разница подъёмной силы на крыльях;

- Yaw → киль;

- Throttle → тяга двигателя (газ как положение рычага).

### 5. Двигатель

Максимальная тяга 2–5 кН, плавный отклик на газ, тяга падает с ростом скорости. Прикладывается вдоль носа самолёта.

### 6. Телеметрия (HUD)

Минимум 6 параметров:

1. скорость, м/с и км/ч;

2. угол атаки;

3. тяга двигателя, кН;

4. вертикальная скорость, м/с;

5. крен / тангаж / курс, градусы;

6. перегрузка, g.

Желательно также индикатор срыва и положение газа. Формат вывода — на выбор: `OnGUI`, uGUI + TextMeshPro или UI Toolkit.

### 7. Сцена

Земля с трассой (взлётная полоса), самолёт на старте, камера, следующая за самолётом.

# # Самолёт: крылья, стабилизатор, киль (AeroSurface)

## Подготовка сцены

Нужны: `AeroMath.cs` из занятия 6 в `Runtime/Plane/`; новая сцена `03-Plane`.

1. Создайте большую плоскость земли — куб `Ground`, позиция $(0, -0.5, 0)$, масштаб $(6000, 1, 6000)$ (верхняя грань на высоте 0).

2. Создайте **скользкий материал**: *Assets → Create → Physics Material*, назовите `Slippery`: Static Friction `0.02`, Dynamic Friction `0.03`, Friction Combine = **Minimum**, Bounciness `0`. Назначьте его коллайдеру земли. Зачем: колёса должны катиться, а не тормозить трением; тормоза и сцепление шин будем моделировать в картинге, а самолёту на разбеге нужен только «чистый» разгон. `Minimum` берёт меньшее из двух трений, поэтому материал нужен и у земли, и у колёс.

3. По желанию: узкий тёмный куб `Runway` (30 × 0.05 × 800 м, позиция $(0, 0.02, 380)$) без коллайдера как разметка полосы.

---

## Этап 1. Тело самолёта

Создайте пустой объект `Plane`, позиция $(0, 1.4, 0)$. Добавьте `Rigidbody`:

|Параметр|Значение|Почему|
|-|-|-|
|Mass|500|лёгкий учебный самолёт|
|Linear Damping|0.02|небольшой «фоновый» вязкий тормоз|
|Angular Damping|0.2|сглаживает вращения|
|Interpolation|Interpolate|плавная картинка на высокой частоте кадров|
|Collision Detection|Continuous Dynamic|на 50 м/с за шаг физики самолёт проходит 1 м — иначе он пролетит сквозь землю|

Дочерние объекты `Plane`:

- `Fuselage` — куб, позиция $(0,0,0)$, масштаб $(1.1,\;1.1,\;4.5)$, коллайдер оставьте, материал `Slippery`;

- `TailBoom` — куб, позиция $(0,\,0.1,\,-3.6)$, масштаб $(0.35,\,0.35,\,3.5)$, **коллайдер удалите** (только вид);

- три колеса — шары, масштаб $(0.7,0.7,0.7)$, коллайдер оставьте, материал `Slippery`, позиции: $(0,\,-1,\,1.8)$ (носовое), $(-1.2,\,-1,\,-0.4)$ и $(1.2,\,-1,\,-0.4)$ (основные);

- визуальные (без коллайдеров): `WingVisual` — куб $(0,\,0.45,\,0)$, масштаб $(10,\,0.08,\,1.6)$; `TailplaneVisual` — $(0,\,0.1,\,-5.4)$, масштаб $(3.2,\,0.05,\,1)$; `FinVisual` — $(0,\,0.8,\,-5.4)$, масштаб $(0.05,\,1.4,\,1)$.

Ось $z$ объекта `Plane` смотрит вперёд, ось $x$ — вправо, $y$ — вверх. **Следите, чтобы у визуальных кусков не было коллайдеров** (удалите `BoxCollider` у куба-примитива): иначе они станут частью физики самолёта.

✅ Проверь: нажмите Play — самолёт падает на колёса (высота 1.4 м: низ шаров на 5 см над землёй) и стоит. Лёгкий толчок ему не нужен, трения почти нет, поэтому не удивляйтесь, если на ровной земле он слегка «ползёт».

## Этап 2. Компонент `AeroSurface`: только подъёмная сила

Сила, которую создаёт поверхность, зависит от того, как **эта точка** движется относительно воздуха. Для твёрдого тела у разных точек разная скорость: если самолёт вращается, хвост движется иначе, чем центр. Unity даёт скорость точки: `Rigidbody.GetPointVelocity(worldPoint)`. Именно на этом держится вся устойчивость: хвостовая поверхность при повороте носа вверх «видит» поток снизу и сама создаёт восстанавливающую силу. Демпфирование вращения получается автоматически, отдельной формулой его писать не нужно.

Оси поверхности: `forward` — хорда, `right` — размах, `up` — нормаль профиля.

На этом этапе — только подъёмная сила, без сопротивления и срыва:

```C#
using UnityEngine;

namespace SimulationCourse
{
    public sealed class AeroSurface : MonoBehaviour
    {
        [SerializeField] private Rigidbody _body;

        [Header("Геометрия")]
        [SerializeField, Min(0f)] private float _area = 8f; // S, м²

        [Header("Профиль")]
        [SerializeField] private float _liftSlope = 5f;      // dCL/dα, 1/рад
        [SerializeField] private float _zeroLiftAoa = -3f;   // °, α при CL = 0

        private void FixedUpdate()
        {
            Vector3 position = transform.position;
            Vector3 velocity = _body.GetPointVelocity(position);
            float speed = velocity.magnitude;
            if (speed < 0.5f) return;

            Vector3 flowDir = velocity / speed;
            Vector3 liftAxis = Vector3.Cross(flowDir, transform.right);
            if (liftAxis.sqrMagnitude < 1e-6f) return;
            liftAxis.Normalize();

            float aoa = AeroMath.AngleOfAttack(transform.InverseTransformDirection(velocity));
            float alpha = aoa - _zeroLiftAoa * Mathf.Deg2Rad;

            float cl = _liftSlope * alpha;
            float qS = AeroMath.DynamicPressure(speed) * _area;
            _body.AddForceAtPosition(liftAxis * (qS * cl), position, ForceMode.Force);
        }
    }
}
```


Построчно:

- `speed < 0.5f` — при нулевой скорости направление потока не определено, силу не считаем.

- `flowDir` — направление, в котором точка движется. Это **направление скорости**, а не потока воздуха; сила сопротивления будет направлена против него.

- `Cross(flowDir, transform.right)` — вектор, перпендикулярный и потоку, и размаху: это направление подъёмной силы. Для горизонтального крыла, летящего вперёд ($\text{flowDir}=+z$, $\text{right}=+x$): $z\times x = +y$ — вверх. Если нос поднят, `flowDir` наклоняется относительно крыла, и подъёмная сила наклоняется вместе с ним.

- `_zeroLiftAoa` в градусах, поэтому переводим в радианы при вычитании.

- `ForceMode.Force` — сила в ньютонах, интегрируется за шаг физики; считать нужно именно в `FixedUpdate`.

## Этап 3. Крылья и оперение: числа

Создайте пустые дочерние объекты `Plane` с компонентом `AeroSurface`. Назначьте у каждого `Body` = `Plane`.

|Объект|Позиция|Поворот|Площадь S, м²|Наклон CL, 1/рад|Угол нулевой подъёмной силы|
|-|-|-|-|-|-|
|`WingLeft`|$(-2.5,\,0,\,0)$|$(0,0,-4°)$|8|5|−3°|
|`WingRight`|$(2.5,\,0,\,0)$|$(0,0,4°)$|8|5|−3°|
|`HorizontalTail`|$(0,\,0,\,-5.5)$|$(0,0,0)$|3|4.5|0°|
|`VerticalTail`|$(0,\,1,\,-5.5)$|`LookRotation(forward, left)` (см. ниже)|1.5|4|0°|

Площадь крыльев в сумме 16 м². Точки приложения — позиции этих объектов: сила приложена на половине размаха каждого крыла и на хвосте.

### V-образность крыльев ±4°

Правое крыло повёрнуто вокруг $z$ на $+4°$ (его правый конец приподнят), левое на $-4°$ (левый конец тоже приподнят). Получается V-образное крыло — **поперечное V**. Если самолёт кренится, скажем, вправо, правое крыло получает больше угла атаки по сравнению с левым и добавляет подъёмной силы — самолёт сам выравнивается. Это эффект устойчивости по крену.

### Ориентация киля

В `Inspector` поворот киля (в градусах) подобрать неудобно, поэтому в сборке сцены его задают так:

```C#
Quaternion.LookRotation(Vector3.forward, Vector3.left)
```


`LookRotation(forward, up)`: ось $z$ поверхности смотрит вперёд (хорда — по полёту), а **ось $y$ — влево**. Ось размаха $x = y\times z$ получается направленной **вверх**. То есть киль — это такая же поверхность, как стабилизатор, но повёрнутая на 90°: её размах вертикален, нормаль профиля смотрит вбок. Тогда формулы без единого изменения дают боковую силу: при угле атаки (скольжении носа вбок) киль создаёт силу, возвращающую нос по потоку. Угол по оси $z$ для киля равен $\pm90°$ (проверьте в инспекторе: объект повёрнут как $(0,\,0,\,90°)$).

✅ Проверь: выделите `VerticalTail` — синяя ось (Z) смотрит вперёд, зелёная (Y, «up» поверхности) влево, красная (X) вверх.

## Этап 4. Центр масс и инерция

В Unity центр масс и тензор инерции вычисляются из коллайдеров, а не из вашей схемы. Для самолёта нам нужны постоянные, предсказуемые значения, и они **не сериализуются в инспекторе**, поэтому задаются кодом, в `Awake`:

```C#
_body.centerOfMass = Vector3.zero;
_body.inertiaTensor = new Vector3(2000f, 2500f, 1500f);
_body.inertiaTensorRotation = Quaternion.identity;
```


Смысл: центр масс в начале координат самолёта — между крыльями и ближе к носу, чем хвост; все аэродинамические силы приложены вокруг него. Моменты инерции — сопротивление раскрутке вокруг осей: тангаж ($X$) 2000, рыскание ($Y$) 2500, крен ($Z$) 1500 кг·м². Чем больше число, тем «ленивее» самолёт по этой оси.

Пока управляющего скрипта нет, поместите эти три строки во временный компонент `PlaneController` (на занятии 8 он будет расширен):

```C#
using UnityEngine;

namespace SimulationCourse
{
    public sealed class PlaneController : MonoBehaviour
    {
        [SerializeField] private Rigidbody _body;
        [SerializeField] private Vector3 _centerOfMass = Vector3.zero;
        [SerializeField] private Vector3 _inertiaTensor = new Vector3(2000f, 2500f, 1500f);

        private void Awake()
        {
            _body.centerOfMass = _centerOfMass;
            _body.inertiaTensor = _inertiaTensor;
            _body.inertiaTensorRotation = Quaternion.identity;
        }
    }
}
```


На этом этапе — временная версия без ввода и рулей; итоговый `PlaneController` будет дан на занятии 8.

Если забыть инерцию, Unity посчитает тензор по формам коллайдеров (у нас — куб фюзеляжа и три шарика), и самолёт получит совсем другие, обычно слишком малые моменты: он «дёрганый» и легко кувыркается.

## Этап 5. Проверка: устойчивый полёт

Нажмите Play и задайте телу `Plane` в инспекторе (в рантайме через отладочный скрипт или в `Start`):

```C#
transform.position = new Vector3(0, 300f, 0);
_body.linearVelocity = Vector3.forward * 45f;
```


Самолёт должен лететь прямо, без кувырков и крена. Тяги нет, поэтому он медленно теряет скорость и снижается (планирует).

### Откуда 44 м/с

Горизонтальный полёт: подъёмная сила равна весу, $L=W$.

$W = mg = 500\cdot9{,}81 = 4905\ \text{Н}$

Крылья стоят так, что в «ровном» положении хорда смотрит вдоль потока ($\text{AoA}=0°$), а нулевая подъёмная сила достигается при $-3°$, поэтому $\alpha = 0° - (-3°) = 3° = 0{,}0524$ рад и

$C_L = k\alpha = 5\cdot0{,}0524 = 0{,}262$

Суммарная площадь крыльев $S = 16$ м². Тогда

$L = \tfrac12\rho V^2 S\,C_L = 0{,}5\cdot1{,}225\cdot V^2\cdot16\cdot0{,}262 = 2{,}57\,V^2$

Приравниваем $2{,}57\,V^2 = 4905$:

$V^2 = \frac{4905}{2{,}57} \approx 1910,\qquad V \approx 44\ \text{м/с} \approx 158\ \text{км/ч}$

Это **триммированная скорость**: на ней самолёт летит ровно, пока хорда крыла смотрит по потоку. Быстрее — крыло несёт больше веса, самолёт стремится набирать высоту (нос поднимается); медленнее — проседает. Подъёмную силу оперения мы не учитывали: на этой скорости стабилизатор стоит с $\alpha=0$ и нагрузки почти не несёт.

### Скорость срыва

Максимум подъёмной силы — на критическом угле: $C_{L\max}=5\cdot0{,}262=1{,}31$ (при $\alpha=15°$, то есть AoA крыла около 12°). Минимальная скорость горизонтального полёта:

$V_{stall} = \sqrt{\frac{W}{\tfrac12\rho S\,C_{L\max}}} = \sqrt{\frac{4905}{0{,}6125\cdot16\cdot1{,}31}} = \sqrt{382}\approx 19{,}6\ \text{м/с}$

Это около 70 км/ч. Ниже неё самолёт не может держаться в воздухе, как бы вы ни тянули штурвал.

## Роль хвоста: «стрела флюгера»

Флюгер — стрелка на оси: ветер давит на хвостовое оперение сильнее, чем на нос, и поворачивает стрелку носом против ветра. У самолёта то же:

- **Горизонтальный стабилизатор** далеко позади центра масс. Допустим, нос случайно поднялся: хвост опустился и получил скорость вниз → поток подходит к нему снизу, угол атаки стабилизатора растёт → он создаёт подъёмную силу вверх → поднимает хвост и опускает нос. Самолёт выравнивается сам. Чем длиннее плечо хвоста и больше его площадь, тем сильнее эта «пружина».

- **Киль** делает то же для рыскания: при повороте носа вбок поток бьёт в киль под углом, и боковая сила возвращает самолёт «носом в поток».

- **Скорость точки** (`GetPointVelocity`) даёт и **демпфирование**: хвост, двигаясь при вращении, «гасит» вращение сам, без отдельного члена в уравнениях.

Проверьте на опыте: в Play-режиме сместите нос самолёта на 10° вверх (повернув объект) и отпустите — через несколько секунд колебания затухают.

## Итоговый код: `AeroSurface.cs`

К этапной версии выше добавились: сопротивление (`_cd0`, `_inducedFactor`), срыв потока (`_stallAoa`, `StallDepth`), рули (`_controlAuthority`, `Deflection`). Новые поля читайте как инструкцию для следующего занятия: на этом занятии `Deflection` остаётся нулём.

- **Сопротивление**: к подъёмной силе добавляется вторая сила `-flowDir * (qS * cd)`, коэффициент — `AeroMath.DragCoefficient`.

- **Срыв**: `LiftCoefficient` теперь возвращает `stallDepth`, он сохраняется в публичное свойство `StallDepth` (его прочтёт HUD) и передаётся в расчёт сопротивления.

- **Руль**: эффективный угол атаки — $\alpha = \text{aoa} + \text{отклонение}\cdot\text{authority} - \alpha_0$. Руль не прикладывает момент, а лишь «поворачивает» профиль в расчёте.

```C#
using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Аэродинамическая поверхность: крыло, стабилизатор или киль. Сила считается по скорости
    /// <b>самой точки</b> поверхности (с учётом вращения корпуса) и прикладывается в этой точке.
    /// Оси: forward — хорда, right — размах, up — нормаль профиля.
    /// </summary>
    public sealed class AeroSurface : MonoBehaviour
    {
        [SerializeField] private Rigidbody _body;

        [Header("Геометрия")]
        [SerializeField, Min(0f)] private float _area = 8f; // S, м²

        [Header("Профиль")]
        [SerializeField] private float _liftSlope = 5f;      // dCL/dα, 1/рад
        [SerializeField] private float _zeroLiftAoa = -3f;   // °, α при CL = 0
        [SerializeField] private float _stallAoa = 15f;      // ° от нулевой подъёмной силы
        [SerializeField] private float _cd0 = 0.03f;
        [SerializeField] private float _inducedFactor = 0.06f;

        [Header("Рули")]
        [Tooltip("На сколько градусов эквивалентно меняется угол атаки при отклонении руля на 1.")]
        [SerializeField] private float _controlAuthority;

        private float _deflection;

        public float Deflection
        {
            get => _deflection;
            set => _deflection = Mathf.Clamp(value, -1f, 1f);
        }

        public float StallDepth { get; private set; }

        private void FixedUpdate()
        {
            Vector3 position = transform.position;
            Vector3 velocity = _body.GetPointVelocity(position);
            float speed = velocity.magnitude;
            if (speed < 0.5f) return;

            Vector3 flowDir = velocity / speed;
            Vector3 liftAxis = Vector3.Cross(flowDir, transform.right);
            if (liftAxis.sqrMagnitude < 1e-6f) return;
            liftAxis.Normalize();

            float aoa = AeroMath.AngleOfAttack(transform.InverseTransformDirection(velocity));
            float alpha = aoa + _deflection * _controlAuthority * Mathf.Deg2Rad - _zeroLiftAoa * Mathf.Deg2Rad;

            float cl = AeroMath.LiftCoefficient(alpha, _liftSlope, _stallAoa * Mathf.Deg2Rad, out float stallDepth);
            float cd = AeroMath.DragCoefficient(_cd0, _inducedFactor, cl, alpha, stallDepth);
            StallDepth = stallDepth;

            float qS = AeroMath.DynamicPressure(speed) * _area;
            Vector3 force = liftAxis * (qS * cl) - flowDir * (qS * cd);
            _body.AddForceAtPosition(force, position, ForceMode.Force);
        }
    }
}
```


Настройки поверхностей в сцене — по таблице этапа 3, плюс `Cd0` и авторитет рулей:

|Объект|`Cd0`|`Control Authority`, °|
|-|-|-|
|`WingLeft`, `WingRight`|0.03|2.5|
|`HorizontalTail`|0.02|8|
|`VerticalTail`|0.02|10|

`Induced Factor` (0.06) и `Stall Aoa` (15°) оставьте по умолчанию.

# Самолёт: двигатель, управление, HUD

## Ожидаемый результат

- Самолёт разгоняется по полосе, отрывается от земли примерно на 30–35 м/с и набирает высоту.

- Клавиши W/S, A/D, Q/E поворачивают самолёт по тангажу, крену и рысканию; Shift/Ctrl меняют газ.

- На экране — скорость (м/с и км/ч), угол атаки, тяга, вертикальная скорость, крен/тангаж/курс, перегрузка, газ, индикатор «СВАЛИВАНИЕ».

- При слишком крутом наборе самолёт сваливается и выходит из срыва, если отдать штурвал от себя.

## Подготовка сцены

[Дальше: Задание №2 — дрон сквозь рамки](https://buildin.ai/1216901e-1cfb-4e29-95b9-1dd8fe6e2bc5)

---

## Этап 1. Двигатель

### Физика

Винт тянет вперёд, а с ростом скорости самолёта тяга падает: лопасти всё меньше «зацепляют» воздух.

$T = T_{max}\cdot \text{газ}\cdot\left(1-\frac{v}{v_0}\right),\qquad 0 \le v \le v_0$

- $T_{max}=3500$ Н — тяга на месте при полном газе;

- $v_0=80$ м/с — скорость, при которой тяга пропадает (на ней самолёт уже не разгоняется);

- $v$ — скорость **вдоль носа** (`Dot(linearVelocity, forward)`), не меньше нуля, иначе при откате назад тяга «вырастет».

Газ — желаемая величина; сама тяга меняется **плавно**: газ сначала сглаживается и лишь затем подставляется в формулу. Иначе тяга прыгает мгновенно и самолёт дёргается.

Оценка: при газе 100% на скорости 44 м/с тяга $T=3500\cdot(1-44/80)=1575$ Н — в 2,5 раза больше сопротивления из занятия 7 (645 Н). Запас есть, самолёт разгоняется и набирает высоту.

### Код

Итоговый файл целиком; сила прикладывается в позиции двигателя вдоль `forward` (двигатель — пустой объект в носу).

```C#
using UnityEngine;

namespace SimulationCourse
{
    /// <summary>Пропеллерный двигатель: тяга вдоль forward, плавный отклик газа, спад тяги со скоростью.</summary>
    public sealed class PlaneEngine : MonoBehaviour
    {
        [SerializeField] private Rigidbody _body;
        [SerializeField, Min(0f)] private float _maxThrust = 3500f;       // Н
        [SerializeField, Min(1f)] private float _zeroThrustSpeed = 80f;   // м/с, при такой скорости тяга исчезает
        [SerializeField, Min(0f)] private float _response = 2f;           // 1/с

        private float _smoothedThrottle;

        /// <summary>Заданный газ 0..1.</summary>
        public float Throttle { get; set; }

        /// <summary>Текущая тяга, Н.</summary>
        public float Thrust { get; private set; }

        private void FixedUpdate()
        {
            _smoothedThrottle = Mathf.MoveTowards(_smoothedThrottle, Mathf.Clamp01(Throttle), _response * Time.fixedDeltaTime);

            float forwardSpeed = Mathf.Max(0f, Vector3.Dot(_body.linearVelocity, transform.forward));
            Thrust = _maxThrust * _smoothedThrottle * Mathf.Clamp01(1f - forwardSpeed / _zeroThrustSpeed);
            _body.AddForceAtPosition(transform.forward * Thrust, transform.position, ForceMode.Force);
        }
    }
}
```


В сцене: создайте дочерний пустой объект `Engine` в $(0,\,0,\,2.2)$, добавьте `PlaneEngine`, в поле `Body` перетащите `Plane`. Параметры: `Max Thrust` 3500, `Zero Thrust Speed` 80, `Response` 2.

`Mathf.MoveTowards(smoothed, target, response * dt)` — сглаживание линейной скоростью: от 0 до 100% за $1/\text{response}$ = 0,5 с.

✅ Проверь: пока управления нет, проверьте двигатель так — временно поставьте в Play-режиме значение `Throttle` через инспектор отладки или строку `GetComponentInChildren<PlaneEngine>().Throttle = 1f;` в `Start`. Самолёт разгоняется по земле вперёд, и `Thrust` в инспекторе постепенно падает с ростом скорости (от 3,5 кН на месте).

## Этап 2. Ввод: Action Map «Plane»

Управление читаем через **Input System** и **ассет действий**, а не напрямую с клавиатуры.

1. *Assets → Create → Input Actions*, назовите `PlaneControls`.

2. Откройте редактор ассета. Слева в *Action Maps* добавьте карту **Plane**.

3. Добавьте четыре действия. У каждого: *Action Type* = **Value**, *Control Type* = **Axis**.

|Действие|Привязка (клавиатура)|Привязка (геймпад)|
|-|-|-|
|`Pitch`|1D Axis Composite: Negative = **W**, Positive = **S**|`Right Stick/Y`, процессор **Invert**|
|`Roll`|Negative = **A**, Positive = **D**|`Right Stick/X`|
|`Yaw`|Negative = **Q**, Positive = **E**|`Left Stick/X`|
|`Throttle`|Negative = **Left Ctrl**, Positive = **Left Shift**|`Right Trigger`|

Как добавить композитную привязку: у действия нажмите «+» → **Add Positive/Negative Binding** (в списке это *1D Axis*), затем выберите *Negative* и *Positive* и нажмите **Listen** для клавиши. Нажмите **Save Asset**.

Почему такие знаки: **Pitch +1 — штурвал на себя, нос вверх.** Для самолёта «на себя» — это назад по стику (отрицательный $y$ геймпада), поэтому у стика стоит `Invert`. С клавиатуры S (положительная) — «на себя», W — «от себя».

### Ссылки на действия

Скрипту нужны ссылки на конкретные действия. Тип поля — `InputActionReference`. В инспекторе на поле нажмите кружок выбора и выберите нужный пункт `PlaneControls/Plane/Pitch` (и так для остальных).

✅ Проверь: в `PlaneController` (после следующего этапа) во всех четырёх полях выбраны действия. Если поле пустое, при запуске будет `NullReferenceException`.

## Этап 3. `PlaneController`: ввод → модули

### Принцип: управление аэродинамическое

Руль не создаёт момент: он меняет **эффективный угол атаки** поверхности (в `AeroSurface`: $\alpha = \text{aoa} + \text{отклонение}\cdot\text{authority} - \alpha_0$). Поверхность получает больше или меньше подъёмной силы и, будучи приложенной на плече, поворачивает самолёт.

Правило знаков: **положительное отклонение увеличивает подъёмную силу поверхности.**

|Ввод|Что делаем|Почему|
|-|-|-|
|Pitch $+1$ (нос вверх)|`elevator.Deflection = -pitch`|Хвост должен получить подъёмную силу **вниз**, чтобы поднять нос: руль высоты уходит в минус|
|Roll $+1$ (крен вправо)|`leftWing.Deflection = +roll`, `rightWing.Deflection = -roll`|Левое крыло несёт больше, правое меньше → левое поднимается, самолёт ложится вправо|
|Yaw $+1$ (нос вправо)|`rudder.Deflection = yaw`|Положительное отклонение киля даёт силу влево на хвосте → нос вправо|
|Throttle|газ меняется со скоростью `_throttleRate`|Газ в самолёте — «рычаг», а не «педаль»: положение остаётся, где его оставили|

### Газ как положение, а не мгновенное значение

Действие `Throttle` даёт $-1\ldots+1$, а не уровень газа. Уровень накапливается:

$\text{throttle} \leftarrow \text{clamp}_{[0,1]}\left(\text{throttle} + \text{input}\cdot r\cdot \Delta t\right)$

с `_throttleRate` $r=0{,}5$ в секунду. Зажали Shift на 2 секунды — газ 100%, отпустили — газ остался. Ctrl убавляет.

### Код

Центр масс и инерция из занятия 7 теперь живут здесь же, рядом с чтением ввода. Читаем ввод в `FixedUpdate`, раздаём модулям; в `Awake` — настройка `Rigidbody`.

```C#
using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    /// <summary>
    /// Читает Action Map «Plane» и раздаёт сигналы модулям: Pitch → руль высоты, Roll → элероны,
    /// Yaw → руль направления, Throttle → двигатель. Управление аэродинамическое: отклоняем руль, а не прикладываем момент.
    /// </summary>
    public sealed class PlaneController : MonoBehaviour
    {
        [Header("Ввод")]
        [SerializeField] private InputActionReference _pitch;
        [SerializeField] private InputActionReference _roll;
        [SerializeField] private InputActionReference _yaw;
        [SerializeField] private InputActionReference _throttle;

        [Header("Корпус")]
        [SerializeField] private Rigidbody _body;
        [SerializeField] private Vector3 _centerOfMass = Vector3.zero;
        [Tooltip("Моменты инерции (тангаж X, рысканье Y, крен Z), кг·м².")]
        [SerializeField] private Vector3 _inertiaTensor = new Vector3(2000f, 2500f, 1500f);

        [Header("Модули")]
        [SerializeField] private AeroSurface _leftWing;
        [SerializeField] private AeroSurface _rightWing;
        [SerializeField] private AeroSurface _elevator;
        [SerializeField] private AeroSurface _rudder;
        [SerializeField] private PlaneEngine _engine;

        [SerializeField, Min(0f)] private float _throttleRate = 0.5f; // доля газа в секунду

        private float _throttleLevel;

        public float ThrottleLevel => _throttleLevel;

        private void Awake()
        {
            _body.centerOfMass = _centerOfMass;
            _body.inertiaTensor = _inertiaTensor;
            _body.inertiaTensorRotation = Quaternion.identity;
        }

        private void OnEnable()
        {
            _pitch.action.Enable();
            _roll.action.Enable();
            _yaw.action.Enable();
            _throttle.action.Enable();
        }

        private void OnDisable()
        {
            _pitch.action.Disable();
            _roll.action.Disable();
            _yaw.action.Disable();
            _throttle.action.Disable();
        }

        private void FixedUpdate()
        {
            float pitch = _pitch.action.ReadValue<float>();   // +1 — штурвал на себя, нос вверх
            float roll = _roll.action.ReadValue<float>();     // +1 — крен вправо
            float yaw = _yaw.action.ReadValue<float>();       // +1 — нос вправо

            // Положительное отклонение поверхности увеличивает её подъёмную силу.
            _elevator.Deflection = -pitch;                    // подъёмная сила хвоста вниз → нос вверх
            _leftWing.Deflection = roll;                      // левое крыло вверх → крен вправо
            _rightWing.Deflection = -roll;
            _rudder.Deflection = yaw;

            _throttleLevel = Mathf.Clamp01(_throttleLevel + _throttle.action.ReadValue<float>() * _throttleRate * Time.fixedDeltaTime);
            _engine.Throttle = _throttleLevel;
        }
    }
}
```


Назначьте в инспекторе `Plane`: `Pitch/Roll/Yaw/Throttle` — действия карты `Plane`; `Body` — сам `Plane`; `Left Wing` = `WingLeft`, `Right Wing` = `WingRight`, `Elevator` = `HorizontalTail`, `Rudder` = `VerticalTail`, `Engine` = `Engine`. `Throttle Rate` оставьте 0.5.

`OnEnable`/`OnDisable` включают и выключают действия: из ассета они сами не включаются.

✅ Проверь: Play, зажмите Shift — в инспекторе у `PlaneEngine` растёт `Thrust`, самолёт катится вперёд; клавиша S меняет `Deflection` у `HorizontalTail` на отрицательную, W — на положительную.

## Этап 4. HUD

Телеметрия считается из тех же физических величин: скорость тела, углы, тяга.

|Параметр|Как считается|
|-|-|
|Скорость|`linearVelocity.magnitude`, м/с и ×3,6 → км/ч|
|Угол атаки|`AeroMath.AngleOfAttack(InverseTransformDirection(v))`|
|Вертикальная скорость|`linearVelocity.y`|
|Тяга|`engine.Thrust / 1000` кН|
|Тангаж|`asin(forward.y)`|
|Крен|`atan2(-right.y, up.y)`|
|Курс|`eulerAngles.y`|
|Перегрузка|$n=\dfrac{(\vec a-\vec g)\cdot\vec{up}}{g}$, где $\vec a$ — ускорение (из изменения скорости за шаг), $\vec g$ — вектор гравитации|
|Срыв|любое крыло с `StallDepth > 0`|
|Газ|`controller.ThrottleLevel`|

Перегрузка равна 1 g в покое (на земле или в ровном полёте): тело ощущает вес. Формула считает не «ускорение», а то, что чувствует пилот: ускорение минус гравитация, спроецированное на ось «вверх» самолёта.

Вывод — через общий `HudDrawer` (панель `OnGUI`), он лежит в `Runtime/Common`. Для справки его код:

```C#
using UnityEngine;

namespace SimulationCourse
{
    /// <summary>Простая текстовая панель в левом верхнем углу (OnGUI).</summary>
    public static class HudDrawer
    {
        private static GUIStyle _style;

        public static void Draw(string text)
        {
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.UpperLeft,
                    richText = true,
                    normal = { textColor = Color.white }
                };
            }

            _style.fontSize = Mathf.Max(14, Screen.height / 45);
            _style.padding = new RectOffset(12, 12, 8, 8);

            var content = new GUIContent(text);
            Vector2 size = _style.CalcSize(content);
            GUI.Box(new Rect(10, 10, size.x, size.y), content, _style);
        }
    }
}
```


Само HUD-окно собирается так (одно поле `_course` — необязательное, нужно для колец из задания; оставьте пустым — не помешает, но класс `GateCourse` из `Runtime/Common` должен быть в проекте, иначе скрипт не скомпилируется):

```C#
using UnityEngine;

namespace SimulationCourse
{
    /// <summary>Телеметрия самолёта: скорость, угол атаки, тяга, вертикальная скорость, углы, перегрузка, срыв.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class PlaneHud : MonoBehaviour
    {
        [SerializeField] private PlaneController _controller;
        [SerializeField] private PlaneEngine _engine;
        [SerializeField] private AeroSurface[] _wings;
        [SerializeField] private GateCourse _course;

        private Rigidbody _body;
        private Vector3 _previousVelocity;
        private float _gForce = 1f;

        public float GForce => _gForce;

        private void Awake() => _body = GetComponent<Rigidbody>();

        private void FixedUpdate()
        {
            Vector3 acceleration = (_body.linearVelocity - _previousVelocity) / Time.fixedDeltaTime;
            _previousVelocity = _body.linearVelocity;
            _gForce = Vector3.Dot(acceleration - Physics.gravity, transform.up) / -Physics.gravity.y;
        }

        private void OnGUI()
        {
            Vector3 v = _body.linearVelocity;
            float aoa = AeroMath.AngleOfAttack(transform.InverseTransformDirection(v)) * Mathf.Rad2Deg;
            float pitch = Mathf.Asin(Mathf.Clamp(transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            float roll = Mathf.Atan2(-transform.right.y, transform.up.y) * Mathf.Rad2Deg;

            bool stalled = false;
            foreach (AeroSurface wing in _wings) stalled |= wing.StallDepth > 0f;

            string course = _course != null ? $"\nКольца: {_course.Passed}/{_course.Total}   Время: {_course.Elapsed:0.0} с" : "";
            HudDrawer.Draw(
                $"Скорость: {v.magnitude:0.0} м/с ({v.magnitude * 3.6f:0} км/ч)   Высота: {transform.position.y:0} м\n" +
                $"Угол атаки: {aoa:0.0} °   Вертикальная: {v.y:0.0} м/с\n" +
                $"Газ: {_controller.ThrottleLevel * 100f:0} %   Тяга: {_engine.Thrust / 1000f:0.00} кН\n" +
                $"Крен {roll:0} °   Тангаж {pitch:0} °   Курс {transform.eulerAngles.y:0} °\n" +
                $"Перегрузка: {_gForce:0.0} g" + (stalled ? "   <b><color=red>СВАЛИВАНИЕ</color></b>" : "") + course);
        }
    }
}
```


В инспекторе `Plane` добавьте `PlaneHud`: `Controller` = `Plane`, `Engine` = `Engine`, `Wings` — размер 2, туда `WingLeft` и `WingRight`. Скрипту нужен `Rigidbody` на том же объекте — он подтягивается сам (`RequireComponent`).

✅ Проверь: в левом верхнем углу экрана панель из пяти строк. Стоя на месте: «Скорость» около 0, «Перегрузка» около 1 g. Разгон: скорость, тяга и газ растут.

---

## Взлёт

1. Газ 100%: зажмите **Shift** на 2 секунды (газ растёт по 50% в секунду).

2. Держите курс: на разбеге самолёт может уводить в сторону — слегка корректируйте **Q/E**. Трение у колёс почти нулевое, поэтому вернуть самолёт на курс на земле можно только рулём направления.

3. На **~30 м/с** возьмите штурвал на себя (**S** коротко): нос поднимается на 5–8°. Скорость 30 м/с — с запасом выше минимальной скорости срыва (~20 м/с).

4. Самолёт отрывается. Держите нос на 8–10° над горизонтом и набирайте высоту. Скорость растёт до ~40–45 м/с.

5. Отпустите штурвал: самолёт уходит в ровный полёт сам (устойчивость из занятия 7).

Число 30 м/с проверьте расчётом: для отрыва нужна $L=W=4905$ Н, при $S=16$ м²

$C_L = \frac{W}{\tfrac12\rho V^2 S} = \frac{4905}{0{,}6125\cdot900\cdot16} = 0{,}556\ \Rightarrow\ \alpha = \frac{0{,}556}{5} = 6{,}4°$

Значит, угол атаки крыла должен быть $6{,}4° - 3° \approx 3°$ (потому что $\alpha_0 = -3°$): нос надо поднять всего на пару-тройку градусов. На больших скоростях потребуется меньше.


## Итоговый код

Все файлы самолёта: `AeroMath.cs`, `AeroSurface.cs` , `PlaneEngine.cs`, `PlaneController.cs`, `PlaneHud.cs`.






