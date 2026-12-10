using System.Collections.Generic;
using Godot;

public class Inventory
{
    private int coins;
    public int Coins=>coins;
    private int prisoners;
    public int Prisoners=>prisoners;

    public Inventory():base()
    {
        coins=0;
        prisoners=0;
    }

    public void ApplyCoins(int amount)
    {
        coins+=amount;
        HUD.instance?.UpdateCoins(World.instance.overall_coins+coins);
    }

    public int ResetCoins()
    {
        int amount=coins;
        coins=0;
        return amount;
    }

    public void ApplyPrisoners(int amount)
    {
        prisoners+=amount;
        HUD.instance?.UpdatePrisoners(prisoners);
    }

    public int ResetPrisoners()
    {
        int amount=prisoners;
        prisoners=0;
        return amount;
    }
    
}
