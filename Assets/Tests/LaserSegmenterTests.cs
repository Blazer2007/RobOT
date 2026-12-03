using System.Collections.Generic;
using NUnit.Framework;

public class LaserSegmenterTests
{
    private List<LaserSegment> result;

    [SetUp]
    public void SetUp() => result = new List<LaserSegment>();

    private static bool[] Samples(int count, params int[] blockedIndexes)
    {
        var blocked = new bool[count];
        foreach (int index in blockedIndexes) blocked[index] = true;
        return blocked;
    }

    [Test]
    public void Build_NothingBlocked_GivesOneFullSegment()
    {
        LaserSegmenter.Build(Samples(11), 10f, 1f, result);

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(0f, result[0].Start, 0.0001f);
        Assert.AreEqual(10f, result[0].End, 0.0001f);
    }

    [Test]
    public void Build_ObstacleInTheMiddle_SplitsBeamInTwo()
    {
        // amostras 4 e 5 bloqueadas: [0, 3] e [6, 10]
        LaserSegmenter.Build(Samples(11, 4, 5), 10f, 1f, result);

        Assert.AreEqual(2, result.Count);
        Assert.AreEqual(0f, result[0].Start, 0.0001f);
        Assert.AreEqual(3f, result[0].End, 0.0001f);
        Assert.AreEqual(6f, result[1].Start, 0.0001f);
        Assert.AreEqual(10f, result[1].End, 0.0001f);
    }

    [Test]
    public void Build_EverythingBlocked_GivesNoSegments()
    {
        LaserSegmenter.Build(Samples(11, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10), 10f, 1f, result);

        Assert.AreEqual(0, result.Count);
    }

    [Test]
    public void Build_SingleFreeSampleBetweenObstacles_IsNotDrawn()
    {
        // só a amostra 3 está livre
        LaserSegmenter.Build(Samples(11, 0, 1, 2, 4, 5, 6, 7, 8, 9, 10), 10f, 1f, result);

        Assert.AreEqual(0, result.Count);
    }

    [Test]
    public void Build_LengthNotMultipleOfSpacing_LastSegmentEndsAtLength()
    {
        // comprimento 10, espaçamento 3: distâncias 0, 3, 6, 9 e 10 (5 amostras)
        LaserSegmenter.Build(Samples(5), 10f, 3f, result);

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(10f, result[0].End, 0.0001f);
    }

    [Test]
    public void Build_ClearsPreviousResult()
    {
        result.Add(new LaserSegment(1f, 2f));

        LaserSegmenter.Build(Samples(11, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10), 10f, 1f, result);

        Assert.AreEqual(0, result.Count);
    }
}
