namespace TraceKey.Core.Models;

/// <summary>
/// A single sampled point along a swipe trajectory.
/// </summary>
public readonly record struct GesturePoint(
    double X,
    double Y,
    long TimestampMs,
    float Pressure = 1.0f);
