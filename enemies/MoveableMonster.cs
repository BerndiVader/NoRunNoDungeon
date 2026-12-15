using Godot;
using System;

public class MoveableMonster : KinematicMonster
{

    [Export] protected float WALK_FORCE=650f;
    [Export] protected float WALK_MIN_SPEED=15f;
    [Export] protected float WALK_MAX_SPEED=95f;
    [Export] protected float JUMP_SPEED=150f;

    protected bool onFloor;
    protected bool onWall;
    protected bool onCeil;
    protected bool jumping=false;

    protected RayCast2D rayCast2D;

    public override void _Ready()
    {
        base._Ready();
        rayCast2D=GetNode<RayCast2D>(nameof(RayCast2D));
        rayCast2D.Enabled=true;
    }

    public override void _PhysicsProcess(float delta)
    {
        base._PhysicsProcess(delta);

        onFloor=IsOnFloor();
        onWall=IsOnWall();
        onCeil=IsOnCeiling();
    }

    protected virtual void Movement(float delta,float maxSpeed,bool allowJump)
    {
        Vector2 force=FORCE;

        if(facing.x<0f&&velocity.x<=WALK_MIN_SPEED&&velocity.x>-maxSpeed)
        {
            force.x-=WALK_FORCE;
        }
        else if(facing.x>0f&&velocity.x>=-WALK_MIN_SPEED&&velocity.x<maxSpeed)
        {
            force.x+=WALK_FORCE;
        }
        else
        {
            velocity=StopX(velocity,delta);
        }

        if(allowJump&&!jumping&&onFloor&&!rayCast2D.IsColliding())
        {
            velocity.y=-JUMP_SPEED;
            jumping=true;
        }

        velocity+=force*delta;
        velocity=MoveAndSlideWithSnap(velocity,jumping?Vector2.Zero:snap,Vector2.Up,false,4,0.785398f,true);
        if(onFloor)
        {
            jumping=false;
        }
    }
  
}
