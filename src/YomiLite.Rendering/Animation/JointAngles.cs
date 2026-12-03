
namespace YomiLite.Rendering.Animation;

/// <summary>
/// Углы костей скелета в градусах.
///
/// Spine — абсолютный угол относительно оси X.
/// Остальные углы — относительно родительских костей.
///
/// Положительное направление вращения —
/// против часовой стрелки.
/// </summary>
internal readonly record struct JointAngles(
    double Spine,
    double Neck,

    double FrontUpperArm,
    double FrontForearm,

    double RearUpperArm,
    double RearForearm,

    double FrontThigh,
    double FrontShin,

    double RearThigh,
    double RearShin
)
{
    public static readonly JointAngles Idle = new(
        Spine: 90,
        Neck: 0,

        FrontUpperArm: -120,
        FrontForearm: 75,

        RearUpperArm: 135,
        RearForearm: 145,

        FrontThigh: -140,
        FrontShin: -40,

        RearThigh: 180,
        RearShin: -40
    );
}
