using NUnit.Framework;
using UnityEngine;

public class KeyLabelsTests
{
    [Test]
    public void Mouse_Buttons_And_Special_Keys_Have_Readable_Names()
    {
        Assert.AreEqual("clique esquerdo", KeyLabels.Of(KeyCode.Mouse0));
        Assert.AreEqual("clique direito", KeyLabels.Of(KeyCode.Mouse1));
        Assert.AreEqual("Espaço", KeyLabels.Of(KeyCode.Space));
        Assert.AreEqual("Shift", KeyLabels.Of(KeyCode.LeftShift));
    }

    [Test]
    public void Letters_And_Digits_Use_Their_Own_Name()
    {
        Assert.AreEqual("C", KeyLabels.Of(KeyCode.C));
        Assert.AreEqual("1", KeyLabels.Of(KeyCode.Alpha1));
    }
}
