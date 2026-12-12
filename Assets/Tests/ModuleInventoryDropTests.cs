using NUnit.Framework;

public class ModuleInventoryDropTests
{
    private sealed class StubModule : IModuleInfo
    {
        public string ModuleName { get; }
        public ModuleSlotType SlotType { get; }
        public float Mass { get; }

        public StubModule(string name, ModuleSlotType type = ModuleSlotType.Main, float mass = 1f)
        {
            ModuleName = name;
            SlotType = type;
            Mass = mass;
        }
    }

    private ModuleInventory inventory;
    private StubModule arm;
    private StubModule lantern;

    [SetUp]
    public void SetUp()
    {
        inventory = new ModuleInventory();
        arm = new StubModule("Braço", mass: 1.5f);
        lantern = new StubModule("Lanterna");
    }

    [Test]
    public void DropMain_NotSelectedSlot_DropsThatSlot()
    {
        inventory.TryPickup(arm);     // slot 0
        inventory.TryPickup(lantern); // slot 1, fica selecionado

        IModuleInfo dropped = inventory.DropMain(0);

        Assert.AreSame(arm, dropped);
        Assert.IsNull(inventory.GetMain(0));
        Assert.AreSame(lantern, inventory.GetMain(1));
    }

    [Test]
    public void DropMain_EmptySlot_ReturnsNull()
    {
        Assert.IsNull(inventory.DropMain(1));
    }

    [Test]
    public void DropMain_InvalidIndex_ReturnsNull()
    {
        inventory.TryPickup(arm);

        Assert.IsNull(inventory.DropMain(-1));
        Assert.IsNull(inventory.DropMain(ModuleInventory.MainSlotCount));
    }

    [Test]
    public void DropMain_RaisesModuleDropped()
    {
        inventory.TryPickup(arm);
        IModuleInfo dropped = null;
        inventory.ModuleDropped += m => dropped = m;

        inventory.DropMain(0);

        Assert.AreSame(arm, dropped);
    }

    [Test]
    public void DropMain_UpdatesTotalMass()
    {
        inventory.TryPickup(arm);
        inventory.TryPickup(lantern);

        inventory.DropMain(0);

        Assert.AreEqual(1f, inventory.TotalMass, 0.0001f);
    }

    [Test]
    public void DropSelectedMain_StillDropsTheSelectedSlot()
    {
        inventory.TryPickup(arm);
        inventory.TryPickup(lantern); // selecionado

        Assert.AreSame(lantern, inventory.DropSelectedMain());
        Assert.AreSame(arm, inventory.GetMain(0));
    }
}
