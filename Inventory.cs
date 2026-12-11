using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using Godot;

public class Inventory
{
    private int coins;
    public int Coins=>coins;
    private int prisoners;
    public int Prisoners=>prisoners;
    private readonly List<long>KEYS=new List<long>();
    private readonly List<long>PERSISTENT_KEYS=new List<long>();

    public Inventory():base()
    {
        coins=0;
        prisoners=0;
        KEYS.Clear();
        if(Player.Lives()<=0)
        {
            PERSISTENT_KEYS.Clear();
        }
    }

    public void AddKey(long key,bool persistent=false,bool unique=false)
    {
        if(persistent)
        {
            PERSISTENT_KEYS.Add(key);
        }
        else
        {
            KEYS.Add(key);
        }
    }

    public bool ConsumeKey(long key)
    {
        if(!KEYS.Remove(key))
        {
            return PERSISTENT_KEYS.Remove(key);
        }
        return true;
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

    public void CleanUp()
    {
        ResetCoins();
        ResetPrisoners();
        ApplyCoins(0);
        ApplyPrisoners(0);
    }
    
}
