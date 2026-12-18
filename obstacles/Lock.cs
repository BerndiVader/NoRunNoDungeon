using Godot;
using System;

public class Lock : Area2D,ILockable
{
    private static readonly PackedScene SCENE=ResourceLoader.Load<PackedScene>("res://obstacles/Lock.tscn");
    private static readonly AudioStream LOCKED_FX=ResourceLoader.Load<AudioStream>("res://sounds/ingame/02_chest_close_2.wav");

    public bool IsLocked => locked;

    private bool active;
    private bool locked;
    private long KEY_ID;
    public bool LOCKABLE;
    public bool START_LOCKED;
    private AnimatedSprite sprite,parent;

    public static Lock Create(AnimatedSprite parent,long KEY_ID,bool lockable=true,bool start_locked=true)
    {
        Lock obj=SCENE.Instance<Lock>();
        obj.LOCKABLE=lockable;
        obj.START_LOCKED=start_locked;
        obj.KEY_ID=KEY_ID;
        obj.parent=parent;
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
        AdjustSprite();
    }

    public override void _PhysicsProcess(float delta)
    {
        if(!active)
        {
            return;
        }

        if(Player.instance.input.JustAccept)
        {
            if(TryUnlock())
            {
                GetParent()?.EmitSignal("unlock");
                SetPhysicsProcess(false);
                QueueFree();
            }
            else
            {
                Renderer.instance.PlaySfx(LOCKED_FX,GlobalPosition);
            }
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

        if(Player.instance.inventory.ConsumeKey(KEY_ID))
        {
            locked=false;
            return true;
        }
        return false;
    }

    private void AdjustSprite()
    {
        Texture parentTexture=parent.Frames.GetFrame(parent.Animation,parent.Frame);
        Texture texture=sprite.Frames.GetFrame(sprite.Animation,sprite.Frame);
        if(parentTexture==null||texture==null)
        {
            return;
        }

        float parentTop=parent.Position.y;
        if(parent.Centered)
        {
            parentTop-=parentTexture.GetHeight()*0.5f;
        }

        Vector2 parentTopGlobal=parent.ToGlobal(new Vector2(0f,parentTop));
        sprite.Position=ToLocal(parentTopGlobal)+new Vector2(0f,-texture.GetHeight()*0.5f);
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
