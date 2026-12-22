using NUnit.Framework;
using UnityEngine;

public class RopeMathTests
{
    private const float Dt = 0.02f;

    [Test]
    public void Reel_Takes_Up_Slack_First_And_Never_Goes_Below_Min()
    {
        // corda de 10 m, mas o corpo está a 6 m: recolher parte dos 6 m
        Assert.AreEqual(5f, RopeMath.Reel(10f, 6f, 50f, 1.5f, Dt), 1e-4f);
        Assert.AreEqual(1.5f, RopeMath.Reel(10f, 2f, 100f, 1.5f, Dt), 1e-4f);
    }

    [Test]
    public void Approach_Goes_Straight_To_The_Anchor_At_Speed()
    {
        Vector3 v = RopeMath.Approach(new Vector3(0f, -10f, 0f), Vector3.zero, 6f, 1.5f, 20f, Dt);
        Assert.AreEqual(0f, v.x, 1e-4f);
        Assert.AreEqual(6f, v.y, 1e-4f);
    }

    [Test]
    public void Approach_Does_Not_Overshoot_And_Stops_At_Stop_Distance()
    {
        // faltam 0,01 m: só anda isso num passo
        Vector3 near = RopeMath.Approach(new Vector3(0f, -1.51f, 0f), Vector3.zero, 6f, 1.5f, 20f, Dt);
        Assert.AreEqual(0.01f / Dt, near.y, 1e-3f);
        Assert.AreEqual(Vector3.zero, RopeMath.Approach(new Vector3(0f, -1.5f, 0f), Vector3.zero, 6f, 1.5f, 20f, Dt));
    }

    [Test]
    public void Approach_Slows_Down_Before_Arriving()
    {
        // faltam 0,5 m com travagem de 20 m/s²: v = sqrt(2·20·0,5), abaixo da velocidade máxima
        Vector3 v = RopeMath.Approach(new Vector3(0f, -2f, 0f), Vector3.zero, 6f, 1.5f, 20f, Dt);
        Assert.AreEqual(Mathf.Sqrt(20f), v.y, 1e-3f);
    }

    [Test]
    public void Slack_Rope_Leaves_Velocity_Alone()
    {
        Vector3 v = new Vector3(3f, -2f, 1f);
        Assert.AreEqual(v, RopeMath.Constrain(new Vector3(0f, -4f, 0f), v, Vector3.zero, Vector3.zero, 5f, Dt, 10f));
    }

    [Test]
    public void Taut_Rope_Removes_Only_The_Outward_Part()
    {
        // preso por cima, a 5 m; vai para fora (baixo) e para o lado
        Vector3 result = RopeMath.Constrain(new Vector3(0f, -5f, 0f), new Vector3(4f, -3f, 0f), Vector3.zero, Vector3.zero, 5f, Dt, 10f);
        Assert.AreEqual(4f, result.x, 1e-4f);  // o balanço mantém-se
        Assert.AreEqual(0f, result.y, 1e-4f);  // já não desce
    }

    [Test]
    public void Moving_Towards_Anchor_Is_Not_Stopped()
    {
        Vector3 result = RopeMath.Constrain(new Vector3(0f, -5f, 0f), new Vector3(0f, 2f, 0f), Vector3.zero, Vector3.zero, 5f, Dt, 10f);
        Assert.AreEqual(2f, result.y, 1e-4f);
    }

    [Test]
    public void Past_The_Length_It_Is_Pulled_Back_At_Most_At_Max_Speed()
    {
        // 1 m a mais: pediria 50 m/s, fica limitado a 10
        Vector3 result = RopeMath.Constrain(new Vector3(0f, -6f, 0f), Vector3.zero, Vector3.zero, Vector3.zero, 5f, Dt, 10f);
        Assert.AreEqual(10f, result.y, 1e-4f);
    }

    [Test]
    public void Moving_Anchor_Is_Followed()
    {
        // âncora a subir a 2 m/s, corda esticada: o corpo sobe com ela
        Vector3 result = RopeMath.Constrain(new Vector3(0f, -5f, 0f), Vector3.zero, Vector3.zero, new Vector3(0f, 2f, 0f), 5f, Dt, 10f);
        Assert.AreEqual(2f, result.y, 1e-4f);
    }
}