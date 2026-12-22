using Godot;
using System;

public abstract class PhysicsObject : KinematicBody2D
{
    [Export] protected float FRICTION=0.7f;
    [Export] protected Vector2 GRAVITY=new Vector2(0,300f);

    protected VisibilityNotifier2D notifier2D;

    protected Vector2 velocity=Vector2.Zero;

    public override void _Ready()
    {
        notifier2D=new VisibilityNotifier2D();
        notifier2D.Connect("screen_exited",this,nameof(OnScreenExited));
        AddChild(notifier2D);

        Collision__safeMargin=0f;
    }

    public override void _PhysicsProcess(float delta)
    {
        velocity+=GRAVITY*delta;

        KinematicCollision2D collision=MoveAndCollide(velocity*delta);

        if(collision!=null) 
        {
            velocity=velocity.Bounce(collision.Normal)*FRICTION;

            if(collision.Collider is Platform platform)
            {
                Vector2 rest=collision.Remainder.Slide(collision.Normal);
                MoveAndCollide(rest);
                velocity.x=platform.Velocity.x;
            }

        }
    }

    public virtual void OnScreenExited()
    {
        World.OnObjectExitedScreen(this);
    }

    public override void _EnterTree()
    {
        Player.instance?.AddCollisionExceptionWith(this);
    }

    public override void _ExitTree()
    {
        Player.instance?.RemoveCollisionExceptionWith(this);
    }

}
