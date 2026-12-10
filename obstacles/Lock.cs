using Godot;
using System;

public class Lock : Area2D,ILockable
{
    private static readonly PackedScene SCENE=ResourceLoader.Load<PackedScene>("res://obstacles/Lock.tscn");

    public bool IsLocked => locked;

    private bool active;
    private bool locked;
    private int KEY_ID;
    public bool LOCKABLE;
    public bool START_LOCKED;

    private AnimatedSprite sprite;

    public static Lock Create(bool lockable=true,bool start_locked=true)
    {
        Lock obj=SCENE.Instance<Lock>();
        obj.LOCKABLE=lockable;
        obj.START_LOCKED=start_locked;
        return obj;
    }

    public override void _Ready()
    {
        active=false;
        locked=LOCKABLE&&START_LOCKED;

        Connect("body_entered",this,nameof(OnBodyEntered));
        Connect("body_exited",this,nameof(OnBodyExited));

        sprite=GetNode<AnimatedSprite>(nameof(AnimatedSprite));
        sprite.Visible=false;
        sprite.Stop();
    }

    public override void _PhysicsProcess(float delta)
    {
        if(!active)
        {
            return;
        }

        if(Player.instance.input.JustAccept&&TryUnlock())
        {
            GetParent()?.EmitSignal("damage",this,0,false);
            SetPhysicsProcess(false);
            QueueFree();
        }
    }

    public bool TryLock()
    {
        if(!LOCKABLE) return false;
        locked=true;
        return true;
    }

    public bool TryUnlock()
    {
        if(!LOCKABLE||!active) 
        {
            return false;
        }
        
        locked=false;
        return true;
    }

    public void OnBodyEntered(Node node)
    {
        if(node is Player)
        {
            active=true;
            sprite.Play();
            sprite.Visible=true;
        }
    }

    public void OnBodyExited(Node node)
    {
        if(node is Player)
        {
            active=false;
            sprite.Stop();
            sprite.Visible=false;
        }
    }

}
