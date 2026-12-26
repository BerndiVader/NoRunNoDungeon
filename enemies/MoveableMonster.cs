using Godot;
using System;

public class MoveableMonster : KinematicMonster
{

    [Export] protected float WALK_FORCE=650f;
    [Export] protected float WALK_MIN_SPEED=15f;
    [Export] protected float WALK_MAX_SPEED=95f;
    [Export] protected float JUMP_SPEED=150f;

    [Export] protected float OBSTACLE_HEIGHT=32f;
    protected float OBSTACLE_JUMP_SPEED=>Mathf.Sqrt(2f*GRAVITY*OBSTACLE_HEIGHT);
    [Export] protected float OBSTACLE_JUMP_FORWARD_SPEED=120f;

    protected bool onFloor;
    protected bool onWall;
    protected bool onCeil;
    protected bool jumping=false;

    protected RayCast2D rayCast2D;
    protected RayCast2D playerCast;

    public override void _Ready()
    {
        base._Ready();
        
        rayCast2D=GetNode<RayCast2D>(nameof(RayCast2D));
        rayCast2D.Enabled=true;

        playerCast=GetNode<RayCast2D>(nameof(playerCast));
        playerCast.Enabled=true;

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

        velocity+=force*delta;
        velocity=MoveAndSlideWithSnap(velocity,jumping?Vector2.Zero:snap,Vector2.Up,false,4,0.785398f,true);
        if(onFloor)
        {
            jumping=false;
        }
    }

    protected virtual bool CanSeeNode(Node2D node=null)
    {
        if(node==null)
        {
            return playerCast.IsColliding()&&playerCast.GetCollider() is Player;
        }

        Vector2 origin=playerCast.CastTo;
        playerCast.CastTo=playerCast.ToLocal(Player.instance.GlobalPosition);
        playerCast.ForceRaycastUpdate();
        bool reachable=playerCast.GetCollider() is Player;
        playerCast.CastTo=origin;
        playerCast.ForceRaycastUpdate();
        return reachable;
    }

    protected bool CanReachObstacle()
    {
        if(!playerCast.IsColliding()
            ||!(playerCast.GetCollider() is Node2D collider)
            ||collider.GlobalPosition.DistanceSquaredTo(GlobalPosition)<=16f*16f)
        {
            return false;
        }

        Vector2 origin=playerCast.Position;
        playerCast.Position=new Vector2(origin.x,-(OBSTACLE_HEIGHT+4f));
        playerCast.ForceRaycastUpdate();
        bool clear=!playerCast.IsColliding();
        playerCast.Position=origin;
        playerCast.ForceRaycastUpdate();
        return clear;
    }    

    protected bool HasGroundAt(float offsetX)
    {
        Vector2 origin=rayCast2D.Position;
        rayCast2D.Position=new Vector2(origin.x+Mathf.Sign(origin.x)*offsetX,origin.y);
        rayCast2D.ForceRaycastUpdate();
        bool ground=rayCast2D.IsColliding();
        rayCast2D.Position=origin;
        rayCast2D.ForceRaycastUpdate();
        return ground;
    }    
  
}
