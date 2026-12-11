using NUnit.Framework;

public class ModuleStorageTests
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

    private ModuleStorage storage;
    private StubModule arm;
    private StubModule thruster;

    [SetUp]
    public void SetUp()
    {
        storage = new ModuleStorage();
        arm = new StubModule("Braço", mass: 1.5f);
        thruster = new StubModule("Propulsor", ModuleSlotType.Extra, 0.5f);
    }

    // --- Guardar ---

    [Test]
    public void New_IsEmpty()
    {
        Assert.AreEqual(0, storage.Count);
        Assert.IsFalse(storage.IsFull);
    }

    [Test]
    public void TryStore_AddsModule()
    {
        Assert.IsTrue(storage.TryStore(arm));

        Assert.AreEqual(1, storage.Count);
        Assert.IsTrue(storage.Contains(arm));
    }

    [Test]
    public void TryStore_SameModuleTwice_IsRejected()
    {
        storage.TryStore(arm);

        Assert.IsFalse(storage.TryStore(arm));
        Assert.AreEqual(1, storage.Count);
    }

    [Test]
    public void TryStore_Null_IsRejected()
    {
        Assert.IsFalse(storage.TryStore(null));
        Assert.AreEqual(0, storage.Count);
    }

    [Test]
    public void TryStore_PreservesInsertionOrder()
    {
        storage.TryStore(thruster);
        storage.TryStore(arm);

        Assert.AreSame(thruster, storage.Modules[0]);
        Assert.AreSame(arm, storage.Modules[1]);
    }

    [Test]
    public void TryStore_RaisesModuleStored()
    {
        IModuleInfo stored = null;
        storage.ModuleStored += m => stored = m;

        storage.TryStore(arm);

        Assert.AreSame(arm, stored);
    }

    [Test]
    public void TryStore_Rejected_DoesNotRaiseEvent()
    {
        storage.TryStore(arm);
        int calls = 0;
        storage.ModuleStored += _ => calls++;

        storage.TryStore(arm);

        Assert.AreEqual(0, calls);
    }

    // --- Levantar ---

    [Test]
    public void TryWithdraw_RemovesModule()
    {
        storage.TryStore(arm);

        Assert.IsTrue(storage.TryWithdraw(arm));
        Assert.IsFalse(storage.Contains(arm));
        Assert.AreEqual(0, storage.Count);
    }

    [Test]
    public void TryWithdraw_ModuleNotStored_IsRejected()
    {
        Assert.IsFalse(storage.TryWithdraw(arm));
    }

    [Test]
    public void TryWithdraw_RaisesModuleWithdrawn()
    {
        storage.TryStore(arm);
        IModuleInfo withdrawn = null;
        storage.ModuleWithdrawn += m => withdrawn = m;

        storage.TryWithdraw(arm);

        Assert.AreSame(arm, withdrawn);
    }

    [Test]
    public void StoreWithdrawStore_Again_Works()
    {
        storage.TryStore(arm);
        storage.TryWithdraw(arm);

        Assert.IsTrue(storage.TryStore(arm));
    }

    // --- Capacidade ---

    [Test]
    public void Capacity_WhenFull_RejectsNewModules()
    {
        var limited = new ModuleStorage(1);
        limited.TryStore(arm);

        Assert.IsTrue(limited.IsFull);
        Assert.IsFalse(limited.TryStore(thruster));
    }

    [Test]
    public void Capacity_AfterWithdraw_AcceptsAgain()
    {
        var limited = new ModuleStorage(1);
        limited.TryStore(arm);
        limited.TryWithdraw(arm);

        Assert.IsTrue(limited.TryStore(thruster));
    }

    [Test]
    public void Capacity_BelowOne_IsClampedToOne()
    {
        Assert.AreEqual(1, new ModuleStorage(0).Capacity);
    }

    // --- Integração com o inventário (guardar = tirar do inventário) ---

    [Test]
    public void Deposit_FromInventorySlot_MovesModuleToStorage()
    {
        var inventory = new ModuleInventory();
        inventory.TryPickup(arm);
        inventory.TryPickup(thruster);

        storage.TryStore(inventory.DropMain(0));
        storage.TryStore(inventory.DropExtra());

        Assert.AreEqual(0f, inventory.TotalMass, 0.0001f); // guardados não pesam
        Assert.AreEqual(2, storage.Count);
    }

    [Test]
    public void Withdraw_BackIntoInventory_RestoresMass()
    {
        var inventory = new ModuleInventory();
        inventory.TryPickup(arm);
        storage.TryStore(inventory.DropMain(0));

        storage.TryWithdraw(arm);
        inventory.TryPickup(arm);

        Assert.AreEqual(1.5f, inventory.TotalMass, 0.0001f);
    }
}
