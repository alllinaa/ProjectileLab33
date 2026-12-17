using System.Globalization;

namespace ProjectileLab33.Core
{
    /// <summary>
    /// Валидация входных параметров броска с понятными сообщениями об ошибках.
    /// </summary>
    public static class ParameterValidator
    {
        public const float MinSpeed = 1f;
        public const float MaxSpeed = 50f;
        public const float MinAngleDeg = 0f;
        public const float MaxAngleDeg = 90f;
        public const float MinHeight = 0f;
        public const float MaxHeight = 20f;
        public const float MinDrag = 0f;
        public const float MaxDrag = 0.5f;
        public const float MinGravity = 0.1f;
        public const float MaxGravity = 30f;

        public static bool TryParseFloat(string text, out float value)
        {
            value = float.NaN;
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            string normalized = text.Trim().Replace(',', '.');
            return float.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        public static bool Validate(LaunchParameters parameters, out string errorMessage)
        {
            if (float.IsNaN(parameters.initialSpeed) || float.IsInfinity(parameters.initialSpeed) ||
                parameters.initialSpeed < MinSpeed || parameters.initialSpeed > MaxSpeed)
            {
                errorMessage = $"Скорость должна быть от {MinSpeed:0} до {MaxSpeed:0} м/с.";
                return false;
            }

            if (float.IsNaN(parameters.launchAngleDeg) || float.IsInfinity(parameters.launchAngleDeg) ||
                parameters.launchAngleDeg < MinAngleDeg || parameters.launchAngleDeg > MaxAngleDeg)
            {
                errorMessage = $"Угол броска должен быть от {MinAngleDeg:0}° до {MaxAngleDeg:0}°.";
                return false;
            }

            if (float.IsNaN(parameters.initialHeight) || float.IsInfinity(parameters.initialHeight) ||
                parameters.initialHeight < MinHeight || parameters.initialHeight > MaxHeight)
            {
                errorMessage = $"Начальная высота должна быть от {MinHeight:0} до {MaxHeight:0} м.";
                return false;
            }

            if (float.IsNaN(parameters.dragCoefficient) || float.IsInfinity(parameters.dragCoefficient) ||
                parameters.dragCoefficient < MinDrag || parameters.dragCoefficient > MaxDrag)
            {
                errorMessage = $"Коэффициент сопротивления k должен быть от {MinDrag:0.##} до {MaxDrag:0.##}.";
                return false;
            }

            if (float.IsNaN(parameters.gravity) || float.IsInfinity(parameters.gravity) ||
                parameters.gravity < MinGravity || parameters.gravity > MaxGravity)
            {
                errorMessage = $"Ускорение g должно быть от {MinGravity:0.#} до {MaxGravity:0.#} м/с².";
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }
    }
}
