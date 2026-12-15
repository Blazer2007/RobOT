using NUnit.Framework;
using UnityEngine;

public class ThrowMathTests
{
    [Test]
    public void Charge_Grows_And_Clamps()
    {
        Assert.AreEqual(0f, ThrowMath.Charge01(0f, 1f), 1e-5f);
        Assert.AreEqual(0.5f, ThrowMath.Charge01(0.5f, 1f), 1e-5f);
        Assert.AreEqual(1f, ThrowMath.Charge01(5f, 1f), 1e-5f);
        Assert.AreEqual(1f, ThrowMath.Charge01(0f, 0f), 1e-5f); // sem tempo de carga: logo ao máximo
    }

    [Test]
    public void Speed_Interpolates_Between_Min_And_Max()
    {
        Assert.AreEqual(4f, ThrowMath.Speed(0f, 4f, 14f), 1e-5f);
        Assert.AreEqual(9f, ThrowMath.Speed(0.5f, 4f, 14f), 1e-5f);
        Assert.AreEqual(14f, ThrowMath.Speed(2f, 4f, 14f), 1e-5f);
    }

    [Test]
    public void Velocity_Has_Requested_Speed_And_Rises_With_Arc()
    {
        Vector3 v = ThrowMath.Velocity(Vector3.forward, 30f, 10f);

        Assert.AreEqual(10f, v.magnitude, 1e-3f);
        Assert.AreEqual(5f, v.y, 1e-3f);       // sin(30°) * 10
        Assert.Greater(v.z, 0f);               // continua a ir em frente
        Assert.AreEqual(0f, v.x, 1e-3f);
    }

    [Test]
    public void Velocity_Straight_Up_Does_Not_Break()
    {
        Vector3 v = ThrowMath.Velocity(Vector3.up, 30f, 10f);
        Assert.AreEqual(10f, v.magnitude, 1e-3f);
    }

    [Test]
    public void Trajectory_Starts_At_Origin_And_Falls_Under_Gravity()
    {
        var points = new Vector3[40];
        ThrowMath.Trajectory(new Vector3(1, 2, 3), new Vector3(0, 5, 5), -9.81f, 0.1f, points);

        Assert.AreEqual(new Vector3(1, 2, 3), points[0]);
        Assert.AreEqual(3f + 0.5f, points[1].z, 1e-4f);        // 5 m/s * 0.1 s
        Assert.Less(points[39].y, points[10].y);               // acaba abaixo do ponto alto
    }
}
