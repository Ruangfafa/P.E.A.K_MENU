using System;

namespace P.E.A.K_MENU.Features.Flight;

/// <summary>
/// 仅在松开所有移动键后学习悬停补偿；数值只保存在本次运行中。
/// 正值向下补偿，负值向上补偿。
/// </summary>
internal sealed class FlightHoverCalibration
{
    private const float IdleDelay = 0.4f;
    private const float DriftDeadZone = 0.02f;
    private const float LearningRate = 12f;
    private const float MaximumAdjustmentPerSecond = 75f;
    private const float MaximumDownForce = 500f;

    private float _idleTime;
    private float _filteredVerticalSpeed;

    internal float DownForce { get; private set; }

    internal void Observe(
        float verticalSpeed,
        bool movementKeyPressed,
        float deltaTime)
    {
        if (movementKeyPressed ||
            !IsFinite(verticalSpeed) ||
            !IsFinite(deltaTime) ||
            deltaTime <= 0f)
        {
            Suspend();
            return;
        }

        _idleTime += deltaTime;

        if (_idleTime < IdleDelay)
        {
            return;
        }

        float smoothing =
            1f - (float)Math.Exp(-6f * deltaTime);

        _filteredVerticalSpeed +=
            (verticalSpeed - _filteredVerticalSpeed) * smoothing;

        if (Math.Abs(_filteredVerticalSpeed) <= DriftDeadZone)
        {
            return;
        }

        float adjustment = Math.Clamp(
            _filteredVerticalSpeed * LearningRate,
            -MaximumAdjustmentPerSecond,
            MaximumAdjustmentPerSecond
        );

        DownForce = Math.Clamp(
            DownForce + adjustment * deltaTime,
            -MaximumDownForce,
            MaximumDownForce
        );
    }

    internal void Suspend()
    {
        _idleTime = 0f;
        _filteredVerticalSpeed = 0f;
    }

    internal void Reset()
    {
        DownForce = 0f;
        Suspend();
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
