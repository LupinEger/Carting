namespace SimulationCourse
{
    /// <summary>
    /// Состояние одной шины за последний физический шаг (для телеметрии).
    /// Значения копируются из расчёта силы, телеметрия их только читает.
    /// </summary>
    public struct WheelState
    {
        /// <summary>Продольная скорость точки колеса вдоль колеса, м/с.</summary>
        public float VLong;

        /// <summary>Боковая скорость точки колеса (скольжение шины вбок), м/с.</summary>
        public float VLat;

        /// <summary>Продольная сила, которую шина передала за последний шаг, Н.</summary>
        public float Fx;

        /// <summary>Боковая сила, которую шина передала за последний шаг, Н.</summary>
        public float Fy;
    }
}
